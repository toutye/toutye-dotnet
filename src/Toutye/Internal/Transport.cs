using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Toutye.Internal
{
    /// <summary>A request body: JSON or raw bytes.</summary>
    internal sealed class RequestBody
    {
        private RequestBody(byte[] bytes, string contentType)
        {
            Bytes = bytes;
            ContentType = contentType;
        }

        public byte[] Bytes { get; }
        public string ContentType { get; }

        public static RequestBody Json<T>(T value) =>
            new RequestBody(JsonSerializer.SerializeToUtf8Bytes(value, ToutyeJson.Options), "application/json");

        public static RequestBody Raw(byte[] bytes, string contentType) => new RequestBody(bytes, contentType);
    }

    /// <summary>Builds a query string, leaving out unset values.</summary>
    internal sealed class Query
    {
        private readonly List<KeyValuePair<string, string>> _items = new List<KeyValuePair<string, string>>();

        public Query Add(string name, string? value)
        {
            if (value != null) _items.Add(new KeyValuePair<string, string>(name, value));
            return this;
        }

        public Query Add(string name, int? value) =>
            Add(name, value?.ToString(CultureInfo.InvariantCulture));

        public Query Add(string name, bool? value) =>
            Add(name, value.HasValue ? (value.Value ? "true" : "false") : null);

        public Query Add(string name, DateTimeOffset? value) =>
            Add(name, value.HasValue ? ToutyeJson.FormatTime(value.Value) : null);

        public override string ToString()
        {
            if (_items.Count == 0) return string.Empty;
            return "?" + string.Join("&", _items.Select(i => Uri.EscapeDataString(i.Key) + "=" + Uri.EscapeDataString(i.Value)));
        }
    }

    internal sealed class Transport
    {
        internal const string Version = "1.0.0";
        internal const string UserAgent = "toutye-dotnet/" + Version;
        private static readonly HttpMethod Patch = new HttpMethod("PATCH");
        private static readonly object RandomLock = new object();
        private static readonly Random SharedRandom = new Random();

        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly string _baseUrl;
        private readonly ToutyeClientOptions _options;

        public Transport(HttpClient http, string apiKey, string baseUrl, ToutyeClientOptions options)
        {
            _http = http;
            _apiKey = apiKey;
            _baseUrl = baseUrl;
            _options = options;
        }

        public static string Escape(string pathSegment) => Uri.EscapeDataString(pathSegment);

        public static HttpMethod MethodPatch => Patch;

        public async Task<T> SendAsync<T>(
            HttpMethod method,
            string path,
            Query? query,
            RequestBody? body,
            RequestOptions? requestOptions,
            CancellationToken cancellationToken,
            string? idempotencyKey = null)
        {
            var key = requestOptions?.IdempotencyKey ?? idempotencyKey;
            var retryEligible = method == HttpMethod.Get || method == HttpMethod.Delete || (method == HttpMethod.Post && key != null);
            var maxRetries = Math.Max(0, requestOptions?.MaxRetries ?? _options.MaxRetries);
            var timeout = requestOptions?.Timeout ?? _options.Timeout;
            var attempts = retryEligible ? 1 + maxRetries : 1;
            var url = _baseUrl + path + (query?.ToString() ?? string.Empty);

            for (var attempt = 1; ; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Outcome outcome = await AttemptAsync(method, url, body, key, timeout, cancellationToken).ConfigureAwait(false);
                if (outcome.Error == null)
                {
                    try
                    {
                        var value = JsonSerializer.Deserialize<T>(outcome.Body, ToutyeJson.Options);
                        if (value == null) throw new JsonException("empty answer");
                        return value;
                    }
                    catch (JsonException e)
                    {
                        throw new ToutyeException(outcome.Status, "invalid_response", "The answer could not be read: " + e.Message, null, outcome.RequestId, e);
                    }
                }

                var retryable = outcome.Status == 0 || outcome.Status == 429 || outcome.Status >= 500;
                if (!retryable || attempt >= attempts)
                {
                    throw outcome.Error;
                }
                var delay = RetryDelay(attempt, outcome.RetryAfter);
                await _options.Sleep(delay, cancellationToken).ConfigureAwait(false);
            }
        }

        internal TimeSpan RetryDelay(int retryNumber, TimeSpan? retryAfter)
        {
            if (retryAfter.HasValue)
            {
                var value = retryAfter.Value;
                if (value < TimeSpan.Zero) value = TimeSpan.Zero;
                return value > TimeSpan.FromSeconds(60) ? TimeSpan.FromSeconds(60) : value;
            }
            var baseSeconds = Math.Min(0.5 * Math.Pow(2, retryNumber - 1), 8.0);
            double r;
            if (_options.Random != null)
            {
                r = _options.Random();
            }
            else
            {
                lock (RandomLock) r = SharedRandom.NextDouble();
            }
            return TimeSpan.FromSeconds(baseSeconds * (0.75 + 0.25 * r));
        }

        private sealed class Outcome
        {
            public int Status;
            public byte[] Body = Array.Empty<byte>();
            public string? RequestId;
            public TimeSpan? RetryAfter;
            public ToutyeException? Error;
        }

        private async Task<Outcome> AttemptAsync(HttpMethod method, string url, RequestBody? body, string? idempotencyKey, TimeSpan timeout, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(method, url);
            request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + _apiKey);
            request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            if (idempotencyKey != null)
            {
                request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
            }
            if (body != null)
            {
                var content = new ByteArrayContent(body.Bytes);
                content.Headers.TryAddWithoutValidation("Content-Type", body.ContentType);
                request.Content = content;
            }

            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            if (timeout > TimeSpan.Zero && timeout != System.Threading.Timeout.InfiniteTimeSpan)
            {
                timeoutSource.CancelAfter(timeout);
            }

            HttpResponseMessage response;
            byte[] bytes;
            try
            {
                response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutSource.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException e)
            {
                return new Outcome { Error = new ConnectionException("The request timed out after " + timeout.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s.", e) };
            }
            catch (HttpRequestException e)
            {
                return new Outcome { Error = new ConnectionException("Could not reach Toutye: " + e.Message, e) };
            }

            using (response)
            {
                try
                {
#if NET5_0_OR_GREATER
                    bytes = await response.Content.ReadAsByteArrayAsync(timeoutSource.Token).ConfigureAwait(false);
#else
                    bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
#endif
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception e) when (e is OperationCanceledException || e is HttpRequestException || e is System.IO.IOException)
                {
                    return new Outcome { Error = new ConnectionException("The answer was cut off: " + e.Message, e) };
                }

                var status = (int)response.StatusCode;
                var requestId = Header(response, "X-Request-Id");
                if (status >= 200 && status < 300)
                {
                    return new Outcome { Status = status, Body = bytes, RequestId = requestId };
                }
                var retryAfter = ParseRetryAfter(response);
                return new Outcome
                {
                    Status = status,
                    Body = bytes,
                    RequestId = requestId,
                    RetryAfter = retryAfter,
                    Error = MapError(status, bytes, requestId, retryAfter),
                };
            }
        }

        private static string? Header(HttpResponseMessage response, string name)
        {
            if (response.Headers.TryGetValues(name, out var values))
            {
                var first = values.FirstOrDefault();
                if (!string.IsNullOrEmpty(first)) return first;
            }
            return null;
        }

        internal static TimeSpan? ParseRetryAfter(HttpResponseMessage response)
        {
            var raw = Header(response, "Retry-After");
            if (raw == null) return null;
            raw = raw.Trim();
            if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds))
            {
                return TimeSpan.FromSeconds(Math.Max(0, seconds));
            }
            if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
            {
                var wait = date - DateTimeOffset.UtcNow;
                return wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
            }
            return null;
        }

        internal static ToutyeException MapError(int status, byte[] body, string? requestId, TimeSpan? retryAfter)
        {
            string? code = null;
            string? message = null;
            string? field = null;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.ValueKind == JsonValueKind.Object
                    && doc.RootElement.TryGetProperty("error", out var error)
                    && error.ValueKind == JsonValueKind.Object
                    && error.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String
                    && error.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                {
                    code = c.GetString();
                    message = m.GetString();
                    if (error.TryGetProperty("field", out var f) && f.ValueKind == JsonValueKind.String)
                    {
                        field = f.GetString();
                    }
                }
            }
            catch (JsonException)
            {
            }

            if (code == null || message == null)
            {
                code = "http_error";
                message = "HTTP " + status.ToString(CultureInfo.InvariantCulture);
                var text = Encoding.UTF8.GetString(body).Trim();
                if (text.Length > 0)
                {
                    message += ": " + (text.Length > 200 ? text.Substring(0, 200) : text);
                }
            }

            switch (status)
            {
                case 400:
                case 422:
                    return new ValidationException(status, code, message, field, requestId);
                case 401:
                    return new AuthenticationException(status, code, message, field, requestId);
                case 403:
                    return new PermissionException(status, code, message, field, requestId);
                case 404:
                    return new NotFoundException(status, code, message, field, requestId);
                case 409:
                    return new ConflictException(status, code, message, field, requestId);
                case 429:
                    return new RateLimitException(status, code, message, field, requestId, retryAfter);
                default:
                    return status >= 500
                        ? new ServerException(status, code, message, field, requestId)
                        : new ToutyeException(status, code, message, field, requestId);
            }
        }
    }
}
