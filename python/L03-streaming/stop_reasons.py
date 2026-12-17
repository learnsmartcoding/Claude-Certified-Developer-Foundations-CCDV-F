"""Every stop reason, and what it asks of your code."""


def is_truncated(stop_reason: str) -> bool:
    """Cut off part way: the text is real, but there was more to come."""
    return stop_reason in ("max_tokens", "model_context_window_exceeded")


def warning(stop_reason: str) -> str | None:
    """None means the reply is complete and there is nothing to tell the user."""
    match stop_reason:
        case "end_turn":  # Claude finished.
            return None
        case "stop_sequence":  # It hit a stop sequence we asked for.
            return None
        case "max_tokens":
            return "The reply was cut off at the max_tokens limit. Raise the limit, or ask Claude to continue."
        case "model_context_window_exceeded":
            return "The reply was cut off: the conversation filled the context window. Start a new session."
        case "refusal":
            return "Claude declined. Treat any text above as incomplete and discard it."
        case "tool_use":
            return "Claude wants to call a tool. This program has none yet."
        case "pause_turn":
            return "A server tool paused the turn. This program uses none yet."
        case _:
            return f'Unknown stop reason "{stop_reason}". Don\'t assume the reply is complete.'
