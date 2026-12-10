using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Toutye
{
    /// <summary>A WhatsApp message, sent or received.</summary>
    public sealed record Message
    {
        /// <summary>The message id.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>The conversation it belongs to.</summary>
        [JsonPropertyName("conversationId")] public string? ConversationId { get; init; }
        /// <summary>The contact it was sent to or received from.</summary>
        [JsonPropertyName("contactId")] public string? ContactId { get; init; }
        /// <summary>The sender: your number id, or the person's phone for received messages.</summary>
        [JsonPropertyName("from")] public string From { get; init; } = string.Empty;
        /// <summary>The recipient's phone.</summary>
        [JsonPropertyName("to")] public string? To { get; init; }
        /// <summary><c>in</c> or <c>out</c>.</summary>
        [JsonPropertyName("direction")] public string Direction { get; init; } = string.Empty;
        /// <summary>The message type, like <c>text</c> or <c>template</c>.</summary>
        [JsonPropertyName("type")] public string Type { get; init; } = string.Empty;
        /// <summary>The message in WhatsApp Cloud API form; null once erased.</summary>
        [JsonPropertyName("content")] public IReadOnlyDictionary<string, JsonElement>? Content { get; init; }
        /// <summary>The status, like <c>queued</c>, <c>sent</c>, <c>delivered</c>, <c>read</c> or <c>failed</c>.</summary>
        [JsonPropertyName("status")] public string Status { get; init; } = string.Empty;
        /// <summary>Why it failed, when it failed.</summary>
        [JsonPropertyName("error")] public MessageError? Error { get; init; }
        /// <summary>The pricing category.</summary>
        [JsonPropertyName("category")] public string? Category { get; init; }
        /// <summary>The price in micros.</summary>
        [JsonPropertyName("priceMicros")] public long? PriceMicros { get; init; }
        /// <summary>Where the message came from, like <c>api</c>.</summary>
        [JsonPropertyName("source")] public string Source { get; init; } = string.Empty;
        /// <summary>Your own reference.</summary>
        [JsonPropertyName("clientRef")] public string? ClientRef { get; init; }
        /// <summary>When it is scheduled to send.</summary>
        [JsonPropertyName("scheduledAt")] public DateTimeOffset? ScheduledAt { get; init; }
        /// <summary>When it was sent.</summary>
        [JsonPropertyName("sentAt")] public DateTimeOffset? SentAt { get; init; }
        /// <summary>When it was delivered.</summary>
        [JsonPropertyName("deliveredAt")] public DateTimeOffset? DeliveredAt { get; init; }
        /// <summary>When it was read.</summary>
        [JsonPropertyName("readAt")] public DateTimeOffset? ReadAt { get; init; }
        /// <summary>When it failed.</summary>
        [JsonPropertyName("failedAt")] public DateTimeOffset? FailedAt { get; init; }
        /// <summary>When its content was erased.</summary>
        [JsonPropertyName("erasedAt")] public DateTimeOffset? ErasedAt { get; init; }
        /// <summary>When it was created.</summary>
        [JsonPropertyName("createdAt")] public DateTimeOffset CreatedAt { get; init; }
    }

    /// <summary>Why a message failed.</summary>
    public sealed record MessageError
    {
        /// <summary>The error code.</summary>
        [JsonPropertyName("code")] public string Code { get; init; } = string.Empty;
        /// <summary>The error in plain words.</summary>
        [JsonPropertyName("message")] public string? Message { get; init; }
    }

    /// <summary>A page of messages, newest first.</summary>
    public sealed record MessageList
    {
        /// <summary>The messages.</summary>
        [JsonPropertyName("data")] public IReadOnlyList<Message> Data { get; init; } = Array.Empty<Message>();
        /// <summary>Whether older items exist beyond this page.</summary>
        [JsonPropertyName("hasMore")] public bool HasMore { get; init; }
    }

    /// <summary>An error for one message of a batch.</summary>
    public sealed record BatchError
    {
        /// <summary>The error code.</summary>
        [JsonPropertyName("code")] public string Code { get; init; } = string.Empty;
        /// <summary>The error in plain words.</summary>
        [JsonPropertyName("message")] public string Message { get; init; } = string.Empty;
        /// <summary>The field the error is about.</summary>
        [JsonPropertyName("field")] public string? Field { get; init; }
    }

    /// <summary>The result for one message of a batch: <see cref="Message"/> when <see cref="Ok"/>, else <see cref="Error"/>.</summary>
    public sealed record BatchResult
    {
        /// <summary>The message's position in the request.</summary>
        [JsonPropertyName("index")] public int Index { get; init; }
        /// <summary>Whether the message was accepted.</summary>
        [JsonPropertyName("ok")] public bool Ok { get; init; }
        /// <summary>The accepted message.</summary>
        [JsonPropertyName("message")] public Message? Message { get; init; }
        /// <summary>Why the message was refused.</summary>
        [JsonPropertyName("error")] public BatchError? Error { get; init; }
    }

    /// <summary>The answer to a batch send.</summary>
    public sealed record BatchAnswer
    {
        /// <summary>How many messages were accepted.</summary>
        [JsonPropertyName("accepted")] public int Accepted { get; init; }
        /// <summary>How many messages were refused.</summary>
        [JsonPropertyName("refused")] public int Refused { get; init; }
        /// <summary>One result per message, in request order.</summary>
        [JsonPropertyName("results")] public IReadOnlyList<BatchResult> Results { get; init; } = Array.Empty<BatchResult>();
    }
}
