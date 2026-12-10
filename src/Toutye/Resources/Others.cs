using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Toutye.Internal;

namespace Toutye
{
    /// <summary>Create, list and delete message templates.</summary>
    public sealed class TemplatesResource
    {
        private readonly Transport _t;

        internal TemplatesResource(Transport transport) => _t = transport;

        /// <summary>Creates a template and sends it to Meta for review.</summary>
        public Task<Template> CreateAsync(TemplateCreateParams parameters, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            return _t.SendAsync<Template>(HttpMethod.Post, "/v1/templates", null, RequestBody.Json(parameters), requestOptions, cancellationToken);
        }

        /// <summary>Lists templates.</summary>
        public Task<TemplateList> ListAsync(TemplateListParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            var q = new Query().Add("status", parameters?.Status).Add("language", parameters?.Language).Add("name", parameters?.Name);
            return _t.SendAsync<TemplateList>(HttpMethod.Get, "/v1/templates", q, null, requestOptions, cancellationToken);
        }

        /// <summary>Gets a template.</summary>
        public Task<Template> GetAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Template>(HttpMethod.Get, "/v1/templates/" + Transport.Escape(id), null, null, requestOptions, cancellationToken);

        /// <summary>Deletes a template.</summary>
        public Task<Deleted> DeleteAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Deleted>(HttpMethod.Delete, "/v1/templates/" + Transport.Escape(id), null, null, requestOptions, cancellationToken);
    }

    /// <summary>Create, list, launch and pause campaigns.</summary>
    public sealed class CampaignsResource
    {
        private readonly Transport _t;

        internal CampaignsResource(Transport transport) => _t = transport;

        /// <summary>Creates a campaign.</summary>
        public Task<Campaign> CreateAsync(CampaignCreateParams parameters, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            return _t.SendAsync<Campaign>(HttpMethod.Post, "/v1/campaigns", null, RequestBody.Json(parameters), requestOptions, cancellationToken);
        }

        /// <summary>Lists campaigns.</summary>
        public Task<CampaignList> ListAsync(CampaignListParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<CampaignList>(HttpMethod.Get, "/v1/campaigns", new Query().Add("status", parameters?.Status), null, requestOptions, cancellationToken);

        /// <summary>Gets a campaign.</summary>
        public Task<Campaign> GetAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Campaign>(HttpMethod.Get, "/v1/campaigns/" + Transport.Escape(id), null, null, requestOptions, cancellationToken);

        /// <summary>Launches a campaign.</summary>
        public Task<Campaign> LaunchAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Campaign>(HttpMethod.Post, "/v1/campaigns/" + Transport.Escape(id) + "/launch", null, null, requestOptions, cancellationToken);

        /// <summary>Pauses a campaign.</summary>
        public Task<Campaign> PauseAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Campaign>(HttpMethod.Post, "/v1/campaigns/" + Transport.Escape(id) + "/pause", null, null, requestOptions, cancellationToken);
    }

    /// <summary>Upload files to send as media.</summary>
    public sealed class FilesResource
    {
        private readonly Transport _t;

        internal FilesResource(Transport transport) => _t = transport;

        /// <summary>Uploads a file's raw bytes (not multipart) with its media type (201).</summary>
        public async Task<UploadedFile> UploadAsync(FileUploadParams parameters, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            byte[] bytes;
            if (parameters.Data != null)
            {
                bytes = parameters.Data;
            }
            else if (parameters.Content != null)
            {
                using var buffer = new MemoryStream();
#if NET5_0_OR_GREATER
                await parameters.Content.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
#else
                await parameters.Content.CopyToAsync(buffer, 81920, cancellationToken).ConfigureAwait(false);
#endif
                bytes = buffer.ToArray();
            }
            else
            {
                throw new ArgumentException("Give Data or Content.", nameof(parameters));
            }
            var body = RequestBody.Raw(bytes, parameters.ContentType ?? "application/octet-stream");
            return await _t.SendAsync<UploadedFile>(HttpMethod.Post, "/v1/files", new Query().Add("name", parameters.Name), body, requestOptions, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Your account.</summary>
    public sealed class AccountResource
    {
        private readonly Transport _t;

        internal AccountResource(Transport transport) => _t = transport;

        /// <summary>Gets your account.</summary>
        public Task<Account> GetAsync(RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Account>(HttpMethod.Get, "/v1/account", null, null, requestOptions, cancellationToken);

        /// <summary>Gets your wallet balance.</summary>
        public Task<Balance> GetBalanceAsync(RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Balance>(HttpMethod.Get, "/v1/account/balance", null, null, requestOptions, cancellationToken);
    }

    /// <summary>Your WhatsApp numbers.</summary>
    public sealed class NumbersResource
    {
        private readonly Transport _t;

        internal NumbersResource(Transport transport) => _t = transport;

        /// <summary>Lists your numbers.</summary>
        public Task<NumberList> ListAsync(RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<NumberList>(HttpMethod.Get, "/v1/numbers", null, null, requestOptions, cancellationToken);
    }

    /// <summary>Your wallet.</summary>
    public sealed class WalletResource
    {
        private readonly Transport _t;

        internal WalletResource(Transport transport) => _t = transport;

        /// <summary>Gets your wallet.</summary>
        public Task<Wallet> GetAsync(RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Wallet>(HttpMethod.Get, "/v1/wallet", null, null, requestOptions, cancellationToken);
    }

    /// <summary>Message prices.</summary>
    public sealed class PricingResource
    {
        private readonly Transport _t;

        internal PricingResource(Transport transport) => _t = transport;

        /// <summary>Prices one message.</summary>
        public Task<PriceQuote> QuoteAsync(PriceQuoteParams parameters, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            var q = new Query().Add("to", parameters.To).Add("category", parameters.Category)
                .Add("inServiceWindow", parameters.InServiceWindow).Add("numberId", parameters.NumberId);
            return _t.SendAsync<PriceQuote>(HttpMethod.Get, "/v1/pricing/quote", q, null, requestOptions, cancellationToken);
        }
    }

    /// <summary>Addresses that receive webhook events.</summary>
    public sealed class WebhookEndpointsResource
    {
        private readonly Transport _t;

        internal WebhookEndpointsResource(Transport transport) => _t = transport;

        /// <summary>Creates an endpoint; the answer carries its signing secret once.</summary>
        public Task<WebhookEndpointCreated> CreateAsync(WebhookEndpointCreateParams parameters, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            return _t.SendAsync<WebhookEndpointCreated>(HttpMethod.Post, "/v1/webhook-endpoints", null, RequestBody.Json(parameters), requestOptions, cancellationToken);
        }

        /// <summary>Lists endpoints.</summary>
        public Task<WebhookEndpointList> ListAsync(RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<WebhookEndpointList>(HttpMethod.Get, "/v1/webhook-endpoints", null, null, requestOptions, cancellationToken);

        /// <summary>Verifies an endpoint again.</summary>
        public Task<WebhookEndpoint> VerifyAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<WebhookEndpoint>(HttpMethod.Post, "/v1/webhook-endpoints/" + Transport.Escape(id) + "/verify", null, null, requestOptions, cancellationToken);

        /// <summary>Deletes an endpoint.</summary>
        public Task<Deleted> DeleteAsync(string id, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default) =>
            _t.SendAsync<Deleted>(HttpMethod.Delete, "/v1/webhook-endpoints/" + Transport.Escape(id), null, null, requestOptions, cancellationToken);
    }

    /// <summary>Past events.</summary>
    public sealed class EventsResource
    {
        private readonly Transport _t;

        internal EventsResource(Transport transport) => _t = transport;

        /// <summary>Lists events, newest first (one page).</summary>
        public Task<EventList> ListAsync(EventListParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            var p = parameters ?? new EventListParams();
            var q = new Query().Add("limit", p.Limit).Add("before", p.Before).Add("beforeId", p.BeforeId).Add("type", p.Type);
            return _t.SendAsync<EventList>(HttpMethod.Get, "/v1/events", q, null, requestOptions, cancellationToken);
        }

        /// <summary>Lists every event, newest first, fetching pages as needed.</summary>
        public IAsyncEnumerable<Event> ListAutoPagingAsync(EventListParams? parameters = null, RequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
        {
            var p = parameters ?? new EventListParams();
            return Paging.AutoPageAsync<Event>(
                p.Before,
                p.BeforeId,
                async (before, beforeId, ct) => { var page = await ListAsync(p with { Before = before, BeforeId = beforeId }, requestOptions, ct).ConfigureAwait(false); return (page.Data, page.HasMore); },
                e => e.Created,
                e => e.Id,
                cancellationToken);
        }
    }
}
