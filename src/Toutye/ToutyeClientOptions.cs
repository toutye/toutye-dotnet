using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Toutye
{
    /// <summary>Settings for a <see cref="ToutyeClient"/>.</summary>
    public sealed class ToutyeClientOptions
    {
        /// <summary>The production API address.</summary>
        public const string DefaultBaseUrl = "https://api.toutye.com";

        /// <summary>The staging API address.</summary>
        public const string StagingBaseUrl = "https://api.staging.toutye.com";

        /// <summary>The API address; default <see cref="DefaultBaseUrl"/>. A trailing slash is ignored.</summary>
        public string BaseUrl { get; set; } = DefaultBaseUrl;

        /// <summary>The time limit of each attempt; default 30 seconds.</summary>
        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>How many times a failed, retry-safe request is tried again; default 2 (up to 3 attempts).</summary>
        public int MaxRetries { get; set; } = 2;

        /// <summary>An HttpClient to use. The client does not dispose it. Its own Timeout should be at least <see cref="Timeout"/>.</summary>
        public HttpClient? HttpClient { get; set; }

        /// <summary>A handler for an HttpClient the client creates and owns; ignored when <see cref="HttpClient"/> is set.</summary>
        public HttpMessageHandler? HttpMessageHandler { get; set; }

        /// <summary>Waits between attempts; replaceable in tests.</summary>
        internal Func<TimeSpan, CancellationToken, Task> Sleep { get; set; } = (delay, ct) => Task.Delay(delay, ct);

        /// <summary>The random factor in [0, 1) used for retry jitter; replaceable in tests.</summary>
        internal Func<double>? Random { get; set; }
    }

    /// <summary>Settings for one call.</summary>
    public sealed class RequestOptions
    {
        /// <summary>
        /// Sent as the <c>Idempotency-Key</c> header. On a POST it makes the call safe to retry.
        /// </summary>
        public string? IdempotencyKey { get; set; }

        /// <summary>The time limit of each attempt for this call, instead of the client's.</summary>
        public TimeSpan? Timeout { get; set; }

        /// <summary>The number of retries for this call, instead of the client's.</summary>
        public int? MaxRetries { get; set; }
    }
}
