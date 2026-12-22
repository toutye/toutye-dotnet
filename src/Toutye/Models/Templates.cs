using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Toutye
{
    /// <summary>A WhatsApp message template.</summary>
    public sealed record Template
    {
        /// <summary>The template id.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>The name.</summary>
        [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
        /// <summary>The language code.</summary>
        [JsonPropertyName("language")] public string Language { get; init; } = string.Empty;
        /// <summary><c>marketing</c>, <c>utility</c> or <c>authentication</c>.</summary>
        [JsonPropertyName("category")] public string Category { get; init; } = string.Empty;
        /// <summary>Header, body, footer and buttons in WhatsApp Cloud API form.</summary>
        [JsonPropertyName("components")] public IReadOnlyList<IReadOnlyDictionary<string, JsonElement>> Components { get; init; } = Array.Empty<IReadOnlyDictionary<string, JsonElement>>();
        /// <summary>The review status, like <c>approved</c>.</summary>
        [JsonPropertyName("status")] public string Status { get; init; } = string.Empty;
        /// <summary>Why it was rejected.</summary>
        [JsonPropertyName("rejectedReason")] public string? RejectedReason { get; init; }
        /// <summary>Meta's quality rating.</summary>
        [JsonPropertyName("quality")] public string? Quality { get; init; }
        /// <summary>When it was created.</summary>
        [JsonPropertyName("createdAt")] public DateTimeOffset CreatedAt { get; init; }
        /// <summary>When it was last changed.</summary>
        [JsonPropertyName("updatedAt")] public DateTimeOffset UpdatedAt { get; init; }
    }

    /// <summary>A list of templates.</summary>
    public sealed record TemplateList
    {
        /// <summary>The templates.</summary>
        [JsonPropertyName("data")] public IReadOnlyList<Template> Data { get; init; } = Array.Empty<Template>();
        /// <summary>Whether there is another page: ask again with <c>Before</c> and <c>BeforeId</c> from the last item.</summary>
        [JsonPropertyName("hasMore")] public bool HasMore { get; init; }
    }

    /// <summary>The answer to a delete.</summary>
    public sealed record Deleted
    {
        /// <summary>The deleted id.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>Always true.</summary>
        [JsonPropertyName("deleted")] public bool IsDeleted { get; init; }
        /// <summary>For a webhook endpoint: the waiting events it will not get. 0 for anything else.</summary>
        [JsonPropertyName("eventsNotSent")] public int EventsNotSent { get; init; }
    }

    /// <summary>One version of a campaign's message.</summary>
    public sealed record CampaignVersion
    {
        /// <summary>The version key.</summary>
        [JsonPropertyName("key")] public string Key { get; init; } = string.Empty;
        /// <summary>The template.</summary>
        [JsonPropertyName("templateId")] public string TemplateId { get; init; } = string.Empty;
        /// <summary>The body values.</summary>
        [JsonPropertyName("variables")] public IReadOnlyDictionary<string, JsonElement> Variables { get; init; } = new Dictionary<string, JsonElement>();
        /// <summary>The share of the audience.</summary>
        [JsonPropertyName("share")] public double Share { get; init; }
    }

    /// <summary>Who a campaign goes to.</summary>
    public sealed record CampaignAudience
    {
        /// <summary>Groups of contacts.</summary>
        [JsonPropertyName("groupIds")] public IReadOnlyList<string>? GroupIds { get; init; }
        /// <summary>Contacts one by one.</summary>
        [JsonPropertyName("contactIds")] public IReadOnlyList<string>? ContactIds { get; init; }
        /// <summary>An import.</summary>
        [JsonPropertyName("importId")] public string? ImportId { get; init; }
    }

    /// <summary>A template sent to many contacts.</summary>
    public sealed record Campaign
    {
        /// <summary>The campaign id.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>The name.</summary>
        [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
        /// <summary>The number that sends.</summary>
        [JsonPropertyName("numberId")] public string NumberId { get; init; } = string.Empty;
        /// <summary>The message versions.</summary>
        [JsonPropertyName("versions")] public IReadOnlyList<CampaignVersion> Versions { get; init; } = Array.Empty<CampaignVersion>();
        /// <summary>Who it goes to.</summary>
        [JsonPropertyName("audience")] public CampaignAudience Audience { get; init; } = new CampaignAudience();
        /// <summary>The status, like <c>draft</c> or <c>running</c>.</summary>
        [JsonPropertyName("status")] public string Status { get; init; } = string.Empty;
        /// <summary>Why it paused by itself, like <c>wallet_empty</c>; null when it did not.</summary>
        [JsonPropertyName("stopReason")] public string? StopReason { get; init; }
        /// <summary>When it is scheduled to start.</summary>
        [JsonPropertyName("scheduledAt")] public DateTimeOffset? ScheduledAt { get; init; }
        /// <summary>Messages a minute.</summary>
        [JsonPropertyName("ratePerMinute")] public int? RatePerMinute { get; init; }
        /// <summary>Counts of people: waiting, sent, delivered, read, replied, failed, ... A list gives them as they were when the sending ended; the campaign itself, as they are now.</summary>
        [JsonPropertyName("totals")] public IReadOnlyDictionary<string, JsonElement> Totals { get; init; } = new Dictionary<string, JsonElement>();
        /// <summary>The cost so far in micros.</summary>
        [JsonPropertyName("costMicros")] public long CostMicros { get; init; }
        /// <summary>When it started.</summary>
        [JsonPropertyName("startedAt")] public DateTimeOffset? StartedAt { get; init; }
        /// <summary>When it ended.</summary>
        [JsonPropertyName("endedAt")] public DateTimeOffset? EndedAt { get; init; }
        /// <summary>When it was created.</summary>
        [JsonPropertyName("createdAt")] public DateTimeOffset CreatedAt { get; init; }
    }

    /// <summary>A list of campaigns.</summary>
    public sealed record CampaignList
    {
        /// <summary>The campaigns.</summary>
        [JsonPropertyName("data")] public IReadOnlyList<Campaign> Data { get; init; } = Array.Empty<Campaign>();
        /// <summary>Whether there is another page: ask again with <c>Before</c> and <c>BeforeId</c> from the last item.</summary>
        [JsonPropertyName("hasMore")] public bool HasMore { get; init; }
    }
}
