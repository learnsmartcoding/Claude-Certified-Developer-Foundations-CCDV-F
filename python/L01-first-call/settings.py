"""The one place to change the model. If you change it, change the prices too."""

MODEL = "claude-opus-5-5"

# US dollars per million tokens, checked 2026-12-07.
INPUT_PRICE = 4.00
OUTPUT_PRICE = 20.00


def cost(input_tokens: int, output_tokens: int) -> float:
    return (input_tokens * INPUT_PRICE + output_tokens * OUTPUT_PRICE) / 1_000_000
