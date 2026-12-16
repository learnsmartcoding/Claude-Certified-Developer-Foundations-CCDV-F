"""The one place to change the model. If you change it, change the prices too."""

MODEL = "claude-opus-5-5"

# US dollars per million tokens, checked 2026-12-07.
INPUT_PRICE = 4.00
OUTPUT_PRICE = 20.00

# The model's context window: the most one request can hold, reply included.
CONTEXT_WINDOW = 1_000_000

# Our own limit, far below the window. Every turn re-sends (and re-bills) the whole
# history, so a real app decides when a session is too long. This one stops at 20,000.
SESSION_TOKEN_BUDGET = 20_000

# The helpdesk assistant's rules. The eval cases in evals/cases/L02.jsonl carry a copy.
SYSTEM_PROMPT = "\n".join(
    [
        "You are the helpdesk assistant for a software team.",
        "Rules:",
        "1. Answer only questions about software development. "
        "For anything else, reply with exactly: I can only help with software questions.",
        "2. Keep every answer under 50 words.",
    ]
)


def cost(input_tokens: int, output_tokens: int) -> float:
    return (input_tokens * INPUT_PRICE + output_tokens * OUTPUT_PRICE) / 1_000_000
