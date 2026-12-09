using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Toutye.Tests
{
    public class PagingTests
    {
        [Fact]
        public async Task WalksPagesUsingLastCreatedAt()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"data\":[" + TestClient.MessageAt("m1", "2026-12-09T10:00:03Z") + "," + TestClient.MessageAt("m2", "2026-12-09T10:00:02.5Z") + "]}")
                   .Reply(200, "{\"data\":[" + TestClient.MessageAt("m3", "2026-12-09T10:00:01Z") + "," + TestClient.MessageAt("m4", "2026-12-09T10:00:01Z") + "]}")
                   .Reply(200, "{\"data\":[]}");
            var ids = new List<string>();
            await foreach (var m in client.Messages.ListAutoPagingAsync(new MessageListParams { Limit = 2, Status = "delivered" }))
            {
                ids.Add(m.Id);
            }
            Assert.Equal(new[] { "m1", "m2", "m3", "m4" }, ids);
            Assert.Equal(3, handler.Requests.Count);
            Assert.Equal("?limit=2&status=delivered", handler.Requests[0].Uri.Query);
            Assert.Equal("?limit=2&before=2026-12-09T10%3A00%3A02.5Z&beforeId=m2&status=delivered", handler.Requests[1].Uri.Query);
            Assert.Equal("?limit=2&before=2026-12-09T10%3A00%3A01Z&beforeId=m4&status=delivered", handler.Requests[2].Uri.Query);
        }

        [Fact]
        public async Task StopsWhenCursorDoesNotMove()
        {
            var (client, handler, _) = TestClient.Create();
            var page = "{\"data\":[" + TestClient.MessageAt("m1", "2026-12-09T10:00:00Z") + "]}";
            handler.Reply(200, page).Reply(200, page);
            var count = 0;
            await foreach (var _ in client.Messages.ListAutoPagingAsync()) count++;
            Assert.Equal(2, count);
            Assert.Equal(2, handler.Requests.Count);
        }

        [Fact]
        public async Task EventsPageByCreated()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"data\":[{\"id\":\"evt_1\",\"type\":\"message.sent\",\"created\":\"2026-12-09T09:00:00.000Z\",\"data\":{\"messageId\":\"m\"}}]}")
                   .Reply(200, "{\"data\":[]}");
            var events = new List<Event>();
            await foreach (var e in client.Events.ListAutoPagingAsync(new EventListParams { Type = "message.sent" })) events.Add(e);
            Assert.Single(events);
            Assert.Equal("m", events[0].Data["messageId"].GetString());
            Assert.Equal("?before=2026-12-09T09%3A00%3A00Z&beforeId=evt_1&type=message.sent", handler.Requests[1].Uri.Query);
        }

        [Fact]
        public async Task HonoursCancellation()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"data\":[" + TestClient.MessageAt("m1", "2026-12-09T10:00:03Z") + "," + TestClient.MessageAt("m2", "2026-12-09T10:00:02Z") + "]}");
            using var cts = new CancellationTokenSource();
            var seen = 0;
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            {
                await foreach (var _ in client.Messages.ListAutoPagingAsync().WithCancellation(cts.Token))
                {
                    seen++;
                    cts.Cancel();
                }
            });
            Assert.Equal(1, seen);
            Assert.Single(handler.Requests);
        }

        [Fact]
        public async Task ShortPageStopsWhenLimitSet()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"data\":[" + TestClient.MessageAt("c1", "2026-12-09T10:00:03Z") + "]}");
            var count = 0;
            await foreach (var _ in client.Contacts.ListAutoPagingAsync(new ContactListParams { Limit = 5 })) count++;
            Assert.Equal(1, count);
            Assert.Single(handler.Requests);
        }

        [Fact]
        public async Task ShortPageWithoutLimitContinues()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"data\":[" + TestClient.MessageAt("m1", "2026-12-09T10:00:03Z") + "]}")
                   .Reply(200, "{\"data\":[]}");
            var count = 0;
            await foreach (var _ in client.Messages.ListAutoPagingAsync()) count++;
            Assert.Equal(1, count);
            Assert.Equal(2, handler.Requests.Count);
            Assert.Equal("?before=2026-12-09T10%3A00%3A03Z&beforeId=m1", handler.Requests[1].Uri.Query);
        }

        [Fact]
        public async Task CallerBeforeIdIsSentOnFirstPage()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, "{\"data\":[]}");
            await foreach (var _ in client.Conversations.ListAutoPagingAsync(new ConversationListParams { Before = new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero), BeforeId = "cv_9" })) { }
            Assert.Equal("?before=2026-12-09T00%3A00%3A00Z&beforeId=cv_9", handler.Requests[0].Uri.Query);
        }
    }
}
