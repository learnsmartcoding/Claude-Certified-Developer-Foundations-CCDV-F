// Lesson 2: Claude has no memory. This chat sends the whole conversation on every turn.
using System.Text;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;

Console.OutputEncoding = Encoding.UTF8;

// Reads the ANTHROPIC_API_KEY environment variable. Never put the key in code.
var client = new AnthropicClient();

// "dotnet run -- eval" runs the shared test cases instead.
if (args is ["eval"])
{
    return await EvalRunner.Run(client);
}

// "dotnet run -- --no-system" chats without the helpdesk rules.
string? system = args.Contains("--no-system") ? null : Settings.SystemPrompt;

// The conversation lives here, in our program. Claude keeps nothing between calls.
var history = new List<MessageParam>();
var turns = new List<Turn>();

Console.WriteLine(system is null ? "Chat with no system prompt." : "Helpdesk chat (system prompt on).");
Console.WriteLine("/reset starts a new session. /quit leaves.");

while (true)
{
    Console.Write("\nyou> ");
    var line = Console.ReadLine()?.Trim();
    if (line is null or "/quit") break;
    if (line.Length == 0) continue;

    if (line == "/reset")
    {
        // A session ends here. Drop the history and Claude knows nothing about it.
        SessionLog.Print(turns);
        history.Clear();
        turns.Clear();
        Console.WriteLine("\nNew session. Claude has no idea what we said before.");
        continue;
    }

    history.Add(new UserMessageParam { Content = line });

    long counted;
    Message response;
    try
    {
        // Count first: free, and it tells us what we are about to send.
        counted = (await client.Messages.CountTokens(Requests.Count(history, system))).InputTokens;
        if (counted > Settings.SessionTokenBudget)
        {
            history.RemoveAt(history.Count - 1);
            Console.WriteLine($"\nThis conversation is already {counted} tokens and the budget is {Settings.SessionTokenBudget}.");
            Console.WriteLine("Nothing was sent. Type /reset to start a new session.");
            continue;
        }

        response = await client.Messages.Create(Requests.Create(history, system, maxTokens: 4096));
    }
    catch (AnthropicUnauthorizedException) // 401: no key, a wrong key, or an expired one
    {
        return KeyHelp.Explain();
    }
    catch (Exception error) when (error is AnthropicServiceException or AnthropicIOException)
    {
        // Lesson 4 handles errors properly. For now: keep the session alive.
        history.RemoveAt(history.Count - 1);
        Console.WriteLine($"\nThe request failed: {error.Message}");
        Console.WriteLine("Your last message was not kept. Try again.");
        continue;
    }

    var usage = response.Usage;
    var turn = new Turn(counted, usage.InputTokens, usage.OutputTokens);
    turns.Add(turn);

    var answer = Reply.Text(response);
    var stopReason = Reply.StopReason(response);

    if (response.Content.Count == 0)
    {
        // An empty reply can't go back into the history, so forget this message too.
        history.RemoveAt(history.Count - 1);
        Console.WriteLine($"\nClaude sent nothing back (stop reason: {stopReason}). Your message was not kept.");
    }
    else
    {
        history.Add(Reply.ToHistory(response));
        Console.WriteLine($"\nclaude> {(answer.Length > 0 ? answer : "(no text came back)")}");
    }

    if (stopReason == "max_tokens")
    {
        Console.WriteLine("\nNote: the reply was cut off at the MaxTokens limit.");
    }
    else if (stopReason == "refusal")
    {
        Console.WriteLine("\nNote: Claude declined this request.");
    }

    Console.WriteLine();
    Console.WriteLine(
        $"  [turn {turns.Count}] counted {turn.Counted} before sending | billed {turn.Input} in, {turn.Output} out | " +
        $"turn ${turn.Cost:F6} | session ${turns.Sum(t => t.Cost):F6} | stop: {stopReason}");
}

SessionLog.Print(turns);
return 0;
