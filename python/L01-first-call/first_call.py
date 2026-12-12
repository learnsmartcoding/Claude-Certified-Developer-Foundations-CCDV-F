"""Lesson 1: one request to Claude, and how to read what comes back."""

import sys

import anthropic

import key_help
import settings
from reply import text_of

sys.stdout.reconfigure(encoding="utf-8")

# The Python SDK can't send a request with a missing or padded key, so check first.
if key_help.unusable():
    sys.exit(key_help.explain())

# Reads the ANTHROPIC_API_KEY environment variable. Never put the key in code.
client = anthropic.Anthropic()

try:
    response = client.messages.create(
        model=settings.MODEL,
        max_tokens=4096,  # a ceiling on the reply, thinking included
        messages=[
            {
                "role": "user",
                "content": "My app gets 'connection refused' when it calls localhost. "
                "Give me three things to check, one line each.",
            }
        ],
    )
except anthropic.AuthenticationError:  # 401: a wrong or expired key
    sys.exit(key_help.explain())

usage = response.usage

print(text_of(response) or "(no text came back)")

if response.stop_reason == "max_tokens":
    print("\nNote: the reply was cut off at the max_tokens limit.")
elif response.stop_reason == "refusal":
    print("\nNote: Claude declined this request.")

print()
print(f"Stop reason : {response.stop_reason}")
print(f"Tokens      : {usage.input_tokens} in, {usage.output_tokens} out")
print(f"Cost        : ${settings.cost(usage.input_tokens, usage.output_tokens):.6f}")
