using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Serialization;

namespace Toutye
{
    /// <summary>Text content of a message.</summary>
    public sealed record TextContent
    {
        /// <summary>The text, 1 to 4096 characters.</summary>
        [JsonPropertyName("body")] public string Body { get; init; } = string.Empty;
        /// <summary>Whether WhatsApp shows a link preview.</summary>
        [JsonPropertyName("previewUrl")] public bool? PreviewUrl { get; init; }
    }

    /// <summary>Media content: an uploaded file or a public https link.</summary>
    public sealed record MediaContent
    {
        /// <summary>A file uploaded with <c>Files.UploadAsync</c>.</summary>
        [JsonPropertyName("fileId")] public string? FileId { get; init; }
        /// <summary>Or a public https address of the file.</summary>
        [JsonPropertyName("link")] public string? Link { get; init; }
        /// <summary>A caption.</summary>
        [JsonPropertyName("caption")] public string? Caption { get; init; }
        /// <summary>Documents only: the name the person sees.</summary>
        [JsonPropertyName("filename")] public string? Filename { get; init; }
    }

    /// <summary>A location.</summary>
    public sealed record LocationContent
    {
        /// <summary>Latitude.</summary>
        [JsonPropertyName("latitude")] public double Latitude { get; init; }
        /// <summary>Longitude.</summary>
        [JsonPropertyName("longitude")] public double Longitude { get; init; }
        /// <summary>Place name.</summary>
        [JsonPropertyName("name")] public string? Name { get; init; }
        /// <summary>Address.</summary>
        [JsonPropertyName("address")] public string? Address { get; init; }
    }

    /// <summary>A reaction to a message.</summary>
    public sealed record ReactionContent
    {
        /// <summary>The Toutye id of the message reacted to.</summary>
        [JsonPropertyName("messageId")] public string MessageId { get; init; } = string.Empty;
        /// <summary>The emoji.</summary>
        [JsonPropertyName("emoji")] public string Emoji { get; init; } = string.Empty;
    }

    /// <summary>States that a person agreed to marketing: kept as proof in their history.</summary>
    public sealed record MarketingConsent
    {
        /// <summary>How they agreed: where, and to what.</summary>
        [JsonPropertyName("note")] public string Note { get; init; } = string.Empty;

        /// <summary>When they agreed; without it, now.</summary>
        [JsonPropertyName("at")] public DateTimeOffset? At { get; init; }
    }

    /// <summary>A template to send, by id or by name and language.</summary>
    public sealed record TemplateContent
    {
        /// <summary>The template's id.</summary>
        [JsonPropertyName("id")] public string? Id { get; init; }
        /// <summary>Or its name, with <see cref="Language"/>.</summary>
        [JsonPropertyName("name")] public string? Name { get; init; }
        /// <summary>The language code.</summary>
        [JsonPropertyName("language")] public string? Language { get; init; }
        /// <summary>Values for the body's {{1}}, {{2}}, ... in order.</summary>
        [JsonPropertyName("parameters")] public IReadOnlyList<string>? Parameters { get; init; }
        /// <summary>Header and button parameters in WhatsApp Cloud API form.</summary>
        [JsonPropertyName("components")] public IReadOnlyList<IDictionary<string, object?>>? Components { get; init; }
    }

    /// <summary>A message to send. Set <see cref="Type"/> and the matching content.</summary>
    public sealed record MessageSendParams
    {
        /// <summary>The id of your number that sends; optional with one number, a test key or <see cref="ConversationId"/>.</summary>
        [JsonPropertyName("from")] public string? From { get; init; }
        /// <summary>The recipient's phone in international form, like +2250700000000.</summary>
        [JsonPropertyName("to")] public string? To { get; init; }
        /// <summary>Answer in this conversation instead of from and to.</summary>
        [JsonPropertyName("conversationId")] public string? ConversationId { get; init; }
        /// <summary>text, image, video, audio, document, sticker, location, contacts, interactive, reaction or template.</summary>
        [JsonPropertyName("type")] public string Type { get; init; } = string.Empty;
        /// <summary>Text content.</summary>
        [JsonPropertyName("text")] public TextContent? Text { get; init; }
        /// <summary>Image content.</summary>
        [JsonPropertyName("image")] public MediaContent? Image { get; init; }
        /// <summary>Video content.</summary>
        [JsonPropertyName("video")] public MediaContent? Video { get; init; }
        /// <summary>Audio content.</summary>
        [JsonPropertyName("audio")] public MediaContent? Audio { get; init; }
        /// <summary>Document content.</summary>
        [JsonPropertyName("document")] public MediaContent? Document { get; init; }
        /// <summary>Sticker content.</summary>
        [JsonPropertyName("sticker")] public MediaContent? Sticker { get; init; }
        /// <summary>Location content.</summary>
        [JsonPropertyName("location")] public LocationContent? Location { get; init; }
        /// <summary>Contact cards in WhatsApp Cloud API form.</summary>
        [JsonPropertyName("contacts")] public IReadOnlyList<IDictionary<string, object?>>? Contacts { get; init; }
        /// <summary>Buttons or a list in WhatsApp Cloud API form.</summary>
        [JsonPropertyName("interactive")] public IDictionary<string, object?>? Interactive { get; init; }
        /// <summary>A reaction.</summary>
        [JsonPropertyName("reaction")] public ReactionContent? Reaction { get; init; }
        /// <summary>A template.</summary>
        [JsonPropertyName("template")] public TemplateContent? Template { get; init; }
        /// <summary>Send later, at this time.</summary>
        [JsonPropertyName("scheduledAt")] public DateTimeOffset? ScheduledAt { get; init; }

        /// <summary>States that this person agreed to marketing. Not with a test key.</summary>
        [JsonPropertyName("consent")] public MarketingConsent? Consent { get; init; }
        /// <summary>Your own reference; it comes back on the message and its events.</summary>
        [JsonPropertyName("clientRef")] public string? ClientRef { get; init; }
        /// <summary>Sending twice with the same key sends once.</summary>
        [JsonPropertyName("idempotencyKey")] public string? IdempotencyKey { get; init; }

        /// <summary>A text message to a phone.</summary>
        public static MessageSendParams ForText(string to, string body) =>
            new MessageSendParams { To = to, Type = "text", Text = new TextContent { Body = body } };

        /// <summary>A template message to a phone, by name and language.</summary>
        public static MessageSendParams ForTemplate(string to, string name, string language, params string[] parameters) =>
            new MessageSendParams
            {
                To = to,
                Type = "template",
                Template = new TemplateContent { Name = name, Language = language, Parameters = parameters.Length > 0 ? parameters : null },
            };
    }

    /// <summary>Up to many messages sent in one request.</summary>
    public sealed record MessageSendBatchParams
    {
        /// <summary>The messages.</summary>
        [JsonPropertyName("messages")] public IReadOnlyList<MessageSendParams> Messages { get; init; } = Array.Empty<MessageSendParams>();
    }

    /// <summary>Filters for listing messages.</summary>
    public sealed record MessageListParams
    {
        /// <summary>Page size.</summary>
        public int? Limit { get; init; }
        /// <summary>Only items created before this time.</summary>
        public DateTimeOffset? Before { get; init; }
        /// <summary>With <c>Before</c>: the id of the last item you have, so items created at the same instant are not skipped.</summary>
        public string? BeforeId { get; init; }
        /// <summary>Only this status.</summary>
        public string? Status { get; init; }
        /// <summary><c>in</c> or <c>out</c>.</summary>
        public string? Direction { get; init; }
        /// <summary>Only from this sender.</summary>
        public string? From { get; init; }
        /// <summary>Only in this conversation.</summary>
        public string? ConversationId { get; init; }
        /// <summary>Only with this contact.</summary>
        public string? ContactId { get; init; }
        /// <summary>Only with this reference.</summary>
        public string? ClientRef { get; init; }
        /// <summary>Only items created since this time.</summary>
        public DateTimeOffset? Since { get; init; }
    }

    /// <summary>A new contact.</summary>
    public sealed record ContactCreateParams
    {
        /// <summary>The phone in international form.</summary>
        [JsonPropertyName("phone")] public string Phone { get; init; } = string.Empty;
        /// <summary>The person's name.</summary>
        [JsonPropertyName("name")] public string? Name { get; init; }
        /// <summary>The person's e-mail address.</summary>
        [JsonPropertyName("email")] public string? Email { get; init; }
        /// <summary>The language code.</summary>
        [JsonPropertyName("language")] public string? Language { get; init; }
        /// <summary>Your own fields.</summary>
        [JsonPropertyName("fields")] public IDictionary<string, string>? Fields { get; init; }
        /// <summary>Labels.</summary>
        [JsonPropertyName("tags")] public IReadOnlyList<string>? Tags { get; init; }
    }

    /// <summary>Changes to a contact; unset fields stay as they are.</summary>
    public sealed record ContactUpdateParams
    {
        /// <summary>The person's name.</summary>
        [JsonPropertyName("name")] public string? Name { get; init; }
        /// <summary>The person's e-mail address.</summary>
        [JsonPropertyName("email")] public string? Email { get; init; }
        /// <summary>The language code.</summary>
        [JsonPropertyName("language")] public string? Language { get; init; }
        /// <summary>Your own fields to change, by name; the others stay as they are.</summary>
        [JsonPropertyName("fields")] public IDictionary<string, string>? Fields { get; init; }
        /// <summary>The names of your own fields to remove.</summary>
        [JsonIgnore] public IReadOnlyList<string>? RemoveFields { get; init; }
        /// <summary>Labels.</summary>
        [JsonPropertyName("tags")] public IReadOnlyList<string>? Tags { get; init; }
    }

    /// <summary>Filters for listing contacts.</summary>
    public sealed record ContactListParams
    {
        /// <summary>Page size.</summary>
        public int? Limit { get; init; }
        /// <summary>Only items created before this time.</summary>
        public DateTimeOffset? Before { get; init; }
        /// <summary>With <c>Before</c>: the id of the last item you have, so items created at the same instant are not skipped.</summary>
        public string? BeforeId { get; init; }
        /// <summary>Search text.</summary>
        public string? Search { get; init; }
        /// <summary>Only with this tag.</summary>
        public string? Tag { get; init; }
        /// <summary>Only this phone.</summary>
        public string? Phone { get; init; }
        /// <summary>true: only the people whose data was erased. They are left out otherwise.</summary>
        public bool? Erased { get; init; }
    }

    /// <summary>A consent change.</summary>
    public sealed record ContactConsentParams
    {
        /// <summary><c>granted</c> or <c>withdrawn</c>.</summary>
        [JsonPropertyName("consent")] public string? Consent { get; init; }
        /// <summary>true: no marketing at all; false: lifts it.</summary>
        [JsonPropertyName("optedOut")] public bool? OptedOut { get; init; }
        /// <summary>Where and how the person agreed.</summary>
        [JsonPropertyName("proof")] public IDictionary<string, object?>? Proof { get; init; }
    }

    /// <summary>Filters for listing conversations.</summary>
    public sealed record ConversationListParams
    {
        /// <summary>Page size.</summary>
        public int? Limit { get; init; }
        /// <summary>Only items created before this time.</summary>
        public DateTimeOffset? Before { get; init; }
        /// <summary>With <c>Before</c>: the id of the last item you have, so items created at the same instant are not skipped.</summary>
        public string? BeforeId { get; init; }
        /// <summary><c>open</c>, <c>snoozed</c> or <c>closed</c>.</summary>
        public string? Status { get; init; }
        /// <summary>Only on this number.</summary>
        public string? NumberId { get; init; }
        /// <summary>Only with this contact.</summary>
        public string? ContactId { get; init; }
        /// <summary><c>human</c>, <c>assistant</c> or <c>bot</c>.</summary>
        public string? Handler { get; init; }
    }

    /// <summary>Options for getting a conversation.</summary>
    public sealed record ConversationGetParams
    {
        /// <summary>How many latest messages to include.</summary>
        public int? Limit { get; init; }
    }

    /// <summary>A handover of a conversation to your team.</summary>
    public sealed record ConversationHandoverParams
    {
        /// <summary>Why, shown to your team.</summary>
        [JsonPropertyName("reason")] public string? Reason { get; init; }
    }

    /// <summary>A new template, sent to Meta for review.</summary>
    public sealed record TemplateCreateParams
    {
        /// <summary>The number whose WhatsApp account owns the template.</summary>
        [JsonPropertyName("numberId")] public string NumberId { get; init; } = string.Empty;
        /// <summary>Lower-case letters, digits and _ only.</summary>
        [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
        /// <summary>The language code.</summary>
        [JsonPropertyName("language")] public string Language { get; init; } = string.Empty;
        /// <summary><c>marketing</c>, <c>utility</c> or <c>authentication</c>.</summary>
        [JsonPropertyName("category")] public string Category { get; init; } = string.Empty;
        /// <summary>Header, body, footer and buttons in WhatsApp Cloud API form.</summary>
        [JsonPropertyName("components")] public IReadOnlyList<IDictionary<string, object?>> Components { get; init; } = Array.Empty<IDictionary<string, object?>>();
    }

    /// <summary>Filters for listing templates.</summary>
    public sealed record TemplateListParams
    {
        /// <summary>Only this status.</summary>
        public string? Status { get; init; }
        /// <summary>Only this language.</summary>
        public string? Language { get; init; }
        /// <summary>Only this name.</summary>
        public string? Name { get; init; }
        /// <summary>Page size.</summary>
        public int? Limit { get; init; }
        /// <summary>Only items created before this time.</summary>
        public DateTimeOffset? Before { get; init; }
        /// <summary>With <c>Before</c>: the id of the last item you have, so items created at the same instant are not skipped.</summary>
        public string? BeforeId { get; init; }
    }

    /// <summary>Who a new campaign goes to.</summary>
    public sealed record CampaignAudienceParams
    {
        /// <summary>Groups of contacts.</summary>
        [JsonPropertyName("groupIds")] public IReadOnlyList<string>? GroupIds { get; init; }
        /// <summary>Contacts one by one.</summary>
        [JsonPropertyName("contactIds")] public IReadOnlyList<string>? ContactIds { get; init; }
    }

    /// <summary>A new campaign.</summary>
    public sealed record CampaignCreateParams
    {
        /// <summary>A name for you and your team.</summary>
        [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
        /// <summary>The number that sends.</summary>
        [JsonPropertyName("numberId")] public string NumberId { get; init; } = string.Empty;
        /// <summary>An approved template.</summary>
        [JsonPropertyName("templateId")] public string TemplateId { get; init; } = string.Empty;
        /// <summary>Body values, like { "1": "{{name}}" }.</summary>
        [JsonPropertyName("variables")] public IDictionary<string, string>? Variables { get; init; }
        /// <summary>Who it goes to.</summary>
        [JsonPropertyName("audience")] public CampaignAudienceParams Audience { get; init; } = new CampaignAudienceParams();
        /// <summary>Start at this time; without it, launching starts at once.</summary>
        [JsonPropertyName("scheduledAt")] public DateTimeOffset? ScheduledAt { get; init; }
        /// <summary>Messages a minute; without it, the number's own pace.</summary>
        [JsonPropertyName("ratePerMinute")] public int? RatePerMinute { get; init; }
    }

    /// <summary>Filters for listing campaigns.</summary>
    public sealed record CampaignListParams
    {
        /// <summary>Only this status.</summary>
        public string? Status { get; init; }
        /// <summary>Page size.</summary>
        public int? Limit { get; init; }
        /// <summary>Only items created before this time.</summary>
        public DateTimeOffset? Before { get; init; }
        /// <summary>With <c>Before</c>: the id of the last item you have, so items created at the same instant are not skipped.</summary>
        public string? BeforeId { get; init; }
    }

    /// <summary>A file to upload: give <see cref="Data"/> or <see cref="Content"/>.</summary>
    public sealed record FileUploadParams
    {
        /// <summary>The file name.</summary>
        public string Name { get; init; } = string.Empty;
        /// <summary>The media type; default: a guess from the name, else <c>application/octet-stream</c>.</summary>
        public string? ContentType { get; init; }
        /// <summary>The file's bytes.</summary>
        public byte[]? Data { get; init; }
        /// <summary>Or a stream with the file's bytes, read to its end.</summary>
        public Stream? Content { get; init; }
    }

    /// <summary>What to price.</summary>
    public sealed record PriceQuoteParams
    {
        /// <summary>The recipient's phone.</summary>
        public string To { get; init; } = string.Empty;
        /// <summary><c>marketing</c>, <c>utility</c>, <c>authentication</c> or <c>service</c>.</summary>
        public string Category { get; init; } = string.Empty;
        /// <summary>Whether the person wrote within the last 24 hours.</summary>
        public bool? InServiceWindow { get; init; }
        /// <summary>The number that would send.</summary>
        public string? NumberId { get; init; }
    }

    /// <summary>A new webhook endpoint.</summary>
    public sealed record WebhookEndpointCreateParams
    {
        /// <summary>Your https address.</summary>
        [JsonPropertyName("url")] public string Url { get; init; } = string.Empty;
        /// <summary>The events to receive, or ["*"] for all.</summary>
        [JsonPropertyName("events")] public IReadOnlyList<string> Events { get; init; } = Array.Empty<string>();
    }

    /// <summary>Filters for listing events.</summary>
    public sealed record EventListParams
    {
        /// <summary>Page size.</summary>
        public int? Limit { get; init; }
        /// <summary>Only items created before this time.</summary>
        public DateTimeOffset? Before { get; init; }
        /// <summary>With <c>Before</c>: the id of the last item you have, so items created at the same instant are not skipped.</summary>
        public string? BeforeId { get; init; }
        /// <summary>Only this event type.</summary>
        public string? Type { get; init; }
    }
}
