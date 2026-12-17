using Anthropic.Models.Messages;

// One place that builds the request, so the chat and the evals send exactly the same thing.
// Nothing here says "stream": calling CreateStreaming instead of Create does that.
static class Requests
{
    public static MessageCreateParams Create(IReadOnlyList<MessageParam> history, int maxTokens) => new()
    {
        Model = Settings.Model,
        MaxTokens = maxTokens,
        System = Settings.SystemPrompt,
        Messages = history,
    };
}
