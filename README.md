# Toutye .NET library

The official .NET client for the [Toutye API](https://toutye.com): send and receive WhatsApp messages, manage contacts, templates and campaigns, and verify webhooks.

Targets .NET 8 and .NET Standard 2.0 (.NET Framework 4.6.2+, .NET Core 2.0+, Mono, Unity).

## Install

```sh
dotnet add package Toutye
```

## Send a text

```csharp
using Toutye;

using var client = new ToutyeClient("tt_live_..."); // or set TOUTYE_API_KEY and pass null

var message = await client.Messages.SendAsync(MessageSendParams.ForText("+2250700000000", "Your order is on its way."));
Console.WriteLine($"{message.Id} {message.Status}");
```

Every send carries an `Idempotency-Key` (yours or a new one), so a retried send never goes out twice. A batch's key covers each message by its place in the list, so the same list with the same key sends once; a message may also carry its own `IdempotencyKey`:

```csharp
await client.Messages.SendAsync(
    MessageSendParams.ForText("+2250700000000", "Hello"),
    new RequestOptions { IdempotencyKey = "order-1234-shipped" });
```

## Send a template

```csharp
var templates = await client.Templates.ListAsync(new TemplateListParams { Status = "approved" });

await client.Messages.SendAsync(new MessageSendParams
{
    To = "+2250700000000",
    Type = "template",
    Template = new TemplateContent { Name = "order_shipped", Language = "fr", Parameters = new[] { "Awa", "1234" } },
});
```

## Iterate a list

Lists are newest first. `ListAsync` returns one page; `ListAutoPagingAsync` walks every page:

```csharp
await foreach (var m in client.Messages.ListAutoPagingAsync(new MessageListParams { Direction = "in" }, cancellationToken: ct))
{
    Console.WriteLine($"{m.CreatedAt:O} {m.From} {m.Type}");
}
```

Each next page asks for items before the last item's time and id (`Before` and `BeforeId`), so items created at the same instant are never skipped; it continues while the page says `HasMore`. Numbers and webhook endpoints are not paged: their `ListAutoPagingAsync` makes one call.

A conversation from `Conversations.GetAsync` holds its latest messages; when `HasMore` is true, ask for the older ones with `Messages.ListAsync` and `ConversationId`, `Before` and `BeforeId`, from the first message you have.

## Verify a webhook

Read the raw body before any JSON parsing, then:

```csharp
// ASP.NET Core minimal API
app.MapPost("/toutye/webhook", async (HttpRequest request) =>
{
    using var buffer = new MemoryStream();
    await request.Body.CopyToAsync(buffer);
    try
    {
        var evt = Webhook.Verify(
            buffer.ToArray(),
            request.Headers["Toutye-Timestamp"].ToString(),
            request.Headers["Toutye-Signature"].ToString(),
            Environment.GetEnvironmentVariable("TOUTYE_WEBHOOK_SECRET")!);

        switch (evt)
        {
            case EndpointVerificationEvent verification:
                return Results.Text(verification.Data.Challenge);
            case MessageReceivedEvent received:
                Console.WriteLine($"{received.Data.From} wrote: {received.Data.Type}");
                break;
            case MessageFailedEvent failed:
                Console.WriteLine($"{failed.Data.MessageId} failed: {failed.Data.Error.Code}");
                break;
            case WebhookTestEvent test:
                Console.WriteLine($"test: {test.Data.Message}");
                break;
            case UnknownEvent other:
                Console.WriteLine($"ignored {other.Type}");
                break;
        }
        return Results.Ok();
    }
    catch (SignatureException)
    {
        return Results.BadRequest();
    }
});
```

When you add the address or press Verify, Toutye posts `endpoint.verification`: answer 200 with its `challenge`, as above, or the address stays unverified and gets no events.

`Webhook.Verify` also takes the headers as a dictionary (names matched without regard to case). It refuses a timestamp more than 5 minutes from your clock (`WebhookVerifyOptions.Tolerance`) and accepts any matching `v1=` signature while a secret change overlaps. The same event may be delivered more than once with the same `Id`: skip ids you have seen. On `ContactErasedEvent`, erase your own copy of that person too.

## Errors

Every API error is a `ToutyeException` with `Status`, `Code`, `Message` (the API's own words), `Field` and `RequestId`:

| Type | When |
| --- | --- |
| `ValidationException` | 400, 422 |
| `AuthenticationException` | 401 |
| `PermissionException` | 403 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |
| `RateLimitException` | 429, with `RetryAfter` |
| `ServerException` | 5xx |
| `ConnectionException` | network failure or timeout (`Status` 0, `Code` `connection_error`) |
| `SignatureException` | a webhook failed verification (`Code` `invalid_signature`) |

```csharp
try
{
    await client.Messages.GetAsync("msg_does_not_exist");
}
catch (NotFoundException e)
{
    Console.WriteLine($"{e.Code}: {e.Message}");
}
```

## Options

```csharp
var client = new ToutyeClient(apiKey, new ToutyeClientOptions
{
    Timeout = TimeSpan.FromSeconds(30),           // per attempt
    MaxRetries = 2,                               // up to 3 attempts
    HttpClient = myHttpClient,                    // optional; or HttpMessageHandler
});
```

GET and DELETE requests, `Messages.SendAsync` and `Messages.SendBatchAsync` are retried after a 429, a 5xx or a connection failure, waiting for `Retry-After` when given (at most 60 s), else 0.5 s, 1 s, 2 s ... up to 8 s with jitter. Other POST and PATCH requests are never retried. Per call, `RequestOptions` sets `IdempotencyKey`, `Timeout` and `MaxRetries`.

Money is in integer micros (`PriceMicros`, `AvailableMicros`): 1,000,000 micros = 1 unit of your wallet currency. Times are `DateTimeOffset` and are always sent as UTC.

## Examples

`examples/Send` sends a text and follows it to delivery; `examples/Check` reads the account, numbers, messages and a price. Both read `TOUTYE_API_KEY`, `TOUTYE_BASE_URL` and `TOUTYE_TO`:

```sh
TOUTYE_TO=+2250700000000 dotnet run --project examples/Send
```

## License

MIT
