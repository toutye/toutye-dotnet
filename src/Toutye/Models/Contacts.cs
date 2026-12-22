using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Toutye
{
    /// <summary>A person you message.</summary>
    public sealed record Contact
    {
        /// <summary>The contact id.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>The phone in international form; null when they share no phone, or were erased.</summary>
        [JsonPropertyName("phone")] public string? Phone { get; init; }
        /// <summary>Their WhatsApp username, without @; null when they have none.</summary>
        [JsonPropertyName("username")] public string? Username { get; init; }
        /// <summary>The person's name.</summary>
        [JsonPropertyName("name")] public string? Name { get; init; }
        /// <summary>The person's e-mail address.</summary>
        [JsonPropertyName("email")] public string? Email { get; init; }
        /// <summary>The language code.</summary>
        [JsonPropertyName("language")] public string? Language { get; init; }
        /// <summary>The country code.</summary>
        [JsonPropertyName("country")] public string? Country { get; init; }
        /// <summary>Your own fields.</summary>
        [JsonPropertyName("fields")] public IReadOnlyDictionary<string, JsonElement> Fields { get; init; } = new Dictionary<string, JsonElement>();
        /// <summary>Labels.</summary>
        [JsonPropertyName("tags")] public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
        /// <summary>Marketing consent state.</summary>
        [JsonPropertyName("consent")] public string Consent { get; init; } = string.Empty;
        /// <summary>Whether the person opted out of marketing.</summary>
        [JsonPropertyName("optedOut")] public bool OptedOut { get; init; }
        /// <summary>Whether processing is restricted.</summary>
        [JsonPropertyName("restricted")] public bool Restricted { get; init; }
        /// <summary>When the person last wrote.</summary>
        [JsonPropertyName("lastSeenAt")] public DateTimeOffset? LastSeenAt { get; init; }
        /// <summary>When this person's data was erased, on their request; null for everyone else.</summary>
        [JsonPropertyName("erasedAt")] public DateTimeOffset? ErasedAt { get; init; }
        /// <summary>When the contact was created.</summary>
        [JsonPropertyName("createdAt")] public DateTimeOffset CreatedAt { get; init; }
        /// <summary>When the contact was last changed.</summary>
        [JsonPropertyName("updatedAt")] public DateTimeOffset UpdatedAt { get; init; }
    }

    /// <summary>A page of contacts, newest first.</summary>
    public sealed record ContactList
    {
        /// <summary>The contacts.</summary>
        [JsonPropertyName("data")] public IReadOnlyList<Contact> Data { get; init; } = Array.Empty<Contact>();
        /// <summary>Whether older items exist beyond this page.</summary>
        [JsonPropertyName("hasMore")] public bool HasMore { get; init; }
    }

    /// <summary>The answer to a contact delete: the erase is requested.</summary>
    public sealed record ContactErase
    {
        /// <summary>The contact id.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>Always <c>requested</c>.</summary>
        [JsonPropertyName("erase")] public string Erase { get; init; } = string.Empty;
        /// <summary>The erase request id.</summary>
        [JsonPropertyName("requestId")] public string RequestId { get; init; } = string.Empty;
    }

    /// <summary>The contact on a conversation.</summary>
    public sealed record ConversationContact
    {
        /// <summary>The phone; null when they share no phone, or were erased.</summary>
        [JsonPropertyName("phone")] public string? Phone { get; init; }
        /// <summary>Their WhatsApp username, without @; null when they have none.</summary>
        [JsonPropertyName("username")] public string? Username { get; init; }
        /// <summary>The name.</summary>
        [JsonPropertyName("name")] public string? Name { get; init; }
    }

    /// <summary>A conversation with one contact on one of your numbers.</summary>
    public record Conversation
    {
        /// <summary>The conversation id.</summary>
        [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
        /// <summary>Your number.</summary>
        [JsonPropertyName("numberId")] public string NumberId { get; init; } = string.Empty;
        /// <summary>The contact.</summary>
        [JsonPropertyName("contactId")] public string ContactId { get; init; } = string.Empty;
        /// <summary>The contact's phone and name.</summary>
        [JsonPropertyName("contact")] public ConversationContact Contact { get; init; } = new ConversationContact();
        /// <summary><c>open</c>, <c>snoozed</c> or <c>closed</c>.</summary>
        [JsonPropertyName("status")] public string Status { get; init; } = string.Empty;
        /// <summary><c>human</c>, <c>assistant</c> or <c>bot</c>.</summary>
        [JsonPropertyName("handler")] public string Handler { get; init; } = string.Empty;
        /// <summary>The team member it is assigned to.</summary>
        [JsonPropertyName("assigneeId")] public string? AssigneeId { get; init; }
        /// <summary>The team it is assigned to.</summary>
        [JsonPropertyName("teamId")] public string? TeamId { get; init; }
        /// <summary>The priority.</summary>
        [JsonPropertyName("priority")] public string Priority { get; init; } = string.Empty;
        /// <summary>Labels.</summary>
        [JsonPropertyName("tags")] public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
        /// <summary>When the contact last wrote.</summary>
        [JsonPropertyName("lastInboundAt")] public DateTimeOffset? LastInboundAt { get; init; }
        /// <summary>When the last message was.</summary>
        [JsonPropertyName("lastMessageAt")] public DateTimeOffset? LastMessageAt { get; init; }
        /// <summary>When it was closed.</summary>
        [JsonPropertyName("closedAt")] public DateTimeOffset? ClosedAt { get; init; }
        /// <summary>When it was created.</summary>
        [JsonPropertyName("createdAt")] public DateTimeOffset CreatedAt { get; init; }
    }

    /// <summary>A conversation with its latest messages.</summary>
    public sealed record ConversationWithMessages : Conversation
    {
        /// <summary>The latest messages, newest first.</summary>
        [JsonPropertyName("messages")] public IReadOnlyList<Message> Messages { get; init; } = Array.Empty<Message>();
        /// <summary>Whether there are older messages: read them with <c>Messages.ListAsync</c>, <c>Before</c> and <c>BeforeId</c> set from the first one here.</summary>
        [JsonPropertyName("hasMore")] public bool HasMore { get; init; }
    }

    /// <summary>A page of conversations, newest first.</summary>
    public sealed record ConversationList
    {
        /// <summary>The conversations.</summary>
        [JsonPropertyName("data")] public IReadOnlyList<Conversation> Data { get; init; } = Array.Empty<Conversation>();
        /// <summary>Whether older items exist beyond this page.</summary>
        [JsonPropertyName("hasMore")] public bool HasMore { get; init; }
    }
}
