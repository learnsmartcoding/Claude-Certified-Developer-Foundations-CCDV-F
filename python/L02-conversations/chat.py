"""Lesson 2: Claude has no memory. This chat sends the whole conversation on every turn."""

import sys
from dataclasses import dataclass

import anthropic

import key_help
import settings
from reply import text_of


@dataclass
class Turn:
    """What one turn cost: the count we made before sending, and what the API billed."""

    counted: int
    input: int
    output: int

    @property
    def cost(self) -> float:
        return settings.cost(self.input, self.output)


def print_summary(turns: list[Turn]) -> None:
    """Printed when a session ends. The Input column is the point of this lesson:
    it grows every turn because every turn sends the whole history again."""
    if not turns:
        return

    print()
    print("Session summary")
    print("  Turn   Counted    Input   Output        Cost")
    for number, turn in enumerate(turns, start=1):
        cost = f"${turn.cost:.6f}"
        print(f"  {number:>4}  {turn.counted:>8}  {turn.input:>7}  {turn.output:>7}  {cost:>10}")

    last = turns[-1]
    print(
        f"  Total input {sum(t.input for t in turns)} tokens, output {sum(t.output for t in turns)}, "
        f"cost ${sum(t.cost for t in turns):.6f}"
    )
    print(
        f"  The last request held {last.input} of {settings.CONTEXT_WINDOW:,} tokens the model can hold "
        f"({100 * last.input / settings.CONTEXT_WINDOW:.2f}%)."
    )


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")

    # The Python SDK can't send a request with a missing or padded key, so check first.
    if key_help.unusable():
        return key_help.explain()

    # Reads the ANTHROPIC_API_KEY environment variable. Never put the key in code.
    client = anthropic.Anthropic()

    # "python chat.py --no-system" chats without the helpdesk rules.
    use_system = "--no-system" not in sys.argv[1:]
    options = {"system": settings.SYSTEM_PROMPT} if use_system else {}

    # The conversation lives here, in our program. Claude keeps nothing between calls.
    history: list[dict] = []
    turns: list[Turn] = []

    print("Helpdesk chat (system prompt on)." if use_system else "Chat with no system prompt.")
    print("/reset starts a new session. /quit leaves.")

    while True:
        try:
            line = input("\nyou> ").strip()
        except EOFError:
            break
        if line == "/quit":
            break
        if not line:
            continue

        if line == "/reset":
            # A session ends here. Drop the history and Claude knows nothing about it.
            print_summary(turns)
            history.clear()
            turns.clear()
            print("\nNew session. Claude has no idea what we said before.")
            continue

        history.append({"role": "user", "content": line})

        try:
            # Count first: free, and it tells us what we are about to send.
            counted = client.messages.count_tokens(
                model=settings.MODEL, messages=history, **options
            ).input_tokens
            if counted > settings.SESSION_TOKEN_BUDGET:
                history.pop()
                print(f"\nThis conversation is already {counted} tokens and the budget is {settings.SESSION_TOKEN_BUDGET}.")
                print("Nothing was sent. Type /reset to start a new session.")
                continue

            response = client.messages.create(
                model=settings.MODEL,
                max_tokens=4096,  # a ceiling on the reply, thinking included
                messages=history,
                **options,
            )
        except anthropic.AuthenticationError:  # 401: a wrong or expired key
            return key_help.explain()
        except (anthropic.APIStatusError, anthropic.APIConnectionError) as error:
            # Lesson 4 handles errors properly. For now: keep the session alive.
            history.pop()
            print(f"\nThe request failed: {error}")
            print("Your last message was not kept. Try again.")
            continue

        usage = response.usage
        turn = Turn(counted, usage.input_tokens, usage.output_tokens)
        turns.append(turn)

        answer = text_of(response)

        if not response.content:
            # An empty reply can't go back into the history, so forget this message too.
            history.pop()
            print(f"\nClaude sent nothing back (stop reason: {response.stop_reason}). Your message was not kept.")
        else:
            # Keep every block exactly as it came, thinking blocks included.
            # Keeping only the text is the classic mistake.
            history.append({"role": "assistant", "content": response.content})
            print(f"\nclaude> {answer or '(no text came back)'}")

        if response.stop_reason == "max_tokens":
            print("\nNote: the reply was cut off at the max_tokens limit.")
        elif response.stop_reason == "refusal":
            print("\nNote: Claude declined this request.")

        print()
        print(
            f"  [turn {len(turns)}] counted {turn.counted} before sending | "
            f"billed {turn.input} in, {turn.output} out | turn ${turn.cost:.6f} | "
            f"session ${sum(t.cost for t in turns):.6f} | stop: {response.stop_reason}"
        )

    print_summary(turns)
    return 0


if __name__ == "__main__":
    sys.exit(main())
