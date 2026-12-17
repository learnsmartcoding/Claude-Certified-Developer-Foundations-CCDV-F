"""What to show when the API key is missing or Claude answers 401, instead of a stack trace.

It describes the key (length only) and never prints the key itself.
"""

import os
from urllib.parse import urlparse


def unusable() -> bool:
    """True if the key is missing or has a space or line break at one end.

    The Python SDK can't send a request in that case, so check before calling it.
    """
    key = os.environ.get("ANTHROPIC_API_KEY", "")
    return not key or key != key.strip()


def explain() -> int:
    """Print what to check and return the exit code."""
    key = os.environ.get("ANTHROPIC_API_KEY", "")
    base_url = os.environ.get("ANTHROPIC_BASE_URL", "")

    if not key:
        print("No API key was found.")
    elif key != key.strip():
        print("The API key has a space or line break at one end.")
    else:
        print("Claude did not accept the API key (401, authentication error).")
    print()

    print(f"ANTHROPIC_API_KEY as this program sees it: {f'{len(key)} characters' if key else 'not set'}")
    if base_url:
        host = urlparse(base_url).hostname or "an address it can't read"
        print(f"ANTHROPIC_BASE_URL is set, so requests go to {host}")

    print()
    print("Check, in this order:")
    print("  1. Does that match the key you saved? If not, this program has an old environment.")
    print("     Quit VS Code completely and open it again. A new terminal is not enough.")
    print("  2. Is the key still active at platform.claude.com/keys/api-keys? It may have expired or been deleted.")
    print("  3. Was the whole key copied, with nothing added?")
    return 1
