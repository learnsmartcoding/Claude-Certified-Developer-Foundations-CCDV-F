using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;

// A deliberately small checker for the cases in evals/cases/L03.jsonl.
// Lesson 5 replaces it with a proper eval runner.
// New here: every case is streamed, and we time the first text as well as the whole reply.
static class EvalRunner
{
    public static async Task<int> Run(AnthropicClient client, bool naive)
    {
        var root = FindRepoRoot();
        var casesFile = Path.Combine(root, "evals", "cases", "L03.jsonl");
        var resultsFile = Path.Combine(root, "evals", "results", naive ? "L03-csharp-naive.jsonl" : "L03-csharp.jsonl");

        var results = new List<string>();
        var passed = 0;
        var totalCost = 0m;

        Console.WriteLine(naive ? "Reader: NAIVE (stops at the first block)\n" : "Reader: fixed\n");

        foreach (var line in File.ReadLines(casesFile).Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            using var document = JsonDocument.Parse(line);
            var testCase = document.RootElement;
            var id = testCase.GetProperty("id").GetString()!;
            var maxTokens = testCase.GetProperty("max_tokens").GetInt32();
            List<MessageParam> history = [new UserMessageParam { Content = testCase.GetProperty("prompt").GetString()! }];
            var request = Requests.Create(history, maxTokens);

            StreamedReply reply;
            try
            {
                reply = naive
                    ? await ReplyReader.ReadNaive(client, request, _ => { })
                    : await ReplyReader.Read(client, request, _ => { });
            }
            catch (AnthropicUnauthorizedException)
            {
                return KeyHelp.Explain();
            }

            var truncated = StopReasons.IsTruncated(reply.StopReason);
            var failedChecks = testCase.GetProperty("checks").EnumerateArray()
                .Where(check => !Passes(check, reply.Text, reply.StopReason, truncated))
                .Select(check => check.GetRawText())
                .ToList();

            var usage = reply.Message?.Usage; // the naive reader never gets one
            decimal? cost = usage is null ? null : Settings.Cost(usage.InputTokens, usage.OutputTokens);
            var firstText = reply.FirstTextSeconds is { } first ? Math.Round(first, 2) : (double?)null;
            var seconds = Math.Round(reply.TotalSeconds, 2);
            totalCost += cost ?? 0;
            if (failedChecks.Count == 0) passed++;

            Console.WriteLine(
                $"{(failedChecks.Count == 0 ? "PASS" : "FAIL")}  {id}  stop: {(reply.StopReason.Length > 0 ? reply.StopReason : "(none)")}  " +
                $"first text {(firstText is null ? "never" : $"{firstText}s")}, done {seconds}s  " +
                (cost is null ? "cost not read" : $"${cost:F6}"));
            if (reply.Failure is not null) Console.WriteLine($"      stream failed: {reply.Failure}");
            foreach (var check in failedChecks)
            {
                Console.WriteLine($"      failed: {check}");
            }

            results.Add(JsonSerializer.Serialize(new
            {
                id,
                model = Settings.Model,
                reader = naive ? "naive" : "fixed",
                passed = failedChecks.Count == 0,
                stop_reason = reply.StopReason,
                flagged_truncated = truncated,
                first_text_seconds = firstText,
                seconds,
                input_tokens = usage?.InputTokens,
                output_tokens = usage?.OutputTokens,
                cost_usd = cost,
            }));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(resultsFile)!);
        File.WriteAllLines(resultsFile, results);

        Console.WriteLine($"\n{passed}/{results.Count} passed" +
            (naive ? ". The calls were billed, but this reader never reads the usage." : $", total cost ${totalCost:F6}"));
        return passed == results.Count ? 0 : 1;
    }

    static bool Passes(JsonElement check, string text, string stopReason, bool truncated)
    {
        string Field(string name) => check.GetProperty(name).GetString()!;

        return Field("type") switch
        {
            "stop_reason" => stopReason == Field("equals"),
            "flagged_truncated" => truncated == check.GetProperty("equals").GetBoolean(),
            "contains" => text.Contains(Field("value"), StringComparison.OrdinalIgnoreCase),
            "min_words" => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length >= check.GetProperty("value").GetInt32(),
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
