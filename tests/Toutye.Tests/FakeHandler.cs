using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Toutye.Tests
{
    internal sealed record Recorded(HttpMethod Method, Uri Uri, Dictionary<string, string> Headers, string? ContentType, byte[] Body)
    {
        public string BodyText => Encoding.UTF8.GetString(Body);
        public string? Header(string name) => Headers.TryGetValue(name.ToLowerInvariant(), out var v) ? v : null;
    }

    internal sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _responses = new();
        public List<Recorded> Requests { get; } = new();

        public FakeHandler Reply(int status, string body, params (string Name, string Value)[] headers)
        {
            _responses.Enqueue(_ =>
            {
                var r = new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
                foreach (var h in headers) r.Headers.TryAddWithoutValidation(h.Name, h.Value);
                return r;
            });
            return this;
        }

        public FakeHandler Throw(Exception e)
        {
            _responses.Enqueue(_ => throw e);
            return this;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var headers = request.Headers.ToDictionary(h => h.Key.ToLowerInvariant(), h => string.Join(",", h.Value));
            byte[] body = Array.Empty<byte>();
            string? contentType = null;
            if (request.Content != null)
            {
                body = await request.Content.ReadAsByteArrayAsync(cancellationToken);
                contentType = request.Content.Headers.ContentType?.ToString();
            }
            Requests.Add(new Recorded(request.Method, request.RequestUri!, headers, contentType, body));
            if (_responses.Count == 0) throw new InvalidOperationException("No reply queued for " + request.RequestUri);
            return _responses.Dequeue()(request);
        }
    }

    internal static class TestClient
    {
        public static (ToutyeClient Client, FakeHandler Handler, List<TimeSpan> Sleeps) Create(int maxRetries = 2, string baseUrl = "https://api.example.test/")
        {
            var handler = new FakeHandler();
            var sleeps = new List<TimeSpan>();
            var options = new ToutyeClientOptions
            {
                BaseUrl = baseUrl,
                MaxRetries = maxRetries,
                HttpMessageHandler = handler,
                Sleep = (d, _) => { sleeps.Add(d); return Task.CompletedTask; },
                Random = () => 1.0,
            };
            return (new ToutyeClient("tt_test_123", options), handler, sleeps);
        }

        public const string MessageJson = "{\"id\":\"msg_1\",\"conversationId\":null,\"contactId\":\"ct_1\",\"from\":\"num_1\",\"to\":\"+2250700000000\",\"direction\":\"out\",\"type\":\"text\",\"content\":{\"body\":\"hi\"},\"status\":\"queued\",\"error\":null,\"category\":\"service\",\"priceMicros\":1500,\"source\":\"api\",\"clientRef\":null,\"scheduledAt\":null,\"sentAt\":null,\"deliveredAt\":null,\"readAt\":null,\"failedAt\":null,\"erasedAt\":null,\"createdAt\":\"2026-12-09T10:00:00.123Z\",\"unknownField\":42}";

        public static string MessageAt(string id, string createdAt) =>
            MessageJson.Replace("\"msg_1\"", "\"" + id + "\"").Replace("2026-12-09T10:00:00.123Z", createdAt);
    }
}
