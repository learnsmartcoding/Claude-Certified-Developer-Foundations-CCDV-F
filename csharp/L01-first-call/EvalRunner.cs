using System.Diagnostics;
using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;

// A deliberately small checker for the cases in evals/cases/L01.jsonl.
// Lesson 5 replaces it with a proper eval runner.
static class EvalRunner
{
    public static async Task<int> Run(AnthropicClient client)
    {
        var root = FindRepoRoot();
        var casesFile = Path.Combine(root, "evals", "cases", "L01.jsonl");
        var resultsFile = Path.Combine(root, "evals", "results", "L01-csharp.jsonl");

        var results = new List<string>();
        var passed = 0;
        var totalCost = 0m;

        foreach (var line in File.ReadLines(casesFile).Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            using var document = JsonDocument.Parse(line);
            var testCase = document.RootElement;
            var id = testCase.GetProperty("id").GetString()!;
            var turns = testCase.GetProperty("turns");

            if (turns.GetArrayLength() != 1 || testCase.TryGetProperty("system", out _))
            {
                throw new NotSupportedException($"{id}: this runner handles one turn and no system prompt.");
            }

            var watch = Stopwatch.StartNew();
            Message response;
            try
            {
                response = await client.Messages.Create(new MessageCreateParams
                {
                    Model = Settings.Model,
                    MaxTokens = testCase.GetProperty("max_tokens").GetInt32(),
                    Messages = [new UserMessageParam { Content = turns[0].GetString()! }],
                });
            }
            catch (AnthropicUnauthorizedException)
            {
                return KeyHelp.Explain();
            }
            watch.Stop();

            var text = Reply.Text(response);
            var stopReason = Reply.StopReason(response);
            var failedChecks = testCase.GetProperty("checks").EnumerateArray()
                .Where(check => !Passes(check, text, stopReason))
                .Select(check => check.GetRawText())
                .ToList();

            var usage = response.Usage;
            var cost = Settings.Cost(usage.InputTokens, usage.OutputTokens);
            var seconds = Math.Round(watch.Elapsed.TotalSeconds, 2);
            totalCost += cost;
            if (failedChecks.Count == 0) passed++;

            Console.WriteLine(
                $"{(failedChecks.Count == 0 ? "PASS" : "FAIL")}  {id}  {stopReason}  " +
                $"{usage.InputTokens} in, {usage.OutputTokens} out  ${cost:F6}  {seconds}s");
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
                input_tokens = usage.InputTokens,
                output_tokens = usage.OutputTokens,
                cost_usd = cost,
                seconds,
            }));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(resultsFile)!);
        File.WriteAllLines(resultsFile, results);

        Console.WriteLine($"\n{passed}/{results.Count} passed, total cost ${totalCost:F6}");
        return passed == results.Count ? 0 : 1;
    }

    static bool Passes(JsonElement check, string text, string stopReason)
    {
        string Field(string name) => check.GetProperty(name).GetString()!;

        return Field("type") switch
        {
            "stop_reason" => stopReason == Field("equals"),
            "contains" => text.Contains(Field("value"), StringComparison.OrdinalIgnoreCase),
            "not_contains" => !text.Contains(Field("value"), StringComparison.OrdinalIgnoreCase),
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
