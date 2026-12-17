// Every stop reason, and what it asks of your code.
static class StopReasons
{
    // Cut off part way: the text is real, but there was more to come.
    public static bool IsTruncated(string stopReason) =>
        stopReason is "max_tokens" or "model_context_window_exceeded";

    // Null means the reply is complete and there is nothing to tell the user.
    public static string? Warning(string stopReason) => stopReason switch
    {
        "end_turn" => null,      // Claude finished.
        "stop_sequence" => null, // It hit a stop sequence we asked for.
        "max_tokens" => "The reply was cut off at the MaxTokens limit. Raise the limit, or ask Claude to continue.",
        "model_context_window_exceeded" => "The reply was cut off: the conversation filled the context window. Start a new session.",
        "refusal" => "Claude declined. Treat any text above as incomplete and discard it.",
        "tool_use" => "Claude wants to call a tool. This program has none yet.",
        "pause_turn" => "A server tool paused the turn. This program uses none yet.",
        _ => $"Unknown stop reason \"{stopReason}\". Don't assume the reply is complete.",
    };
}
