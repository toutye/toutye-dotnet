using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace Toutye.Tests
{
    public class ErrorAndRetryTests
    {
        private const string NotFound = "{\"error\":{\"code\":\"not_found\",\"message\":\"No such message.\"}}";

        [Theory]
        [InlineData(400, typeof(ValidationException))]
        [InlineData(422, typeof(ValidationException))]
        [InlineData(401, typeof(AuthenticationException))]
        [InlineData(403, typeof(PermissionException))]
        [InlineData(404, typeof(NotFoundException))]
        [InlineData(409, typeof(ConflictException))]
        [InlineData(402, typeof(ToutyeException))]
        [InlineData(413, typeof(ToutyeException))]
        public async Task StatusMapsToType(int status, Type expected)
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(status, "{\"error\":{\"code\":\"some_code\",\"message\":\"Plain words.\",\"field\":\"to\"}}", ("X-Request-Id", "req_9"));
            var e = await Assert.ThrowsAnyAsync<ToutyeException>(() => client.Messages.SendAsync(MessageSendParams.ForText("+1", "x")));
            Assert.Equal(expected, e.GetType());
            Assert.Equal(status, e.Status);
            Assert.Equal("some_code", e.Code);
            Assert.Equal("Plain words.", e.Message);
            Assert.Equal("to", e.Field);
            Assert.Equal("req_9", e.RequestId);
            Assert.Single(handler.Requests);
        }

        [Fact]
        public async Task NotFoundWithoutFieldOrRequestId()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(404, NotFound);
            var e = await Assert.ThrowsAsync<NotFoundException>(() => client.Messages.GetAsync("msg_does_not_exist"));
            Assert.Null(e.Field);
            Assert.Null(e.RequestId);
        }

        [Fact]
        public async Task NonJsonErrorBody()
        {
            var (client, handler, _) = TestClient.Create(maxRetries: 0);
            handler.Reply(502, "  <html>Bad gateway</html>  ").Reply(418, "");
            var e = await Assert.ThrowsAsync<ServerException>(() => client.Account.GetAsync());
            Assert.Equal("http_error", e.Code);
            Assert.Equal("HTTP 502: <html>Bad gateway</html>", e.Message);
            var e2 = await Assert.ThrowsAsync<ToutyeException>(() => client.Account.GetAsync());
            Assert.Equal("HTTP 418", e2.Message);
        }

        [Fact]
        public async Task LongErrorBodyIsCut()
        {
            var (client, handler, _) = TestClient.Create(maxRetries: 0);
            handler.Reply(400, new string('x', 500));
            var e = await Assert.ThrowsAsync<ValidationException>(() => client.Account.GetAsync());
            Assert.Equal("HTTP 400: " + new string('x', 200), e.Message);
        }

        [Fact]
        public async Task RateLimitCarriesRetryAfterAndIsRetried()
        {
            var (client, handler, sleeps) = TestClient.Create();
            var body = "{\"error\":{\"code\":\"rate_limited\",\"message\":\"Slow down.\"}}";
            handler.Reply(429, body, ("Retry-After", "7")).Reply(429, body, ("Retry-After", "120")).Reply(429, body, ("Retry-After", "3"));
            var e = await Assert.ThrowsAsync<RateLimitException>(() => client.Account.GetAsync());
            Assert.Equal(TimeSpan.FromSeconds(3), e.RetryAfter);
            Assert.Equal(3, handler.Requests.Count);
            Assert.Equal(new[] { TimeSpan.FromSeconds(7), TimeSpan.FromSeconds(60) }, sleeps);
        }

        [Fact]
        public async Task RetryAfterHttpDate()
        {
            var (client, handler, sleeps) = TestClient.Create();
            var date = DateTimeOffset.UtcNow.AddSeconds(30).ToString("r");
            handler.Reply(503, "{\"error\":{\"code\":\"unavailable\",\"message\":\"Later.\"}}", ("Retry-After", date))
                   .Reply(200, "{\"data\":[]}");
            await client.Numbers.ListAsync();
            Assert.InRange(sleeps.Single().TotalSeconds, 25, 31);
        }

        [Fact]
        public async Task ServerErrorsBackOffThenSucceed()
        {
            var (client, handler, sleeps) = TestClient.Create();
            handler.Reply(500, "{\"error\":{\"code\":\"internal\",\"message\":\"Oops.\"}}")
                   .Throw(new HttpRequestException("reset"))
                   .Reply(200, "{\"data\":[]}");
            var list = await client.Numbers.ListAsync();
            Assert.Empty(list.Data);
            Assert.Equal(3, handler.Requests.Count);
            Assert.Equal(new[] { TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(1) }, sleeps);
        }

        [Fact]
        public async Task ConnectionErrorAfterLastAttempt()
        {
            var (client, handler, _) = TestClient.Create(maxRetries: 1);
            handler.Throw(new HttpRequestException("down")).Throw(new HttpRequestException("down"));
            var e = await Assert.ThrowsAsync<ConnectionException>(() => client.Account.GetAsync());
            Assert.Equal(0, e.Status);
            Assert.Equal("connection_error", e.Code);
            Assert.Equal(2, handler.Requests.Count);
        }

        [Fact]
        public async Task TimeoutIsConnectionError()
        {
            var handler = new SlowHandler();
            using var client = new ToutyeClient("k", new ToutyeClientOptions { HttpMessageHandler = handler, Timeout = TimeSpan.FromMilliseconds(50), MaxRetries = 0 });
            var e = await Assert.ThrowsAsync<ConnectionException>(() => client.Account.GetAsync());
            Assert.Contains("timed out", e.Message);
        }

        [Fact]
        public async Task CallerCancellationIsNotWrapped()
        {
            var handler = new SlowHandler();
            using var client = new ToutyeClient("k", new ToutyeClientOptions { HttpMessageHandler = handler });
            using var cts = new System.Threading.CancellationTokenSource(50);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Account.GetAsync(null, cts.Token));
        }

        [Fact]
        public async Task PlainPostIsNotRetried()
        {
            var (client, handler, sleeps) = TestClient.Create();
            handler.Reply(503, "{\"error\":{\"code\":\"unavailable\",\"message\":\"Later.\"}}");
            await Assert.ThrowsAsync<ServerException>(() => client.Contacts.CreateAsync(new ContactCreateParams { Phone = "+1" }));
            Assert.Single(handler.Requests);
            Assert.Empty(sleeps);
        }

        [Fact]
        public async Task PostWithIdempotencyOptionIsRetried()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(503, "{\"error\":{\"code\":\"unavailable\",\"message\":\"Later.\"}}")
                   .Reply(200, "{\"id\":\"ct_1\",\"phone\":\"+1\",\"name\":null,\"email\":null,\"language\":null,\"country\":null,\"fields\":{},\"tags\":[],\"consent\":\"unknown\",\"optedOut\":false,\"restricted\":false,\"lastSeenAt\":null,\"createdAt\":\"2026-12-01T00:00:00Z\",\"updatedAt\":\"2026-12-01T00:00:00Z\"}");
            await client.Contacts.CreateAsync(new ContactCreateParams { Phone = "+1" }, new RequestOptions { IdempotencyKey = "k1" });
            Assert.Equal(2, handler.Requests.Count);
            Assert.All(handler.Requests, r => Assert.Equal("k1", r.Header("Idempotency-Key")));
        }

        [Fact]
        public async Task PatchIsNeverRetried()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(500, "{\"error\":{\"code\":\"internal\",\"message\":\"Oops.\"}}");
            await Assert.ThrowsAsync<ServerException>(() => client.Contacts.UpdateAsync("ct_1", new ContactUpdateParams { Name = "x" }, new RequestOptions { IdempotencyKey = "k" }));
            Assert.Single(handler.Requests);
        }

        [Fact]
        public async Task SendIsRetriedWithSameKey()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(500, "{\"error\":{\"code\":\"internal\",\"message\":\"Oops.\"}}").Reply(202, TestClient.MessageJson);
            await client.Messages.SendAsync(MessageSendParams.ForText("+1", "x"));
            Assert.Equal(2, handler.Requests.Count);
            Assert.Equal(handler.Requests[0].Header("Idempotency-Key"), handler.Requests[1].Header("Idempotency-Key"));
        }

        [Fact]
        public async Task DeleteIsRetried()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(502, "").Reply(200, "{\"id\":\"tpl_1\",\"deleted\":true}");
            var d = await client.Templates.DeleteAsync("tpl_1");
            Assert.True(d.IsDeleted);
            Assert.Equal(2, handler.Requests.Count);
        }

        [Fact]
        public async Task ValidationIsNotRetried()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(400, "{\"error\":{\"code\":\"invalid\",\"message\":\"Bad.\"}}");
            await Assert.ThrowsAsync<ValidationException>(() => client.Account.GetAsync());
            Assert.Single(handler.Requests);
        }

        [Fact]
        public void BackoffIsCappedAndJittered()
        {
            var t = new Internal.Transport(new HttpClient(), "k", "https://x", new ToutyeClientOptions { Random = () => 0.0 });
            Assert.Equal(TimeSpan.FromSeconds(0.375), t.RetryDelay(1, null));
            Assert.Equal(TimeSpan.FromSeconds(6), t.RetryDelay(10, null));
            Assert.Equal(TimeSpan.FromSeconds(60), t.RetryDelay(1, TimeSpan.FromSeconds(600)));
        }

        private sealed class SlowHandler : HttpMessageHandler
        {
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, System.Threading.CancellationToken cancellationToken)
            {
                await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
                return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
            }
        }
    }
}
