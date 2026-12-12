// The one place to change the model. If you change it, change the prices too.
static class Settings
{
    public const string Model = "claude-opus-5-5";

    // US dollars per million tokens, checked 2026-12-07.
    public const decimal InputPrice = 4.00m;
    public const decimal OutputPrice = 20.00m;

    public static decimal Cost(long inputTokens, long outputTokens) =>
        (inputTokens * InputPrice + outputTokens * OutputPrice) / 1_000_000m;
}
