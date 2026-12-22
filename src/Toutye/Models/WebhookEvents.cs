using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Toutye
{
    /// <summary>A webhook delivery, typed by <see cref="Type"/>. Unknown types come as <see cref="UnknownEvent"/>.</summary>
    public abstract record WebhookEvent
    {
        /// <summary>The event id; the same event sent again keeps it, so skip ids you have seen.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>The event type, like <c>message.delivered</c>.</summary>
        [JsonPropertyName("type")] public string Type { get; init; } = string.Empty;
        /// <summary>When it happened.</summary>
        [JsonPropertyName("created")] public DateTimeOffset Created { get; init; }
        /// <summary>false for an event of the free trial or a test; true for a real one.</summary>
        [JsonPropertyName("livemode")] public bool Livemode { get; init; }
    }

    /// <summary>An event of a type this library does not know.</summary>
    public sealed record UnknownEvent : WebhookEvent
    {
        /// <summary>The event's data, as sent.</summary>
        [JsonPropertyName("data")] public IReadOnlyDictionary<string, JsonElement> Data { get; init; } = new Dictionary<string, JsonElement>();
    }

    /// <summary>Data of <c>message.received</c>.</summary>
    public sealed record MessageReceivedData
    {
        /// <summary>The message.</summary>
        [JsonPropertyName("messageId")] public string MessageId { get; init; } = string.Empty;
        /// <summary>The conversation.</summary>
        [JsonPropertyName("conversationId")] public string ConversationId { get; init; } = string.Empty;
        /// <summary>The number of yours the person wrote to.</summary>
        [JsonPropertyName("numberId")] public string? NumberId { get; init; }
        /// <summary>The sender's phone; null when WhatsApp shares none.</summary>
        [JsonPropertyName("from")] public string? From { get; init; }
        /// <summary>The person's name, when known.</summary>
        [JsonPropertyName("name")] public string? Name { get; init; }
        /// <summary>WhatsApp's id of this person for your business.</summary>
        [JsonPropertyName("userId")] public string? UserId { get; init; }
        /// <summary>Their WhatsApp username, when they have one.</summary>
        [JsonPropertyName("username")] public string? Username { get; init; }
        /// <summary>The message type.</summary>
        [JsonPropertyName("type")] public string Type { get; init; } = string.Empty;
        /// <summary>The message in WhatsApp Cloud API form.</summary>
        [JsonPropertyName("content")] public IReadOnlyDictionary<string, JsonElement> Content { get; init; } = new Dictionary<string, JsonElement>();
        /// <summary>When it was received.</summary>
        [JsonPropertyName("at")] public DateTimeOffset At { get; init; }
    }

    /// <summary>Data of <c>message.sent</c>, <c>message.delivered</c> and <c>message.read</c>.</summary>
    public sealed record MessageStatusData
    {
        /// <summary>The message.</summary>
        [JsonPropertyName("messageId")] public string MessageId { get; init; } = string.Empty;
        /// <summary>The conversation.</summary>
        [JsonPropertyName("conversationId")] public string? ConversationId { get; init; }
        /// <summary>The recipient.</summary>
        [JsonPropertyName("to")] public string? To { get; init; }
        /// <summary>The campaign, when sent by one.</summary>
        [JsonPropertyName("campaignId")] public string? CampaignId { get; init; }
        /// <summary>The number of yours that sent it.</summary>
        [JsonPropertyName("numberId")] public string? NumberId { get; init; }
        /// <summary>Your own reference, as you gave it with the message.</summary>
        [JsonPropertyName("clientRef")] public string? ClientRef { get; init; }
        /// <summary>When it happened.</summary>
        [JsonPropertyName("at")] public DateTimeOffset At { get; init; }
    }

    /// <summary>Why a message failed, in <c>message.failed</c>.</summary>
    public sealed record MessageFailedError
    {
        /// <summary>The error code.</summary>
        [JsonPropertyName("code"), JsonConverter(typeof(Internal.NumberOrTextConverter))] public string? Code { get; init; }
        /// <summary>The error in plain words.</summary>
        [JsonPropertyName("message")] public string? Message { get; init; }
    }

    /// <summary>Data of <c>message.failed</c>.</summary>
    public sealed record MessageFailedData
    {
        /// <summary>The message.</summary>
        [JsonPropertyName("messageId")] public string MessageId { get; init; } = string.Empty;
        /// <summary>The conversation.</summary>
        [JsonPropertyName("conversationId")] public string? ConversationId { get; init; }
        /// <summary>The recipient.</summary>
        [JsonPropertyName("to")] public string? To { get; init; }
        /// <summary>The campaign, when sent by one.</summary>
        [JsonPropertyName("campaignId")] public string? CampaignId { get; init; }
        /// <summary>The number of yours that sent it.</summary>
        [JsonPropertyName("numberId")] public string? NumberId { get; init; }
        /// <summary>Your own reference, as you gave it with the message.</summary>
        [JsonPropertyName("clientRef")] public string? ClientRef { get; init; }
        /// <summary>When it failed.</summary>
        [JsonPropertyName("at")] public DateTimeOffset At { get; init; }
        /// <summary>Why it failed.</summary>
        [JsonPropertyName("error")] public MessageFailedError Error { get; init; } = new MessageFailedError();
    }

    /// <summary>Data of <c>conversation.opened</c>.</summary>
    public sealed record ConversationOpenedData
    {
        /// <summary>The conversation.</summary>
        [JsonPropertyName("conversationId")] public string ConversationId { get; init; } = string.Empty;
        /// <summary>The number of yours.</summary>
        [JsonPropertyName("numberId")] public string? NumberId { get; init; }
        /// <summary>The contact.</summary>
        [JsonPropertyName("contactId")] public string ContactId { get; init; } = string.Empty;
        /// <summary>Who opened it.</summary>
        [JsonPropertyName("by")] public string? By { get; init; }
    }

    /// <summary>Data of <c>conversation.closed</c>.</summary>
    public sealed record ConversationClosedData
    {
        /// <summary>The conversation.</summary>
        [JsonPropertyName("conversationId")] public string ConversationId { get; init; } = string.Empty;
        /// <summary>The number of yours.</summary>
        [JsonPropertyName("numberId")] public string? NumberId { get; init; }
        /// <summary>The contact.</summary>
        [JsonPropertyName("contactId")] public string ContactId { get; init; } = string.Empty;
        /// <summary>Who closed it.</summary>
        [JsonPropertyName("by")] public string? By { get; init; }
    }

    /// <summary>Data of <c>contact.opted_out</c> and <c>contact.opted_in</c>.</summary>
    public sealed record ContactOptData
    {
        /// <summary>The contact.</summary>
        [JsonPropertyName("contactId")] public string ContactId { get; init; } = string.Empty;
        /// <summary>The phone; null when they share no phone, or were erased.</summary>
        [JsonPropertyName("phone")] public string? Phone { get; init; }
        /// <summary>Where the change came from.</summary>
        [JsonPropertyName("source")] public string Source { get; init; } = string.Empty;
        /// <summary>Scheduled messages cancelled by the change.</summary>
        [JsonPropertyName("cancelledMessageIds")] public IReadOnlyList<string>? CancelledMessageIds { get; init; }
        /// <summary>The opt-in link, when one was used.</summary>
        [JsonPropertyName("linkId")] public string? LinkId { get; init; }
    }

    /// <summary>Data of <c>contact.erased</c>.</summary>
    public sealed record ContactErasedData
    {
        /// <summary>The contact. Erase your own copy of this person too.</summary>
        [JsonPropertyName("contactId")] public string ContactId { get; init; } = string.Empty;
    }

    /// <summary>Data of <c>contact.block_lifted</c>.</summary>
    public sealed record ContactBlockLiftedData
    {
        /// <summary>The contact whose “Do not message” your team lifted.</summary>
        [JsonPropertyName("contactId")] public string ContactId { get; init; } = string.Empty;

        /// <summary>The phone; null when the person shares none.</summary>
        [JsonPropertyName("phone")] public string? Phone { get; init; }

        /// <summary><c>console</c> or <c>api</c>: where it was lifted.</summary>
        [JsonPropertyName("source")] public string Source { get; init; } = string.Empty;

        /// <summary><c>granted</c>, or <c>unknown</c>: they must agree again before marketing.</summary>
        [JsonPropertyName("consent")] public string Consent { get; init; } = string.Empty;
    }

    /// <summary>Data of <c>template.status_changed</c>.</summary>
    public sealed record TemplateStatusChangedData
    {
        /// <summary>The template.</summary>
        [JsonPropertyName("templateId")] public string TemplateId { get; init; } = string.Empty;
        /// <summary>The name.</summary>
        [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
        /// <summary>The language.</summary>
        [JsonPropertyName("language")] public string Language { get; init; } = string.Empty;
        /// <summary>The new status.</summary>
        [JsonPropertyName("status")] public string Status { get; init; } = string.Empty;
        /// <summary>The previous status.</summary>
        [JsonPropertyName("previousStatus")] public string PreviousStatus { get; init; } = string.Empty;
        /// <summary>The category.</summary>
        [JsonPropertyName("category")] public string Category { get; init; } = string.Empty;
        /// <summary>Meta's quality rating.</summary>
        [JsonPropertyName("quality")] public string? Quality { get; init; }
        /// <summary>Why, when rejected.</summary>
        [JsonPropertyName("reason")] public string? Reason { get; init; }
    }

    /// <summary>Data of <c>campaign.finished</c>.</summary>
    public sealed record CampaignFinishedData
    {
        /// <summary>The campaign.</summary>
        [JsonPropertyName("campaignId")] public string CampaignId { get; init; } = string.Empty;
        /// <summary>The name.</summary>
        [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
        /// <summary>Counts by status.</summary>
        [JsonPropertyName("totals")] public IReadOnlyDictionary<string, JsonElement> Totals { get; init; } = new Dictionary<string, JsonElement>();
        /// <summary>The cost in micros.</summary>
        [JsonPropertyName("costMicros")] public long CostMicros { get; init; }
    }

    /// <summary>Data of <c>number.status_changed</c>.</summary>
    public sealed record NumberStatusChangedData
    {
        /// <summary>The number.</summary>
        [JsonPropertyName("numberId")] public string NumberId { get; init; } = string.Empty;
        /// <summary>The phone.</summary>
        [JsonPropertyName("phone")] public string Phone { get; init; } = string.Empty;
        /// <summary>The new status.</summary>
        [JsonPropertyName("status")] public string Status { get; init; } = string.Empty;
        /// <summary>Meta's event name.</summary>
        [JsonPropertyName("event")] public string? Event { get; init; }
        /// <summary>The display name.</summary>
        [JsonPropertyName("name")] public string? Name { get; init; }
    }

    /// <summary>Data of <c>number.quality_changed</c>.</summary>
    public sealed record NumberQualityChangedData
    {
        /// <summary>The number.</summary>
        [JsonPropertyName("numberId")] public string NumberId { get; init; } = string.Empty;
        /// <summary>The phone.</summary>
        [JsonPropertyName("phone")] public string Phone { get; init; } = string.Empty;
        /// <summary>The new quality rating.</summary>
        [JsonPropertyName("quality")] public string? Quality { get; init; }
        /// <summary>The previous quality rating.</summary>
        [JsonPropertyName("previous")] public string? Previous { get; init; }
        /// <summary>The messaging limit.</summary>
        [JsonPropertyName("messagingLimit")] public string? MessagingLimit { get; init; }
        /// <summary>Meta's event name.</summary>
        [JsonPropertyName("event")] public string? Event { get; init; }
    }

    /// <summary>Data of <c>wallet.low_balance</c>.</summary>
    public sealed record WalletLowBalanceData
    {
        /// <summary>The balance in micros.</summary>
        [JsonPropertyName("balanceMicros")] public long BalanceMicros { get; init; }
        /// <summary>The alert threshold in micros.</summary>
        [JsonPropertyName("thresholdMicros")] public long ThresholdMicros { get; init; }
        /// <summary>The currency.</summary>
        [JsonPropertyName("currency")] public string Currency { get; init; } = string.Empty;
    }

    /// <summary>Data of <c>wallet.top_up_received</c>.</summary>
    public sealed record WalletTopUpReceivedData
    {
        /// <summary>The payment.</summary>
        [JsonPropertyName("paymentId")] public string PaymentId { get; init; } = string.Empty;
        /// <summary>The amount in micros.</summary>
        [JsonPropertyName("amountMicros")] public long AmountMicros { get; init; }
        /// <summary>The currency.</summary>
        [JsonPropertyName("currency")] public string Currency { get; init; } = string.Empty;
        /// <summary>Whether it was an automatic top-up.</summary>
        [JsonPropertyName("automatic")] public bool Automatic { get; init; }
    }

    /// <summary>Data of <c>endpoint.verification</c>.</summary>
    public sealed record EndpointVerificationData
    {
        /// <summary>The challenge to answer.</summary>
        [JsonPropertyName("challenge")] public string Challenge { get; init; } = string.Empty;
    }

    /// <summary><c>message.received</c>: a person wrote to you.</summary>
    public sealed record MessageReceivedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public MessageReceivedData Data { get; init; } = new MessageReceivedData();
    }

    /// <summary><c>message.sent</c>.</summary>
    public sealed record MessageSentEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public MessageStatusData Data { get; init; } = new MessageStatusData();
    }

    /// <summary><c>message.delivered</c>.</summary>
    public sealed record MessageDeliveredEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public MessageStatusData Data { get; init; } = new MessageStatusData();
    }

    /// <summary><c>message.read</c>.</summary>
    public sealed record MessageReadEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public MessageStatusData Data { get; init; } = new MessageStatusData();
    }

    /// <summary><c>message.failed</c>.</summary>
    public sealed record MessageFailedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public MessageFailedData Data { get; init; } = new MessageFailedData();
    }

    /// <summary><c>conversation.opened</c>.</summary>
    public sealed record ConversationOpenedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public ConversationOpenedData Data { get; init; } = new ConversationOpenedData();
    }

    /// <summary><c>conversation.closed</c>.</summary>
    public sealed record ConversationClosedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public ConversationClosedData Data { get; init; } = new ConversationClosedData();
    }

    /// <summary><c>contact.opted_out</c>.</summary>
    public sealed record ContactOptedOutEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public ContactOptData Data { get; init; } = new ContactOptData();
    }

    /// <summary><c>contact.opted_in</c>.</summary>
    public sealed record ContactOptedInEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public ContactOptData Data { get; init; } = new ContactOptData();
    }

    /// <summary><c>contact.erased</c>: a person's data was erased, on their request.</summary>
    public sealed record ContactErasedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public ContactErasedData Data { get; init; } = new ContactErasedData();
    }

    /// <summary><c>contact.block_lifted</c>: your team lifted “Do not message” from a person.</summary>
    public sealed record ContactBlockLiftedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public ContactBlockLiftedData Data { get; init; } = new ContactBlockLiftedData();
    }

    /// <summary><c>template.status_changed</c>.</summary>
    public sealed record TemplateStatusChangedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public TemplateStatusChangedData Data { get; init; } = new TemplateStatusChangedData();
    }

    /// <summary><c>campaign.finished</c>.</summary>
    public sealed record CampaignFinishedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public CampaignFinishedData Data { get; init; } = new CampaignFinishedData();
    }

    /// <summary><c>number.status_changed</c>.</summary>
    public sealed record NumberStatusChangedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public NumberStatusChangedData Data { get; init; } = new NumberStatusChangedData();
    }

    /// <summary><c>number.quality_changed</c>.</summary>
    public sealed record NumberQualityChangedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public NumberQualityChangedData Data { get; init; } = new NumberQualityChangedData();
    }

    /// <summary><c>wallet.low_balance</c>.</summary>
    public sealed record WalletLowBalanceEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public WalletLowBalanceData Data { get; init; } = new WalletLowBalanceData();
    }

    /// <summary><c>wallet.top_up_received</c>.</summary>
    public sealed record WalletTopUpReceivedEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public WalletTopUpReceivedData Data { get; init; } = new WalletTopUpReceivedData();
    }

    /// <summary><c>endpoint.verification</c>.</summary>
    public sealed record EndpointVerificationEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public EndpointVerificationData Data { get; init; } = new EndpointVerificationData();
    }

    /// <summary>Data of <c>webhook.test</c>.</summary>
    public sealed record WebhookTestData
    {
        /// <summary>A test sent from the Toutye app; nothing happened.</summary>
        [JsonPropertyName("message")] public string Message { get; init; } = string.Empty;
    }

    /// <summary><c>webhook.test</c>: a test delivery sent from the Toutye app.</summary>
    public sealed record WebhookTestEvent : WebhookEvent
    {
        /// <summary>What happened.</summary>
        [JsonPropertyName("data")] public WebhookTestData Data { get; init; } = new WebhookTestData();
    }
}
