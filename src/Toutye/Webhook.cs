using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Toutye.Internal;

namespace Toutye
{
    /// <summary>Settings for <see cref="Webhook.Verify(byte[], IDictionary{string, string}, string, WebhookVerifyOptions?)"/>.</summary>
    public sealed class WebhookVerifyOptions
    {
        /// <summary>How far the timestamp may be from now; default 5 minutes.</summary>
        public TimeSpan Tolerance { get; set; } = TimeSpan.FromSeconds(300);

        /// <summary>The clock; default the system clock. Set it in tests.</summary>
        public Func<DateTimeOffset>? Now { get; set; }
    }

    /// <summary>Checks and reads webhook deliveries.</summary>
    public static class Webhook
    {
        /// <summary>The timestamp header (Unix seconds).</summary>
        public const string TimestampHeader = "Toutye-Timestamp";

        /// <summary>The signature header ("v1=&lt;hex&gt;[,v1=&lt;hex&gt;]").</summary>
        public const string SignatureHeader = "Toutye-Signature";

        private static readonly Dictionary<string, Type> EventTypes = new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["message.received"] = typeof(MessageReceivedEvent),
            ["message.sent"] = typeof(MessageSentEvent),
            ["message.delivered"] = typeof(MessageDeliveredEvent),
            ["message.read"] = typeof(MessageReadEvent),
            ["message.failed"] = typeof(MessageFailedEvent),
            ["conversation.opened"] = typeof(ConversationOpenedEvent),
            ["conversation.closed"] = typeof(ConversationClosedEvent),
            ["contact.opted_out"] = typeof(ContactOptedOutEvent),
            ["contact.opted_in"] = typeof(ContactOptedInEvent),
            ["contact.erased"] = typeof(ContactErasedEvent),
            ["contact.block_lifted"] = typeof(ContactBlockLiftedEvent),
            ["template.status_changed"] = typeof(TemplateStatusChangedEvent),
            ["campaign.finished"] = typeof(CampaignFinishedEvent),
            ["number.status_changed"] = typeof(NumberStatusChangedEvent),
            ["number.quality_changed"] = typeof(NumberQualityChangedEvent),
            ["wallet.low_balance"] = typeof(WalletLowBalanceEvent),
            ["wallet.top_up_received"] = typeof(WalletTopUpReceivedEvent),
            ["endpoint.verification"] = typeof(EndpointVerificationEvent),
            ["webhook.test"] = typeof(WebhookTestEvent),
        };

        /// <summary>
        /// Checks a delivery's signature and timestamp and returns the typed event.
        /// </summary>
        /// <param name="payload">The raw request body, exactly as received.</param>
        /// <param name="headers">The request headers; names are matched without regard to case.</param>
        /// <param name="secret">The endpoint's signing secret.</param>
        /// <param name="options">Tolerance and clock.</param>
        /// <exception cref="SignatureException">The delivery is not signed by the secret, or is too old.</exception>
        /// <exception cref="ToutyeException">Code <c>invalid_payload</c>: signed correctly but not a readable event.</exception>
        public static WebhookEvent Verify(byte[] payload, IDictionary<string, string> headers, string secret, WebhookVerifyOptions? options = null)
        {
            if (headers == null) throw new ArgumentNullException(nameof(headers));
            return Verify(payload, Find(headers, TimestampHeader), Find(headers, SignatureHeader), secret, options);
        }

        /// <summary>As <see cref="Verify(byte[], IDictionary{string, string}, string, WebhookVerifyOptions?)"/>, with the body as UTF-8 text.</summary>
        public static WebhookEvent Verify(string payload, IDictionary<string, string> headers, string secret, WebhookVerifyOptions? options = null) =>
            Verify(Encoding.UTF8.GetBytes(payload ?? throw new ArgumentNullException(nameof(payload))), headers, secret, options);

        /// <summary>
        /// As <see cref="Verify(byte[], IDictionary{string, string}, string, WebhookVerifyOptions?)"/>, with the two header values given directly.
        /// </summary>
        public static WebhookEvent Verify(byte[] payload, string? timestamp, string? signature, string secret, WebhookVerifyOptions? options = null)
        {
            if (payload == null) throw new ArgumentNullException(nameof(payload));
            if (secret == null) throw new ArgumentNullException(nameof(secret));
            var opts = options ?? new WebhookVerifyOptions();

            if (string.IsNullOrWhiteSpace(timestamp)) throw new SignatureException("Missing Toutye-Timestamp header.");
            if (string.IsNullOrWhiteSpace(signature)) throw new SignatureException("Missing Toutye-Signature header.");
            var ts = timestamp!.Trim();
            if (!long.TryParse(ts, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seconds))
            {
                throw new SignatureException("Toutye-Timestamp is not an integer.");
            }
            var now = (opts.Now ?? (() => DateTimeOffset.UtcNow))().ToUnixTimeSeconds();
            if (Math.Abs((decimal)now - seconds) > (decimal)opts.Tolerance.TotalSeconds)
            {
                throw new SignatureException("timestamp outside the tolerance");
            }

            var expected = Encoding.ASCII.GetBytes(Sign(secret, ts, payload));
            var matched = false;
            foreach (var part in signature!.Split(','))
            {
                var entry = part.Trim();
                if (!entry.StartsWith("v1=", StringComparison.Ordinal)) continue;
                var given = Encoding.ASCII.GetBytes(entry.Substring(3));
                if (FixedTimeEquals(given, expected)) matched = true;
            }
            if (!matched) throw new SignatureException("No signature matches the secret.");

            return Parse(payload);
        }

        /// <summary>As <see cref="Verify(byte[], string, string, string, WebhookVerifyOptions?)"/>, with the body as UTF-8 text.</summary>
        public static WebhookEvent Verify(string payload, string? timestamp, string? signature, string secret, WebhookVerifyOptions? options = null) =>
            Verify(Encoding.UTF8.GetBytes(payload ?? throw new ArgumentNullException(nameof(payload))), timestamp, signature, secret, options);

        /// <summary>The lower-case hex HMAC-SHA256 of "&lt;timestamp&gt;.&lt;payload&gt;" with the secret, as Toutye signs.</summary>
        public static string Sign(string secret, string timestamp, byte[] payload)
        {
            var prefix = Encoding.UTF8.GetBytes(timestamp + ".");
            var data = new byte[prefix.Length + payload.Length];
            Buffer.BlockCopy(prefix, 0, data, 0, prefix.Length);
            Buffer.BlockCopy(payload, 0, data, prefix.Length, payload.Length);
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(data);
            var sb = new StringBuilder(hash.Length * 2);
            foreach (var b in hash) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private static WebhookEvent Parse(byte[] payload)
        {
            try
            {
                using var doc = JsonDocument.Parse(payload);
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("type", out var typeElement) || typeElement.ValueKind != JsonValueKind.String)
                {
                    throw new ToutyeException(0, "invalid_payload", "The event has no type.");
                }
                var type = EventTypes.TryGetValue(typeElement.GetString() ?? string.Empty, out var t) ? t : typeof(UnknownEvent);
                var result = (WebhookEvent?)root.Deserialize(type, ToutyeJson.Options);
                return result ?? throw new ToutyeException(0, "invalid_payload", "The event is empty.");
            }
            catch (JsonException e)
            {
                throw new ToutyeException(0, "invalid_payload", "The event is not valid JSON: " + e.Message, null, null, e);
            }
        }

        private static string? Find(IDictionary<string, string> headers, string name)
        {
            if (headers.TryGetValue(name, out var direct)) return direct;
            foreach (var pair in headers)
            {
                if (string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase)) return pair.Value;
            }
            return null;
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
#if NETCOREAPP2_1_OR_GREATER
            return CryptographicOperations.FixedTimeEquals(a, b);
#else
            if (a.Length != b.Length) return false;
            var diff = 0;
            for (var i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
#endif
        }
    }
}
