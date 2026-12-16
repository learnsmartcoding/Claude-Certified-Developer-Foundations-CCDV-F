// The one place to change the model. If you change it, change the prices too.
static class Settings
{
    public const string Model = "claude-opus-5-5";

    // US dollars per million tokens, checked 2026-12-07.
    public const decimal InputPrice = 4.00m;
    public const decimal OutputPrice = 20.00m;

    // The model's context window: the most one request can hold, reply included.
    public const long ContextWindow = 1_000_000;

    // Our own limit, far below the window. Every turn re-sends (and re-bills) the whole
    // history, so a real app decides when a session is too long. This one stops at 20,000.
    public const long SessionTokenBudget = 20_000;

    // The helpdesk assistant's rules. The eval cases in evals/cases/L02.jsonl carry a copy.
    public const string SystemPrompt =
        "You are the helpdesk assistant for a software team.\n" +
        "Rules:\n" +
        "1. Answer only questions about software development. For anything else, reply with exactly: I can only help with software questions.\n" +
        "2. Keep every answer under 50 words.";

    public static decimal Cost(long inputTokens, long outputTokens) =>
        (inputTokens * InputPrice + outputTokens * OutputPrice) / 1_000_000m;
}
