using Anthropic.Models.Messages;

// One place that builds the requests, so the chat and the evals send exactly the same thing.
// Claude remembers nothing between calls: every request carries the whole history.
static class Requests
{
    public static MessageCreateParams Create(IReadOnlyList<MessageParam> history, string? system, int maxTokens)
    {
        var request = new MessageCreateParams
        {
            Model = Settings.Model,
            MaxTokens = maxTokens, // a ceiling on the reply, thinking included
            Messages = history,
        };
        return system is null ? request : request with { System = system };
    }

    // The same request, but only counted. Counting is free and does not run the model.
    public static MessageCountTokensParams Count(IReadOnlyList<MessageParam> history, string? system)
    {
        var request = new MessageCountTokensParams
        {
            Model = Settings.Model,
            Messages = history,
        };
        return system is null ? request : request with { System = system };
    }
}
