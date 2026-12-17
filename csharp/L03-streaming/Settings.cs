// The one place to change the model. If you change it, change the prices too.
static class Settings
{
    public const string Model = "claude-opus-5-5";

    // US dollars per million tokens, checked 2026-12-07.
    public const decimal InputPrice = 4.00m;
    public const decimal OutputPrice = 20.00m;

    // A ceiling on the reply, thinking included. Run with --max-tokens to lower it.
    public const int MaxTokens = 4096;

    // Lesson 2's helpdesk rules, without the 50-word limit, so there is something to stream.
    // The eval cases in evals/cases/L03.jsonl carry a copy.
    public const string SystemPrompt =
        "You are the helpdesk assistant for a software team.\n" +
        "Rules:\n" +
        "1. Answer only questions about software development. For anything else, reply with exactly: I can only help with software questions.\n" +
        "2. Explain clearly. Use short numbered steps when someone has to do something.";

    public static decimal Cost(long inputTokens, long outputTokens) =>
        (inputTokens * InputPrice + outputTokens * OutputPrice) / 1_000_000m;
}
