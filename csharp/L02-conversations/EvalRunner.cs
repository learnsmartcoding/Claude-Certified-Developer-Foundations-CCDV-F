using System.Diagnostics;
using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;

// A deliberately small checker for the cases in evals/cases/L02.jsonl.
// Lesson 5 replaces it with a proper eval runner.
// Unlike lesson 1, a case can have several turns and a system prompt.
static class EvalRunner
{
    public static async Task<int> Run(AnthropicClient client)
    {
        var root = FindRepoRoot();
        var casesFile = Path.Combine(root, "evals", "cases", "L02.jsonl");
        var resultsFile = Path.Combine(root, "evals", "results", "L02-csharp.jsonl");

        var results = new List<string>();
        var passed = 0;
        var totalCost = 0m;

        foreach (var line in File.ReadLines(casesFile).Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            using var document = JsonDocument.Parse(line);
            var testCase = document.RootElement;
            var id = testCase.GetProperty("id").GetString()!;
            var system = testCase.TryGetProperty("system", out var systemElement) ? systemElement.GetString() : null;
            var maxTokens = testCase.GetProperty("max_tokens").GetInt32();

            // Play the conversation: send each user turn, keep Claude's reply in the history.
            var history = new List<MessageParam>();
            var inputPerTurn = new List<long>();
            long outputTokens = 0;
            Message? last = null;
            var watch = Stopwatch.StartNew();

            foreach (var turn in testCase.GetProperty("turns").EnumerateArray())
            {
                history.Add(new UserMessageParam { Content = turn.GetString()! });
                try
                {
                    last = await client.Messages.Create(Requests.Create(history, system, maxTokens));
                }
                catch (AnthropicUnauthorizedException)
                {
                    return KeyHelp.Explain();
                }

                inputPerTurn.Add(last.Usage.InputTokens);
                outputTokens += last.Usage.OutputTokens;
                if (last.Content.Count == 0) break; // nothing to put in the history, so stop here
                history.Add(Reply.ToHistory(last));
            }
            watch.Stop();

            var text = last is null ? "" : Reply.Text(last);
            var stopReason = last is null ? "" : Reply.StopReason(last);
            var failedChecks = testCase.GetProperty("checks").EnumerateArray()
                .Where(check => !Passes(check, text, stopReason, inputPerTurn))
                .Select(check => check.GetRawText())
                .ToList();

            var inputTokens = inputPerTurn.Sum();
            var cost = Settings.Cost(inputTokens, outputTokens);
            var seconds = Math.Round(watch.Elapsed.TotalSeconds, 2);
            totalCost += cost;
            if (failedChecks.Count == 0) passed++;

            Console.WriteLine(
                $"{(failedChecks.Count == 0 ? "PASS" : "FAIL")}  {id}  {stopReason}  " +
                $"input per turn {string.Join(" > ", inputPerTurn)}, {outputTokens} out  ${cost:F6}  {seconds}s");
            foreach (var check in failedChecks)
            {
                Console.WriteLine($"      failed: {check}");
            }

            results.Add(JsonSerializer.Serialize(new
            {
                id,
                model = Settings.Model,
                passed = failedChecks.Count == 0,
                stop_reason = stopReason,
                turns = inputPerTurn.Count,
                input_tokens_per_turn = inputPerTurn,
                input_tokens = inputTokens,
                output_tokens = outputTokens,
                cost_usd = cost,
                seconds,
            }));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(resultsFile)!);
        File.WriteAllLines(resultsFile, results);

        Console.WriteLine($"\n{passed}/{results.Count} passed, total cost ${totalCost:F6}");
        return passed == results.Count ? 0 : 1;
    }

    // Every check looks at the last reply, except input_tokens_grow, which looks at every turn.
    static bool Passes(JsonElement check, string text, string stopReason, List<long> inputPerTurn)
    {
        string Field(string name) => check.GetProperty(name).GetString()!;

        return Field("type") switch
        {
            "stop_reason" => stopReason == Field("equals"),
            "contains" => text.Contains(Field("value"), StringComparison.OrdinalIgnoreCase),
            "not_contains" => !text.Contains(Field("value"), StringComparison.OrdinalIgnoreCase),
            "max_words" => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length <= check.GetProperty("value").GetInt32(),
            "input_tokens_grow" => inputPerTurn.Count >= 2 && inputPerTurn.Zip(inputPerTurn.Skip(1)).All(pair => pair.Second > pair.First),
            var other => throw new NotSupportedException($"Unknown check type: {other}"),
        };
    }

    static string FindRepoRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !Directory.Exists(Path.Combine(folder.FullName, "evals", "cases")))
        {
            folder = folder.Parent;
        }
        return folder?.FullName ?? throw new DirectoryNotFoundException("Could not find evals/cases above this program.");
    }
}
