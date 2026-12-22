using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Toutye.Internal;

namespace Toutye
{
    /// <summary>Create, list, change and erase contacts.</summary>
    public sealed class ContactsResource
    {
        private readonly Transport _t;

        internal ContactsResource(Transport transport) => _t = transport;

        /// <summary>Creates a contact.</summary>
        public Task<Contact> CreateAsync(ContactCreateParams parameters, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            return _t.SendAsync<Contact>(HttpMethod.Post, "/v1/contacts", null, RequestBody.Json(parameters), requestOptions, cancellationToken);
        }

        /// <summary>Lists contacts, newest first (one page).</summary>
        public Task<ContactList> ListAsync(ContactListParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            var p = parameters ?? new ContactListParams();
            var q = new Query().Add("limit", p.Limit).Add("before", p.Before).Add("beforeId", p.BeforeId).Add("search", p.Search).Add("tag", p.Tag).Add("phone", p.Phone).Add("erased", p.Erased);
            return _t.SendAsync<ContactList>(HttpMethod.Get, "/v1/contacts", q, null, requestOptions, cancellationToken);
        }

        /// <summary>Lists every contact, newest first, fetching pages as needed.</summary>
        public IAsyncEnumerable<Contact> ListAutoPagingAsync(ContactListParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            var p = parameters ?? new ContactListParams();
            return Paging.AutoPageAsync<Contact>(
                p.Before,
                p.BeforeId,
                async (before, beforeId, ct) => { var page = await ListAsync(p with { Before = before, BeforeId = beforeId }, requestOptions, ct).ConfigureAwait(false); return (page.Data, page.HasMore); },
                c => c.CreatedAt,
                c => c.Id,
                cancellationToken);
        }

        /// <summary>Gets a contact.</summary>
        public Task<Contact> GetAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Contact>(HttpMethod.Get, "/v1/contacts/" + Transport.Escape(id), null, null, requestOptions, cancellationToken);

        /// <summary>Changes a contact. Never retried.</summary>
        public Task<Contact> UpdateAsync(string id, ContactUpdateParams parameters, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            var body = parameters;
            if (parameters.RemoveFields != null)
            {
                // The API removes a field when its value is null.
                var fields = new Dictionary<string, string>(parameters.Fields ?? new Dictionary<string, string>());
                foreach (var name in parameters.RemoveFields) fields[name] = null!;
                body = parameters with { Fields = fields };
            }
            return _t.SendAsync<Contact>(Transport.MethodPatch, "/v1/contacts/" + Transport.Escape(id), null, RequestBody.Json(body), requestOptions, cancellationToken);
        }

        /// <summary>Asks to erase a person's data (202). It is done within minutes: the event <c>contact.erased</c> says when.</summary>
        public Task<ContactErase> DeleteAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<ContactErase>(HttpMethod.Delete, "/v1/contacts/" + Transport.Escape(id), null, null, requestOptions, cancellationToken);

        /// <summary>Records marketing consent or opt-out.</summary>
        public Task<Contact> SetConsentAsync(string id, ContactConsentParams parameters, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            return _t.SendAsync<Contact>(HttpMethod.Post, "/v1/contacts/" + Transport.Escape(id) + "/consent", null, RequestBody.Json(parameters), requestOptions, cancellationToken);
        }
    }

    /// <summary>List, read, close and hand over conversations.</summary>
    public sealed class ConversationsResource
    {
        private readonly Transport _t;

        internal ConversationsResource(Transport transport) => _t = transport;

        /// <summary>Lists conversations, newest first (one page).</summary>
        public Task<ConversationList> ListAsync(ConversationListParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            var p = parameters ?? new ConversationListParams();
            var q = new Query().Add("limit", p.Limit).Add("before", p.Before).Add("beforeId", p.BeforeId).Add("status", p.Status)
                .Add("numberId", p.NumberId).Add("contactId", p.ContactId).Add("handler", p.Handler);
            return _t.SendAsync<ConversationList>(HttpMethod.Get, "/v1/conversations", q, null, requestOptions, cancellationToken);
        }

        /// <summary>Lists every conversation, newest first, fetching pages as needed.</summary>
        public IAsyncEnumerable<Conversation> ListAutoPagingAsync(ConversationListParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            var p = parameters ?? new ConversationListParams();
            return Paging.AutoPageAsync<Conversation>(
                p.Before,
                p.BeforeId,
                async (before, beforeId, ct) => { var page = await ListAsync(p with { Before = before, BeforeId = beforeId }, requestOptions, ct).ConfigureAwait(false); return (page.Data, page.HasMore); },
                c => c.CreatedAt,
                c => c.Id,
                cancellationToken);
        }

        /// <summary>Gets a conversation with its latest messages.</summary>
        public Task<ConversationWithMessages> GetAsync(string id, ConversationGetParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            var q = new Query().Add("limit", parameters?.Limit);
            return _t.SendAsync<ConversationWithMessages>(HttpMethod.Get, "/v1/conversations/" + Transport.Escape(id), q, null, requestOptions, cancellationToken);
        }

        /// <summary>Closes a conversation.</summary>
        public Task<Conversation> CloseAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Conversation>(HttpMethod.Post, "/v1/conversations/" + Transport.Escape(id) + "/close", null, null, requestOptions, cancellationToken);

        /// <summary>Hands a conversation over to your team.</summary>
        public Task<Conversation> HandoverAsync(string id, ConversationHandoverParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Conversation>(HttpMethod.Post, "/v1/conversations/" + Transport.Escape(id) + "/handover", null,
                RequestBody.Json(parameters ?? new ConversationHandoverParams()), requestOptions, cancellationToken);
    }
}
