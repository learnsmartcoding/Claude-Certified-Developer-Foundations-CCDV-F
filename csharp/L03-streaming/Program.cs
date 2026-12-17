// Lesson 3: show the reply as it is written, and know when it is really finished.
using System.Text;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;

Console.OutputEncoding = Encoding.UTF8;

// Reads the ANTHROPIC_API_KEY environment variable. Never put the key in code.
var client = new AnthropicClient();

var naive = args.Contains("--naive");            // use the buggy reader
var showEvents = args.Contains("--events");      // print each event instead of the text
var maxTokens = NumberAfter("--max-tokens") ?? Settings.MaxTokens;
var dropAfter = NumberAfter("--drop-after") ?? 0; // cut the stream after this many pieces

// "dotnet run -- eval" runs the shared test cases instead. Add --naive to watch them fail.
if (args is ["eval", ..])
{
    return await EvalRunner.Run(client, naive);
}

var history = new List<MessageParam>();

Console.WriteLine($"Streaming helpdesk chat ({(naive ? "NAIVE reader" : "fixed reader")}, max tokens {maxTokens}).");
Console.WriteLine("/quit leaves.");

while (true)
{
    Console.Write("\nyou> ");
    var line = Console.ReadLine()?.Trim();
    if (line is null or "/quit") break;
    if (line.Length == 0) continue;

    history.Add(new UserMessageParam { Content = line });
    var request = Requests.Create(history, maxTokens);

    Console.Write("\nclaude> ");
    Action<string> print = showEvents ? _ => { } : Console.Write;

    StreamedReply reply;
    try
    {
        reply = naive
            ? await ReplyReader.ReadNaive(client, request, print)
            : await ReplyReader.Read(client, request, print, showEvents ? PrintEvent : null, dropAfter);
    }
    catch (AnthropicUnauthorizedException) // 401: no key, a wrong key, or an expired one
    {
        Console.WriteLine();
        return KeyHelp.Explain();
    }
    catch (Exception error) when (error is AnthropicException or IOException)
    {
        // Only the naive reader lets these through: it has no handling of its own.
        history.RemoveAt(history.Count - 1);
        Console.WriteLine($"\nThe request failed: {error.Message}");
        continue;
    }

    Console.WriteLine();

    if (naive)
    {
        // It believes the reply is complete. It never saw a stop reason or a token count.
        if (reply.Text.Length > 0) history.Add(new AssistantMessageParam { Content = reply.Text });
        else history.RemoveAt(history.Count - 1);

        Console.WriteLine($"\n  [{Timing(reply)} | tokens and stop reason: never read]");
        continue;
    }

    if (reply.Failure is not null)
    {
        history.RemoveAt(history.Count - 1);
        if (reply.Text.Length == 0)
        {
            Console.WriteLine($"\nThe request failed: {reply.Failure}");
            Console.WriteLine("Your question was not saved, so ask again.");
        }
        else
        {
            Console.WriteLine($"\nThe reply stopped part way: {reply.Failure}");
            Console.WriteLine("What you see is incomplete. It was not saved, so ask again.");
        }
        continue;
    }

    var message = reply.Message!;
    if (reply.StopReason == "refusal" || reply.Text.Length == 0)
    {
        // Nothing worth keeping, so forget the question too.
        history.RemoveAt(history.Count - 1);
        if (reply.Text.Length == 0 && reply.StopReason != "refusal")
        {
            Console.WriteLine(StopReasons.IsTruncated(reply.StopReason)
                ? "\nNo text came back: thinking used up the limit."
                : "\nNo text came back.");
        }
    }
    else
    {
        // The assembled message keeps every block, thinking included, as in lesson 2.
        history.Add(new AssistantMessageParam
        {
            Content = message.Content.Select(block => new ContentBlockParam(block.Json)).ToList(),
        });
    }

    if (StopReasons.Warning(reply.StopReason) is { } warning)
    {
        Console.WriteLine($"\nNote: {warning}");
    }

    var usage = message.Usage;
    Console.WriteLine(
        $"\n  [{Timing(reply)} | {usage.InputTokens} in, {usage.OutputTokens} out | " +
        $"${Settings.Cost(usage.InputTokens, usage.OutputTokens):F6} | stop: {reply.StopReason}]");
}

return 0;

string Timing(StreamedReply reply) =>
    (reply.FirstTextSeconds is { } first ? $"first text after {first:F2}s" : "no text shown") +
    $" | done after {reply.TotalSeconds:F2}s";

// For --events: one line per event, so you can see the order they arrive in.
static void PrintEvent(RawMessageStreamEvent streamEvent)
{
    var name = streamEvent.Json.GetProperty("type").GetString();
    var detail = "";

    if (streamEvent.TryPickContentBlockStart(out var start))
    {
        detail = start.ContentBlock.Json.GetProperty("type").GetString()!;
    }
    else if (streamEvent.TryPickContentBlockDelta(out var blockDelta))
    {
        detail = blockDelta.Delta.TryPickText(out var piece)
            ? $"text_delta \"{piece.Text.ReplaceLineEndings(" ")}\""
            : blockDelta.Delta.Json.GetProperty("type").GetString()!;
    }
    else if (streamEvent.TryPickDelta(out var messageDelta))
    {
        detail = $"stop_reason={messageDelta.Delta.StopReason?.Raw()} output_tokens={messageDelta.Usage.OutputTokens}";
    }

    Console.Write($"\n  {name,-20} {detail}");
}

int? NumberAfter(string option)
{
    var index = Array.IndexOf(args, option);
    return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out var number) ? number : null;
}
