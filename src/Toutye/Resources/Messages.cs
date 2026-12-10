using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Toutye.Internal;

namespace Toutye
{
    /// <summary>Send, list, cancel and erase messages.</summary>
    public sealed class MessagesResource
    {
        private readonly Transport _t;

        internal MessagesResource(Transport transport) => _t = transport;

        /// <summary>
        /// Sends a message (202). An <c>Idempotency-Key</c> is always sent: the request option's, else the body's
        /// <c>idempotencyKey</c>, else a new one, so the call is safe to retry.
        /// </summary>
        public Task<Message> SendAsync(MessageSendParams parameters, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            var key = requestOptions?.IdempotencyKey ?? parameters.IdempotencyKey ?? Guid.NewGuid().ToString();
            return _t.SendAsync<Message>(HttpMethod.Post, "/v1/messages", null, RequestBody.Json(parameters), requestOptions, cancellationToken, key);
        }

        /// <summary>
        /// Sends many messages in one request. An <c>Idempotency-Key</c> header is always sent (the request option's,
        /// else a new one; the server keys each message as "&lt;key&gt;:&lt;index&gt;"), and each message without an
        /// <c>idempotencyKey</c> also gets a new one (on a copy), so a retry never sends twice.
        /// </summary>
        public Task<BatchAnswer> SendBatchAsync(MessageSendBatchParams parameters, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            var filled = parameters with
            {
                Messages = parameters.Messages
                    .Select(m => m.IdempotencyKey == null ? m with { IdempotencyKey = Guid.NewGuid().ToString() } : m)
                    .ToList(),
            };
            var key = requestOptions?.IdempotencyKey ?? Guid.NewGuid().ToString();
            return _t.SendAsync<BatchAnswer>(HttpMethod.Post, "/v1/messages/batch", null, RequestBody.Json(filled), requestOptions, cancellationToken, key);
        }

        /// <summary>Lists messages, newest first (one page).</summary>
        public Task<MessageList> ListAsync(MessageListParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            var p = parameters ?? new MessageListParams();
            var q = new Query()
                .Add("limit", p.Limit).Add("before", p.Before).Add("beforeId", p.BeforeId).Add("status", p.Status).Add("direction", p.Direction)
                .Add("from", p.From).Add("conversationId", p.ConversationId).Add("contactId", p.ContactId)
                .Add("clientRef", p.ClientRef).Add("since", p.Since);
            return _t.SendAsync<MessageList>(HttpMethod.Get, "/v1/messages", q, null, requestOptions, cancellationToken);
        }

        /// <summary>Lists every message, newest first, fetching pages as needed.</summary>
        public IAsyncEnumerable<Message> ListAutoPagingAsync(MessageListParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            var p = parameters ?? new MessageListParams();
            return Paging.AutoPageAsync<Message>(
                p.Before,
                p.BeforeId,
                async (before, beforeId, ct) => { var page = await ListAsync(p with { Before = before, BeforeId = beforeId }, requestOptions, ct).ConfigureAwait(false); return (page.Data, page.HasMore); },
                m => m.CreatedAt,
                m => m.Id,
                cancellationToken);
        }

        /// <summary>Gets a message.</summary>
        public Task<Message> GetAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Message>(HttpMethod.Get, "/v1/messages/" + Transport.Escape(id), null, null, requestOptions, cancellationToken);

        /// <summary>Cancels a scheduled message.</summary>
        public Task<Message> CancelAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Message>(HttpMethod.Post, "/v1/messages/" + Transport.Escape(id) + "/cancel", null, null, requestOptions, cancellationToken);

        /// <summary>Erases a message's content.</summary>
        public Task<Message> EraseAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Message>(HttpMethod.Delete, "/v1/messages/" + Transport.Escape(id), null, null, requestOptions, cancellationToken);
    }
}
