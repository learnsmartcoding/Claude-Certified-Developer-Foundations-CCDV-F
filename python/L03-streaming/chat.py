"""Lesson 3: show the reply as it is written, and know when it is really finished.

Options: --naive (the buggy reader), --events (print each event),
--max-tokens N, --drop-after N (cut the stream after N pieces of text).
"""

import sys

import anthropic

import key_help
import reply_reader
import settings
import stop_reasons


def number_after(option: str) -> int | None:
    args = sys.argv[1:]
    if option not in args:
        return None
    index = args.index(option)
    return int(args[index + 1]) if index + 1 < len(args) and args[index + 1].isdigit() else None


def print_text(piece: str) -> None:
    print(piece, end="", flush=True)  # flush, or the text sits in a buffer and nothing "streams"


# The SDK adds these convenience events on top of the ones the API sends.
HELPER_EVENTS = {"text", "thinking", "signature", "citation", "input_json"}


def print_event(event) -> None:
    """For --events: one line per event, so you can see the order they arrive in."""
    if event.type in HELPER_EVENTS:
        return

    detail = ""
    if event.type == "content_block_start":
        detail = event.content_block.type
    elif event.type == "content_block_delta":
        detail = event.delta.type
        if event.delta.type == "text_delta":
            piece = event.delta.text.replace("\n", " ")
            detail = f'text_delta "{piece}"'
    elif event.type == "message_delta":
        detail = f"stop_reason={event.delta.stop_reason} output_tokens={event.usage.output_tokens}"

    print(f"\n  {event.type:<20} {detail}", end="", flush=True)


def timing(reply: reply_reader.StreamedReply) -> str:
    first = reply.first_text_seconds
    shown = "no text shown" if first is None else f"first text after {first:.2f}s"
    return f"{shown} | done after {reply.total_seconds:.2f}s"


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")

    # The Python SDK can't send a request with a missing or padded key, so check first.
    if key_help.unusable():
        return key_help.explain()

    # Reads the ANTHROPIC_API_KEY environment variable. Never put the key in code.
    client = anthropic.Anthropic()

    naive = "--naive" in sys.argv[1:]
    show_events = "--events" in sys.argv[1:]
    max_tokens = number_after("--max-tokens") or settings.MAX_TOKENS
    drop_after = number_after("--drop-after") or 0

    history: list[dict] = []

    print(f"Streaming helpdesk chat ({'NAIVE reader' if naive else 'fixed reader'}, max tokens {max_tokens}).")
    print("/quit leaves.")

    while True:
        try:
            line = input("\nyou> ").strip()
        except EOFError:
            break
        if line == "/quit":
            break
        if not line:
            continue

        history.append({"role": "user", "content": line})
        request = reply_reader.request_for(history, max_tokens)

        print("\nclaude> ", end="", flush=True)
        on_text = (lambda piece: None) if show_events else print_text

        try:
            if naive:
                reply = reply_reader.read_naive(client, request, on_text)
            else:
                reply = reply_reader.read(client, request, on_text, print_event if show_events else None, drop_after)
        except anthropic.AuthenticationError:  # 401: a wrong or expired key
            print()
            return key_help.explain()
        except anthropic.APIError as error:
            # Only the naive reader lets these through: it has no handling of its own.
            history.pop()
            print(f"\nThe request failed: {error}")
            continue

        print()

        if naive:
            # It believes the reply is complete. It never saw a stop reason or a token count.
            if reply.text:
                history.append({"role": "assistant", "content": reply.text})
            else:
                history.pop()
            print(f"\n  [{timing(reply)} | tokens and stop reason: never read]")
            continue

        if reply.failure:
            history.pop()
            if not reply.text:
                print(f"\nThe request failed: {reply.failure}")
                print("Your question was not saved, so ask again.")
            else:
                print(f"\nThe reply stopped part way: {reply.failure}")
                print("What you see is incomplete. It was not saved, so ask again.")
            continue

        message = reply.message
        if reply.stop_reason == "refusal" or not reply.text:
            # Nothing worth keeping, so forget the question too.
            history.pop()
            if not reply.text and reply.stop_reason != "refusal":
                truncated = stop_reasons.is_truncated(reply.stop_reason)
                print("\nNo text came back: thinking used up the limit." if truncated else "\nNo text came back.")
        else:
            # The assembled message keeps every block, thinking included, as in lesson 2.
            history.append({"role": "assistant", "content": message.content})

        if warning := stop_reasons.warning(reply.stop_reason):
            print(f"\nNote: {warning}")

        usage = message.usage
        print(
            f"\n  [{timing(reply)} | {usage.input_tokens} in, {usage.output_tokens} out | "
            f"${settings.cost(usage.input_tokens, usage.output_tokens):.6f} | stop: {reply.stop_reason}]"
        )

    return 0


if __name__ == "__main__":
    sys.exit(main())
