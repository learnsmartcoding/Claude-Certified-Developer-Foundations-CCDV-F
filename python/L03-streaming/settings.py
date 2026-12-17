"""The one place to change the model. If you change it, change the prices too."""

MODEL = "claude-opus-5-5"

# US dollars per million tokens, checked 2026-12-07.
INPUT_PRICE = 4.00
OUTPUT_PRICE = 20.00

# A ceiling on the reply, thinking included. Run with --max-tokens to lower it.
MAX_TOKENS = 4096

# Lesson 2's helpdesk rules, without the 50-word limit, so there is something to stream.
# The eval cases in evals/cases/L03.jsonl carry a copy.
SYSTEM_PROMPT = "\n".join(
    [
        "You are the helpdesk assistant for a software team.",
        "Rules:",
        "1. Answer only questions about software development. "
        "For anything else, reply with exactly: I can only help with software questions.",
        "2. Explain clearly. Use short numbered steps when someone has to do something.",
    ]
)


def cost(input_tokens: int, output_tokens: int) -> float:
    return (input_tokens * INPUT_PRICE + output_tokens * OUTPUT_PRICE) / 1_000_000
