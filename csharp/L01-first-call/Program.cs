// Lesson 1: one request to Claude, and how to read what comes back.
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

Message response;
try
{
    response = await client.Messages.Create(new MessageCreateParams
    {
        Model = Settings.Model,
        MaxTokens = 4096, // a ceiling on the reply, thinking included
        Messages =
        [
            new UserMessageParam
            {
                Content = "My app gets 'connection refused' when it calls localhost. " +
                          "Give me three things to check, one line each.",
            },
        ],
    });
}
catch (AnthropicUnauthorizedException) // 401: no key, a wrong key, or an expired one
{
    return KeyHelp.Explain();
}

var answer = Reply.Text(response);
var stopReason = Reply.StopReason(response);
var usage = response.Usage;

Console.WriteLine(answer.Length > 0 ? answer : "(no text came back)");

if (stopReason == "max_tokens")
{
    Console.WriteLine("\nNote: the reply was cut off at the MaxTokens limit.");
}
else if (stopReason == "refusal")
{
    Console.WriteLine("\nNote: Claude declined this request.");
}

Console.WriteLine();
Console.WriteLine($"Stop reason : {stopReason}");
Console.WriteLine($"Tokens      : {usage.InputTokens} in, {usage.OutputTokens} out");
Console.WriteLine($"Cost        : ${Settings.Cost(usage.InputTokens, usage.OutputTokens):F6}");
return 0;
