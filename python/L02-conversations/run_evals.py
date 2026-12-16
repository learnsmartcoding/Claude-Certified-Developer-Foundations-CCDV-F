"""A deliberately small checker for the cases in evals/cases/L02.jsonl.

Lesson 5 replaces it with a proper eval runner.
Unlike lesson 1, a case can have several turns and a system prompt.
"""

import json
import sys
import time
from pathlib import Path

import anthropic

import key_help
import settings
from reply import text_of

ROOT = Path(__file__).resolve().parents[2]
CASES = ROOT / "evals" / "cases" / "L02.jsonl"
RESULTS = ROOT / "evals" / "results" / "L02-python.jsonl"


def passes(check: dict, text: str, stop_reason: str, input_per_turn: list[int]) -> bool:
    """Every check looks at the last reply, except input_tokens_grow, which looks at every turn."""
    match check["type"]:
        case "stop_reason":
            return stop_reason == check["equals"]
        case "contains":
            return check["value"].lower() in text.lower()
        case "not_contains":
            return check["value"].lower() not in text.lower()
        case "max_words":
            return len(text.split()) <= check["value"]
        case "input_tokens_grow":
            return len(input_per_turn) >= 2 and all(b > a for a, b in zip(input_per_turn, input_per_turn[1:]))
        case other:
            raise ValueError(f"Unknown check type: {other}")


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    if key_help.unusable():  # the Python SDK can't send with a missing or padded key
        return key_help.explain()
    client = anthropic.Anthropic()
    lines = CASES.read_text(encoding="utf-8").splitlines()
    results = []

    for case in (json.loads(line) for line in lines if line.strip()):
        options = {"system": case["system"]} if "system" in case else {}

        # Play the conversation: send each user turn, keep Claude's reply in the history.
        history: list[dict] = []
        input_per_turn: list[int] = []
        output_tokens = 0
        response = None
        started = time.perf_counter()

        for user_turn in case["turns"]:
            history.append({"role": "user", "content": user_turn})
            try:
                response = client.messages.create(
                    model=settings.MODEL,
                    max_tokens=case["max_tokens"],
                    messages=history,
                    **options,
                )
            except anthropic.AuthenticationError:
                return key_help.explain()

            input_per_turn.append(response.usage.input_tokens)
            output_tokens += response.usage.output_tokens
            if not response.content:
                break  # nothing to put in the history, so stop here
            history.append({"role": "assistant", "content": response.content})
        seconds = round(time.perf_counter() - started, 2)

        text = text_of(response) if response else ""
        stop_reason = response.stop_reason if response else ""
        failed = [c for c in case["checks"] if not passes(c, text, stop_reason, input_per_turn)]
        input_tokens = sum(input_per_turn)
        cost = settings.cost(input_tokens, output_tokens)

        print(
            f"{'FAIL' if failed else 'PASS'}  {case['id']}  {stop_reason}  "
            f"input per turn {' > '.join(map(str, input_per_turn))}, {output_tokens} out  ${cost:.6f}  {seconds}s"
        )
        for check in failed:
            print(f"      failed: {json.dumps(check)}")

        results.append(
            {
                "id": case["id"],
                "model": settings.MODEL,
                "passed": not failed,
                "stop_reason": stop_reason,
                "turns": len(input_per_turn),
                "input_tokens_per_turn": input_per_turn,
                "input_tokens": input_tokens,
                "output_tokens": output_tokens,
                "cost_usd": round(cost, 6),
                "seconds": seconds,
            }
        )

    RESULTS.parent.mkdir(parents=True, exist_ok=True)
    RESULTS.write_text("".join(json.dumps(r) + "\n" for r in results), encoding="utf-8")

    passed = sum(r["passed"] for r in results)
    total_cost = sum(r["cost_usd"] for r in results)
    print(f"\n{passed}/{len(results)} passed, total cost ${total_cost:.6f}")
    return 0 if passed == len(results) else 1


if __name__ == "__main__":
    sys.exit(main())
