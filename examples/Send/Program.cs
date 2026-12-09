// Sends one text and follows it until it is delivered, read or failed.
// TOUTYE_API_KEY, TOUTYE_TO (required); TOUTYE_BASE_URL, TOUTYE_TEXT (optional).
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Toutye;

var to = Environment.GetEnvironmentVariable("TOUTYE_TO");
if (string.IsNullOrWhiteSpace(to))
{
    Console.Error.WriteLine("Set TOUTYE_TO to the recipient's phone, like +2250700000000.");
    return 2;
}
var text = Environment.GetEnvironmentVariable("TOUTYE_TEXT");
if (string.IsNullOrWhiteSpace(text)) text = "Hello from toutye-dotnet " + ToutyeClient.Version;

var options = new ToutyeClientOptions();
var baseUrl = Environment.GetEnvironmentVariable("TOUTYE_BASE_URL");
if (!string.IsNullOrWhiteSpace(baseUrl)) options.BaseUrl = baseUrl;

using var client = new ToutyeClient(null, options);
try
{
    var message = await client.Messages.SendAsync(MessageSendParams.ForText(to, text));
    Console.WriteLine($"sent {message.Id} status={message.Status}");

    var clock = Stopwatch.StartNew();
    while (message.Status is not ("delivered" or "read" or "failed") && clock.Elapsed < TimeSpan.FromSeconds(120))
    {
        await Task.Delay(TimeSpan.FromSeconds(3));
        message = await client.Messages.GetAsync(message.Id);
        Console.WriteLine($"  {clock.Elapsed.TotalSeconds:0}s status={message.Status}");
    }

    Console.WriteLine($"final {message.Id} status={message.Status}" + (message.Error is { } e ? $" error={e.Code}: {e.Message}" : ""));
    return message.Status is "delivered" or "read" ? 0 : 1;
}
catch (ToutyeException e)
{
    Console.Error.WriteLine($"{e.GetType().Name} status={e.Status} code={e.Code} field={e.Field} requestId={e.RequestId}: {e.Message}");
    return 1;
}
