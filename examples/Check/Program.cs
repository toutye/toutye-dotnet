// Reads the account, numbers, recent messages and a price, then shows a NotFound error.
// TOUTYE_API_KEY, TOUTYE_TO (required); TOUTYE_BASE_URL (optional).
using System;
using System.Threading.Tasks;
using Toutye;

var to = Environment.GetEnvironmentVariable("TOUTYE_TO");
if (string.IsNullOrWhiteSpace(to))
{
    Console.Error.WriteLine("Set TOUTYE_TO to a phone, like +2250700000000.");
    return 2;
}
var options = new ToutyeClientOptions();
var baseUrl = Environment.GetEnvironmentVariable("TOUTYE_BASE_URL");
if (!string.IsNullOrWhiteSpace(baseUrl)) options.BaseUrl = baseUrl;
using var client = new ToutyeClient(null, options);

try
{
    var account = await client.Account.GetAsync();
    Console.WriteLine($"account {account.Id} {account.Name} offer={account.Offer} currency={account.Currency} keyMode={account.KeyMode}");

    var numbers = await client.Numbers.ListAsync();
    Console.WriteLine($"numbers: {numbers.Data.Count}");
    foreach (var n in numbers.Data)
    {
        Console.WriteLine($"  {n.Id} {n.Phone} {n.Kind} status={n.Status} quality={n.QualityRating ?? "-"}");
    }

    Console.WriteLine("latest messages:");
    var seen = 0;
    await foreach (var m in client.Messages.ListAutoPagingAsync(new MessageListParams { Limit = 2 }))
    {
        Console.WriteLine($"  {m.Id} {m.Direction} {m.Type} status={m.Status} createdAt={m.CreatedAt:O}");
        if (++seen >= 5) break;
    }

    var quote = await client.Pricing.QuoteAsync(new PriceQuoteParams { To = to, Category = "service" });
    Console.WriteLine($"quote service to {to}: {quote.PriceMicros} micros {quote.Currency} free={quote.Free} country={quote.Country ?? "-"}");
}
catch (ToutyeException e)
{
    Console.Error.WriteLine($"{e.GetType().Name} status={e.Status} code={e.Code}: {e.Message}");
    return 1;
}

try
{
    await client.Messages.GetAsync("msg_does_not_exist");
    Console.WriteLine("unexpected: msg_does_not_exist was found");
    return 1;
}
catch (NotFoundException e)
{
    Console.WriteLine($"not found as expected: {e.GetType().Name} status={e.Status} code={e.Code} message=\"{e.Message}\" requestId={e.RequestId ?? "-"}");
}
return 0;
