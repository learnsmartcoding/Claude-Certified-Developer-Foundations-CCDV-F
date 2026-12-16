using Anthropic.Models.Messages;

static class Reply
{
    // A response is a list of blocks. A thinking block can come before the text,
    // so pick blocks by type, never by position.
    public static string Text(Message response) =>
        string.Concat(response.Content.Select(block => block.Value).OfType<TextBlock>().Select(block => block.Text));

    // The API's own name for why Claude stopped, such as "end_turn" or "max_tokens".
    public static string StopReason(Message response) => response.StopReason?.Raw() ?? "";

    // Claude's turn, ready to go back into the history. Keep every block exactly as it came,
    // thinking blocks included. Keeping only the text is the classic mistake.
    public static AssistantMessageParam ToHistory(Message response) => new()
    {
        Content = response.Content.Select(block => new ContentBlockParam(block.Json)).ToList(),
    };
}
