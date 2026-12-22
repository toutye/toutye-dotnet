using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Toutye
{
    /// <summary>An uploaded file (the API's <c>File</c> schema).</summary>
    public sealed record UploadedFile
    {
        /// <summary>The file id, used as <c>fileId</c> when sending media.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>The file name.</summary>
        [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
        /// <summary>The media type.</summary>
        [JsonPropertyName("mime")] public string Mime { get; init; } = string.Empty;
        /// <summary>The size in bytes.</summary>
        [JsonPropertyName("size")] public long Size { get; init; }
        /// <summary>The malware scan state.</summary>
        [JsonPropertyName("scan")] public string Scan { get; init; } = string.Empty;
    }

    /// <summary>Your account.</summary>
    public sealed record Account
    {
        /// <summary>The account id.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>The name.</summary>
        [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
        /// <summary>The country code.</summary>
        [JsonPropertyName("country")] public string Country { get; init; } = string.Empty;
        /// <summary>The offer.</summary>
        [JsonPropertyName("offer")] public string Offer { get; init; } = string.Empty;
        /// <summary>The status.</summary>
        [JsonPropertyName("status")] public string Status { get; init; } = string.Empty;
        /// <summary>The language code.</summary>
        [JsonPropertyName("language")] public string Language { get; init; } = string.Empty;
        /// <summary>The time zone.</summary>
        [JsonPropertyName("timezone")] public string Timezone { get; init; } = string.Empty;
        /// <summary>The wallet currency.</summary>
        [JsonPropertyName("currency")] public string Currency { get; init; } = string.Empty;
        /// <summary><c>test</c> or <c>live</c>: the mode of the key used.</summary>
        [JsonPropertyName("keyMode")] public string KeyMode { get; init; } = string.Empty;
        /// <summary>When it was created.</summary>
        [JsonPropertyName("createdAt")] public DateTimeOffset CreatedAt { get; init; }
    }

    /// <summary>Your wallet balance.</summary>
    public sealed record Balance
    {
        /// <summary>The currency.</summary>
        [JsonPropertyName("currency")] public string Currency { get; init; } = string.Empty;
        /// <summary>Available micros.</summary>
        [JsonPropertyName("availableMicros")] public long AvailableMicros { get; init; }
        /// <summary>Held micros.</summary>
        [JsonPropertyName("heldMicros")] public long HeldMicros { get; init; }
        /// <summary>The available amount, formatted.</summary>
        [JsonPropertyName("available")] public string Available { get; init; } = string.Empty;
    }

    /// <summary>One of your WhatsApp numbers.</summary>
    public sealed record Number
    {
        /// <summary>The number id, used as <c>from</c>.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>The phone.</summary>
        [JsonPropertyName("phone")] public string Phone { get; init; } = string.Empty;
        /// <summary>The display name.</summary>
        [JsonPropertyName("displayName")] public string? DisplayName { get; init; }
        /// <summary>The kind of number.</summary>
        [JsonPropertyName("kind")] public string Kind { get; init; } = string.Empty;
        /// <summary>The status.</summary>
        [JsonPropertyName("status")] public string Status { get; init; } = string.Empty;
        /// <summary>Meta's quality rating.</summary>
        [JsonPropertyName("qualityRating")] public string? QualityRating { get; init; }
        /// <summary>Meta's messaging limit.</summary>
        [JsonPropertyName("messagingLimit")] public string? MessagingLimit { get; init; }
        /// <summary>Different people you may write to first in 24 hours; null without a limit.</summary>
        [JsonPropertyName("newPeoplePerDay")] public int? NewPeoplePerDay { get; init; }
        /// <summary>How many of them are left now; null without a limit.</summary>
        [JsonPropertyName("newPeopleLeft")] public int? NewPeopleLeft { get; init; }
        /// <summary>false while Meta has not said the limit: the lowest one counts until then.</summary>
        [JsonPropertyName("limitKnown")] public bool LimitKnown { get; init; }
        /// <summary>Whether sending is paused.</summary>
        [JsonPropertyName("paused")] public bool Paused { get; init; }
    }

    /// <summary>A list of numbers.</summary>
    public sealed record NumberList
    {
        /// <summary>The numbers.</summary>
        [JsonPropertyName("data")] public IReadOnlyList<Number> Data { get; init; } = Array.Empty<Number>();
    }

    /// <summary>Your wallet.</summary>
    public sealed record Wallet
    {
        /// <summary>The currency.</summary>
        [JsonPropertyName("currency")] public string Currency { get; init; } = string.Empty;
        /// <summary>Available micros.</summary>
        [JsonPropertyName("availableMicros")] public long AvailableMicros { get; init; }
        /// <summary>Held micros.</summary>
        [JsonPropertyName("heldMicros")] public long HeldMicros { get; init; }
    }

    /// <summary>The price of one message.</summary>
    public sealed record PriceQuote
    {
        /// <summary>The currency.</summary>
        [JsonPropertyName("currency")] public string Currency { get; init; } = string.Empty;
        /// <summary>The recipient's country.</summary>
        [JsonPropertyName("country")] public string? Country { get; init; }
        /// <summary>The pricing market.</summary>
        [JsonPropertyName("market")] public string? Market { get; init; }
        /// <summary>The category.</summary>
        [JsonPropertyName("category")] public string Category { get; init; } = string.Empty;
        /// <summary>Whether it is free.</summary>
        [JsonPropertyName("free")] public bool Free { get; init; }
        /// <summary>The price in micros.</summary>
        [JsonPropertyName("priceMicros")] public long PriceMicros { get; init; }
    }

    /// <summary>An address that receives webhook events.</summary>
    public record WebhookEndpoint
    {
        /// <summary>The endpoint id.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>The account.</summary>
        [JsonPropertyName("accountId")] public string AccountId { get; init; } = string.Empty;
        /// <summary>The https address.</summary>
        [JsonPropertyName("url")] public string Url { get; init; } = string.Empty;
        /// <summary><c>live</c>: it gets the events of your real numbers. <c>test</c>: those of the free trial.</summary>
        [JsonPropertyName("mode")] public string Mode { get; init; } = string.Empty;
        /// <summary>The events it receives.</summary>
        [JsonPropertyName("events")] public IReadOnlyList<string> Events { get; init; } = Array.Empty<string>();
        /// <summary>The status.</summary>
        [JsonPropertyName("status")] public string Status { get; init; } = string.Empty;
        /// <summary>Until when the previous secret still signs.</summary>
        [JsonPropertyName("previousValidUntil")] public DateTimeOffset? PreviousValidUntil { get; init; }
        /// <summary>Since when deliveries fail.</summary>
        [JsonPropertyName("failingSince")] public DateTimeOffset? FailingSince { get; init; }
        /// <summary>When it was created.</summary>
        [JsonPropertyName("createdAt")] public DateTimeOffset CreatedAt { get; init; }
    }

    /// <summary>A new webhook endpoint, with its signing secret (shown once).</summary>
    public sealed record WebhookEndpointCreated : WebhookEndpoint
    {
        /// <summary>The signing secret. Keep it; it is shown once.</summary>
        [JsonPropertyName("secret")] public string Secret { get; init; } = string.Empty;
        /// <summary>Whether the address answered the verification.</summary>
        [JsonPropertyName("verified")] public bool Verified { get; init; }
        /// <summary>Why verification failed.</summary>
        [JsonPropertyName("problem")] public string? Problem { get; init; }
    }

    /// <summary>A list of webhook endpoints.</summary>
    public sealed record WebhookEndpointList
    {
        /// <summary>The endpoints.</summary>
        [JsonPropertyName("data")] public IReadOnlyList<WebhookEndpoint> Data { get; init; } = Array.Empty<WebhookEndpoint>();
    }

    /// <summary>An event, as listed by <c>GET /v1/events</c>. Use <see cref="Webhook"/> to read typed deliveries.</summary>
    public sealed record Event
    {
        /// <summary>The event id; the same event sent again keeps it.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>The event type.</summary>
        [JsonPropertyName("type")] public string Type { get; init; } = string.Empty;
        /// <summary>When it happened.</summary>
        [JsonPropertyName("created")] public DateTimeOffset Created { get; init; }
        /// <summary>false for an event of the free trial or a test; true for a real one.</summary>
        [JsonPropertyName("livemode")] public bool Livemode { get; init; }
        /// <summary>What happened; fields depend on the type.</summary>
        [JsonPropertyName("data")] public IReadOnlyDictionary<string, JsonElement> Data { get; init; } = new Dictionary<string, JsonElement>();
    }

    /// <summary>A page of events, newest first.</summary>
    public sealed record EventList
    {
        /// <summary>The events.</summary>
        [JsonPropertyName("data")] public IReadOnlyList<Event> Data { get; init; } = Array.Empty<Event>();
        /// <summary>Whether older items exist beyond this page.</summary>
        [JsonPropertyName("hasMore")] public bool HasMore { get; init; }
    }
}
