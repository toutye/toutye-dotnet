using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Toutye.Tests
{
    public class ClientTests
    {
        [Fact]
        public void MissingKeyFailsAtConstruction()
        {
            var previous = Environment.GetEnvironmentVariable("TOUTYE_API_KEY");
            Environment.SetEnvironmentVariable("TOUTYE_API_KEY", null);
            try
            {
                Assert.Throws<ArgumentException>(() => new ToutyeClient());
            }
            finally
            {
                Environment.SetEnvironmentVariable("TOUTYE_API_KEY", previous);
            }
        }

        [Fact]
        public async Task KeyFromEnvironmentAndDefaults()
        {
            var previous = Environment.GetEnvironmentVariable("TOUTYE_API_KEY");
            Environment.SetEnvironmentVariable("TOUTYE_API_KEY", "tt_env");
            try
            {
                var handler = new FakeHandler().Reply(200, "{\"currency\":\"XOF\",\"availableMicros\":5,\"heldMicros\":0}");
                using var client = new ToutyeClient(null, new ToutyeClientOptions { HttpMessageHandler = handler });
                Assert.Equal("https://api.toutye.com", client.BaseUrl);
                var wallet = await client.Wallet.GetAsync();
                Assert.Equal(5, wallet.AvailableMicros);
                Assert.Equal("Bearer tt_env", handler.Requests[0].Header("Authorization"));
                Assert.Equal("https://api.toutye.com/v1/wallet", handler.Requests[0].Uri.ToString());
            }
            finally
            {
                Environment.SetEnvironmentVariable("TOUTYE_API_KEY", previous);
            }
        }

        [Fact]
        public async Task SendBuildsHeadersAndBody()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(202, TestClient.MessageJson);
            var msg = await client.Messages.SendAsync(new MessageSendParams
            {
                To = "+2250700000000",
                Type = "text",
                Text = new TextContent { Body = "hi" },
                ScheduledAt = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.FromHours(2)),
            });

            Assert.Equal("msg_1", msg.Id);
            Assert.Null(msg.Error);
            Assert.Equal(1500, msg.PriceMicros);
            Assert.Equal(new DateTimeOffset(2026, 12, 9, 10, 0, 0, 123, TimeSpan.Zero), msg.CreatedAt);
            Assert.Equal("hi", msg.Content!["body"].GetString());

            var r = handler.Requests.Single();
            Assert.Equal("POST", r.Method.Method);
            Assert.Equal("https://api.example.test/v1/messages", r.Uri.ToString());
            Assert.Equal("Bearer tt_test_123", r.Header("Authorization"));
            Assert.Equal("toutye-dotnet/" + Internal.Transport.Version, r.Header("User-Agent"));
            Assert.Equal("application/json", r.Header("Accept"));
            Assert.Equal("application/json", r.ContentType);
            Assert.True(Guid.TryParse(r.Header("Idempotency-Key"), out _));
            Assert.Equal("{\"to\":\"+2250700000000\",\"type\":\"text\",\"text\":{\"body\":\"hi\"},\"scheduledAt\":\"2026-12-09T10:00:00Z\"}", r.BodyText);
        }

        [Fact]
        public async Task SendIdempotencyKeyPrecedence()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(202, TestClient.MessageJson).Reply(202, TestClient.MessageJson);
            var p = MessageSendParams.ForText("+1", "x") with { IdempotencyKey = "body-key" };
            await client.Messages.SendAsync(p);
            await client.Messages.SendAsync(p, new RequestOptions { IdempotencyKey = "option-key" });
            Assert.Equal("body-key", handler.Requests[0].Header("Idempotency-Key"));
            Assert.Equal("option-key", handler.Requests[1].Header("Idempotency-Key"));
            Assert.Contains("\"idempotencyKey\":\"option-key\"", handler.Requests[1].BodyText);
        }

        [Fact]
        public async Task NewCallsAndFields()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"id\":\"k\",\"status\":\"cancelled\",\"stopReason\":null}")
                   .Reply(200, "{\"data\":[{\"id\":\"c\",\"phone\":null,\"username\":\"awa\",\"erasedAt\":\"2026-12-09T10:00:00Z\"}],\"hasMore\":false}")
                   .Reply(200, "{\"id\":\"w\",\"deleted\":true,\"eventsNotSent\":3}")
                   .Reply(200, "{\"id\":\"c\"}")
                   .Reply(202, TestClient.MessageJson);
            Assert.Equal("cancelled", (await client.Campaigns.CancelAsync("k")).Status);
            Assert.Equal("/v1/campaigns/k/cancel", handler.Requests[0].Uri.AbsolutePath);
            var c = (await client.Contacts.ListAsync(new ContactListParams { Erased = true })).Data[0];
            Assert.Equal("?erased=true", handler.Requests[1].Uri.Query);
            Assert.Null(c.Phone);
            Assert.Equal(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero), c.ErasedAt);
            Assert.Equal(3, (await client.WebhookEndpoints.DeleteAsync("w")).EventsNotSent);
            await client.Contacts.UpdateAsync("c", new ContactUpdateParams { Fields = new Dictionary<string, string> { ["city"] = "Man" }, RemoveFields = new[] { "shoe" } });
            Assert.Equal("{\"fields\":{\"city\":\"Man\",\"shoe\":null}}", handler.Requests[3].BodyText);
            await client.Messages.SendAsync(new MessageSendParams { Type = "text", Consent = new MarketingConsent { Note = "at the counter", At = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero) } });
            Assert.Equal("{\"type\":\"text\",\"consent\":{\"note\":\"at the counter\",\"at\":\"2026-12-01T08:00:00Z\"}}", handler.Requests[4].BodyText);
        }

        [Fact]
        public async Task ListQueryOmitsUnsetAndFormatsTimesAsZ()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"data\":[]}").Reply(200, "{\"data\":[]}");
            await client.Messages.ListAsync();
            await client.Messages.ListAsync(new MessageListParams
            {
                Limit = 10,
                Before = new DateTimeOffset(2026, 12, 9, 8, 30, 0, 500, TimeSpan.FromHours(-5)),
                Direction = "out",
                ClientRef = "a b&c",
            });
            Assert.Equal("https://api.example.test/v1/messages", handler.Requests[0].Uri.ToString());
            Assert.Equal("?limit=10&before=2026-12-09T13%3A30%3A00.5Z&direction=out&clientRef=a%20b%26c", handler.Requests[1].Uri.Query);
            Assert.Null(handler.Requests[0].ContentType);
        }

        [Fact]
        public async Task PathParamsAreEscaped()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, TestClient.MessageJson);
            await client.Messages.GetAsync("a/b c");
            Assert.Equal("/v1/messages/a%2Fb%20c", handler.Requests[0].Uri.AbsolutePath);
        }

        [Fact]
        public async Task PricingQuoteSendsBoolAsText()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"currency\":\"XOF\",\"country\":\"CI\",\"market\":null,\"category\":\"service\",\"free\":true,\"priceMicros\":0}");
            var q = await client.Pricing.QuoteAsync(new PriceQuoteParams { To = "+225", Category = "service", InServiceWindow = false });
            Assert.True(q.Free);
            Assert.Equal("?to=%2B225&category=service&inServiceWindow=false", handler.Requests[0].Uri.Query);
        }

        [Fact]
        public async Task PatchSendsOnlySetFields()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"id\":\"ct_1\",\"phone\":\"+1\",\"name\":\"A\",\"email\":null,\"language\":null,\"country\":null,\"fields\":{},\"tags\":[],\"consent\":\"unknown\",\"optedOut\":false,\"restricted\":false,\"lastSeenAt\":null,\"createdAt\":\"2026-12-01T00:00:00Z\",\"updatedAt\":\"2026-12-01T00:00:00Z\"}");
            await client.Contacts.UpdateAsync("ct_1", new ContactUpdateParams { Name = "A" });
            Assert.Equal("PATCH", handler.Requests[0].Method.Method);
            Assert.Equal("{\"name\":\"A\"}", handler.Requests[0].BodyText);
            Assert.Null(handler.Requests[0].Header("Idempotency-Key"));
        }

        [Fact]
        public async Task FileUploadSendsRawBytes()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(201, "{\"id\":\"file_1\",\"name\":\"a.png\",\"mime\":\"image/png\",\"size\":3,\"scan\":\"clean\"}")
                   .Reply(201, "{\"id\":\"file_2\",\"name\":\"b.bin\",\"mime\":\"application/octet-stream\",\"size\":2,\"scan\":\"clean\"}");
            var f = await client.Files.UploadAsync(new FileUploadParams { Name = "a.png", ContentType = "image/png", Data = new byte[] { 1, 2, 3 } });
            await client.Files.UploadAsync(new FileUploadParams { Name = "b.bin", Content = new MemoryStream(new byte[] { 9, 8 }) });
            handler.Reply(201, "{\"id\":\"file_3\"}");
            await client.Files.UploadAsync(new FileUploadParams { Name = "photo.JPG", Data = new byte[] { 1 } });
            Assert.Equal("image/jpeg", handler.Requests[2].ContentType);
            Assert.Equal("file_1", f.Id);
            Assert.Equal("?name=a.png", handler.Requests[0].Uri.Query);
            Assert.Equal("image/png", handler.Requests[0].ContentType);
            Assert.Equal(new byte[] { 1, 2, 3 }, handler.Requests[0].Body);
            Assert.Equal("application/octet-stream", handler.Requests[1].ContentType);
            Assert.Equal(new byte[] { 9, 8 }, handler.Requests[1].Body);
        }

        [Fact]
        public async Task HandoverSendsEmptyObjectWithoutReason()
        {
            var (client, handler, _) = TestClient.Create();
            var conv = "{\"id\":\"cv_1\",\"numberId\":\"n\",\"contactId\":\"c\",\"contact\":{\"phone\":\"+1\",\"name\":null},\"status\":\"open\",\"handler\":\"human\",\"assigneeId\":null,\"teamId\":null,\"priority\":\"normal\",\"tags\":[],\"lastInboundAt\":null,\"lastMessageAt\":null,\"closedAt\":null,\"createdAt\":\"2026-12-01T00:00:00Z\"}";
            handler.Reply(200, conv);
            var c = await client.Conversations.HandoverAsync("cv_1");
            Assert.Equal("+1", c.Contact.Phone);
            Assert.Equal("{}", handler.Requests[0].BodyText);
        }

        [Fact]
        public async Task OneKeyCoversABatch()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"accepted\":1,\"refused\":1,\"results\":[{\"index\":0,\"ok\":true,\"message\":" + TestClient.MessageJson + "},{\"index\":1,\"ok\":false,\"error\":{\"code\":\"invalid\",\"message\":\"bad\",\"field\":\"to\"}}]}");
            var first = MessageSendParams.ForText("+1", "a");
            var second = MessageSendParams.ForText("+2", "b") with { IdempotencyKey = "mine" };
            var p = new MessageSendBatchParams { Messages = new[] { first, second } };
            var answer = await client.Messages.SendBatchAsync(p);

            Assert.True(answer.Results[0].Ok);
            Assert.Equal("msg_1", answer.Results[0].Message!.Id);
            Assert.False(answer.Results[1].Ok);
            Assert.Equal("to", answer.Results[1].Error!.Field);

            using var doc = JsonDocument.Parse(handler.Requests[0].BodyText);
            var messages = doc.RootElement.GetProperty("messages");
            Assert.False(messages[0].TryGetProperty("idempotencyKey", out _));
            Assert.Equal("mine", messages[1].GetProperty("idempotencyKey").GetString());
            Assert.True(Guid.TryParse(handler.Requests[0].Header("Idempotency-Key"), out _));
        }

        [Fact]
        public async Task NonAsciiTextIsSentAsIs()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(202, TestClient.MessageJson);
            await client.Messages.SendAsync(MessageSendParams.ForText("+225", "Ça marche 👍"));
            Assert.Contains("\"to\":\"+225\"", handler.Requests[0].BodyText);
            Assert.Contains("Ça marche", handler.Requests[0].BodyText);
            using var doc = JsonDocument.Parse(handler.Requests[0].Body);
            Assert.Equal("Ça marche 👍", doc.RootElement.GetProperty("text").GetProperty("body").GetString());
        }
    }
}
