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
        private static string Page(bool hasMore, params string[] items) =>
            "{\"data\":[" + string.Join(",", items) + "],\"hasMore\":" + (hasMore ? "true" : "false") + "}";

        [Fact]
        public async Task WalksWhileHasMoreUsingLastTimeAndId()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, Page(true, TestClient.MessageAt("m1", "2026-12-09T10:00:03Z"), TestClient.MessageAt("m2", "2026-12-09T10:00:02.5Z")))
                   .Reply(200, Page(true, TestClient.MessageAt("m3", "2026-12-09T10:00:01Z"), TestClient.MessageAt("m4", "2026-12-09T10:00:01Z")))
                   .Reply(200, Page(false, TestClient.MessageAt("m5", "2026-12-09T10:00:00Z")));
            var ids = new List<string>();
            await foreach (var m in client.Messages.ListAutoPagingAsync(new MessageListParams { Limit = 2, Status = "delivered" }))
            {
                ids.Add(m.Id);
            }
            Assert.Equal(new[] { "m1", "m2", "m3", "m4", "m5" }, ids);
            Assert.Equal(3, handler.Requests.Count);
            Assert.Equal("?limit=2&status=delivered", handler.Requests[0].Uri.Query);
            Assert.Equal("?limit=2&before=2026-12-09T10%3A00%3A02.5Z&beforeId=m2&status=delivered", handler.Requests[1].Uri.Query);
            Assert.Equal("?limit=2&before=2026-12-09T10%3A00%3A01Z&beforeId=m4&status=delivered", handler.Requests[2].Uri.Query);
        }

        [Fact]
        public async Task ListAnswerCarriesHasMore()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, Page(true, TestClient.MessageJson)).Reply(200, Page(false));
            Assert.True((await client.Messages.ListAsync()).HasMore);
            Assert.False((await client.Messages.ListAsync()).HasMore);
        }

        [Fact]
        public async Task ShortPageWithHasMoreContinues()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, Page(true, TestClient.MessageAt("c1", "2026-12-09T10:00:03Z")))
                   .Reply(200, Page(false, TestClient.MessageAt("c2", "2026-12-09T10:00:02Z")));
            var ids = new List<string>();
            await foreach (var c in client.Contacts.ListAutoPagingAsync(new ContactListParams { Limit = 5 })) ids.Add(c.Id);
            Assert.Equal(new[] { "c1", "c2" }, ids);
            Assert.Equal(2, handler.Requests.Count);
            Assert.Equal("?limit=5&before=2026-12-09T10%3A00%3A03Z&beforeId=c1", handler.Requests[1].Uri.Query);
        }

        [Fact]
        public async Task FullPageWithoutHasMoreStops()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, Page(false, TestClient.MessageAt("m1", "2026-12-09T10:00:03Z"), TestClient.MessageAt("m2", "2026-12-09T10:00:02Z")));
            var count = 0;
            await foreach (var _ in client.Messages.ListAutoPagingAsync(new MessageListParams { Limit = 2 })) count++;
            Assert.Equal(2, count);
            Assert.Single(handler.Requests);
        }

        [Fact]
        public async Task TemplatesAndCampaignsArePagedAndNumbersAreOneCall()
        {
            var (client, handler, _) = TestClient.Create();
            const string a = "{\"id\":\"a\",\"createdAt\":\"2026-12-09T10:00:00Z\"}";
            const string b = "{\"id\":\"b\",\"createdAt\":\"2026-12-09T09:00:00Z\"}";
            handler.Reply(200, Page(true, a)).Reply(200, Page(false, b)).Reply(200, Page(true, a)).Reply(200, Page(false, b)).Reply(200, "{\"data\":[{\"id\":\"n1\"},{\"id\":\"n2\"}]}");
            var ids = new List<string>();
            await foreach (var t in client.Templates.ListAutoPagingAsync(new TemplateListParams { Status = "approved" })) ids.Add(t.Id);
            await foreach (var c in client.Campaigns.ListAutoPagingAsync()) ids.Add(c.Id);
            await foreach (var n in client.Numbers.ListAutoPagingAsync()) ids.Add(n.Id);
            Assert.Equal(new[] { "a", "b", "a", "b", "n1", "n2" }, ids);
            Assert.Equal("?before=2026-12-09T10%3A00%3A00Z&beforeId=a&status=approved", handler.Requests[1].Uri.Query);
            Assert.Equal("?before=2026-12-09T10%3A00%3A00Z&beforeId=a", handler.Requests[3].Uri.Query);
            Assert.Equal(5, handler.Requests.Count);
        }

        [Fact]
        public async Task EmptyPageStops()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, Page(true));
            var count = 0;
            await foreach (var _ in client.Messages.ListAutoPagingAsync()) count++;
            Assert.Equal(0, count);
            Assert.Single(handler.Requests);
        }

        [Fact]
        public async Task StopsWhenCursorDoesNotMove()
        {
            var (client, handler, _) = TestClient.Create();
            var page = Page(true, TestClient.MessageAt("m1", "2026-12-09T10:00:00Z"));
            handler.Reply(200, page).Reply(200, page);
            var count = 0;
            await foreach (var _ in client.Messages.ListAutoPagingAsync()) count++;
            Assert.Equal(2, count);
            Assert.Equal(2, handler.Requests.Count);
        }

        [Fact]
        public async Task EventsPageByCreatedAndId()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, Page(true, "{\"id\":\"evt_1\",\"type\":\"message.sent\",\"created\":\"2026-12-09T09:00:00.000Z\",\"data\":{\"messageId\":\"m\"}}"))
                   .Reply(200, Page(false));
            var events = new List<Event>();
            await foreach (var e in client.Events.ListAutoPagingAsync(new EventListParams { Type = "message.sent" })) events.Add(e);
            Assert.Single(events);
            Assert.Equal("m", events[0].Data["messageId"].GetString());
            Assert.Equal(new DateTimeOffset(2026, 12, 9, 9, 0, 0, TimeSpan.Zero), events[0].Created);
            Assert.Equal("?before=2026-12-09T09%3A00%3A00Z&beforeId=evt_1&type=message.sent", handler.Requests[1].Uri.Query);
        }

        [Fact]
        public async Task CallerBeforeIdIsSentOnFirstPage()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, Page(false));
            await foreach (var _ in client.Conversations.ListAutoPagingAsync(new ConversationListParams { Before = new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero), BeforeId = "cv_9" })) { }
            Assert.Equal("?before=2026-12-09T00%3A00%3A00Z&beforeId=cv_9", handler.Requests[0].Uri.Query);
        }

        [Fact]
        public async Task HonoursCancellation()
        {
            var (client, handler, _) = TestClient.Create();
            handler.Reply(200, Page(true, TestClient.MessageAt("m1", "2026-12-09T10:00:03Z"), TestClient.MessageAt("m2", "2026-12-09T10:00:02Z")));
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
    }
}
