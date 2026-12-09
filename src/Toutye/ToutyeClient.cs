using System;
using System.Net.Http;
using System.Threading;
using Toutye.Internal;

namespace Toutye
{
    /// <summary>
    /// The Toutye API client. Create one and reuse it; it is safe to share between threads.
    /// </summary>
    public sealed class ToutyeClient : IDisposable
    {
        /// <summary>The library version.</summary>
        public const string Version = Transport.Version;

        private readonly HttpClient _http;
        private readonly bool _ownsHttp;

        /// <summary>Creates a client.</summary>
        /// <param name="apiKey">The API key; when null, the <c>TOUTYE_API_KEY</c> environment variable.</param>
        /// <param name="options">Settings; defaults when null.</param>
        /// <exception cref="ArgumentException">No API key was given or found.</exception>
        public ToutyeClient(string? apiKey = null, ToutyeClientOptions? options = null)
        {
            var key = apiKey ?? Environment.GetEnvironmentVariable("TOUTYE_API_KEY");
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("No API key: pass one or set TOUTYE_API_KEY.", nameof(apiKey));
            }
            var opts = options ?? new ToutyeClientOptions();
            if (opts.MaxRetries < 0) throw new ArgumentOutOfRangeException(nameof(options), "MaxRetries must be 0 or more.");
            var baseUrl = (string.IsNullOrWhiteSpace(opts.BaseUrl) ? ToutyeClientOptions.DefaultBaseUrl : opts.BaseUrl).TrimEnd('/');

            if (opts.HttpClient != null)
            {
                _http = opts.HttpClient;
                _ownsHttp = false;
            }
            else
            {
                _http = opts.HttpMessageHandler != null ? new HttpClient(opts.HttpMessageHandler, disposeHandler: false) : new HttpClient();
                _http.Timeout = Timeout.InfiniteTimeSpan;
                _ownsHttp = true;
            }

            var transport = new Transport(_http, key!, baseUrl, opts);
            BaseUrl = baseUrl;
            Messages = new MessagesResource(transport);
            Contacts = new ContactsResource(transport);
            Conversations = new ConversationsResource(transport);
            Templates = new TemplatesResource(transport);
            Campaigns = new CampaignsResource(transport);
            Files = new FilesResource(transport);
            Account = new AccountResource(transport);
            Numbers = new NumbersResource(transport);
            Wallet = new WalletResource(transport);
            Pricing = new PricingResource(transport);
            WebhookEndpoints = new WebhookEndpointsResource(transport);
            Events = new EventsResource(transport);
        }

        /// <summary>The API address in use.</summary>
        public string BaseUrl { get; }

        /// <summary>Messages.</summary>
        public MessagesResource Messages { get; }
        /// <summary>Contacts.</summary>
        public ContactsResource Contacts { get; }
        /// <summary>Conversations.</summary>
        public ConversationsResource Conversations { get; }
        /// <summary>Templates.</summary>
        public TemplatesResource Templates { get; }
        /// <summary>Campaigns.</summary>
        public CampaignsResource Campaigns { get; }
        /// <summary>Files.</summary>
        public FilesResource Files { get; }
        /// <summary>Your account.</summary>
        public AccountResource Account { get; }
        /// <summary>Your numbers.</summary>
        public NumbersResource Numbers { get; }
        /// <summary>Your wallet.</summary>
        public WalletResource Wallet { get; }
        /// <summary>Prices.</summary>
        public PricingResource Pricing { get; }
        /// <summary>Webhook endpoints.</summary>
        public WebhookEndpointsResource WebhookEndpoints { get; }
        /// <summary>Events.</summary>
        public EventsResource Events { get; }

        /// <summary>Disposes the HttpClient the client created; a given HttpClient is left alone.</summary>
        public void Dispose()
        {
            if (_ownsHttp) _http.Dispose();
        }
    }
}
