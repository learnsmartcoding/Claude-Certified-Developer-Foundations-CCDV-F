"""A deliberately small checker for the cases in evals/cases/L01.jsonl.

Lesson 5 replaces it with a proper eval runner.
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
CASES = ROOT / "evals" / "cases" / "L01.jsonl"
RESULTS = ROOT / "evals" / "results" / "L01-python.jsonl"


def passes(check: dict, text: str, stop_reason: str) -> bool:
    match check["type"]:
        case "stop_reason":
            return stop_reason == check["equals"]
        case "contains":
            return check["value"].lower() in text.lower()
        case "not_contains":
            return check["value"].lower() not in text.lower()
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
        if len(case["turns"]) != 1 or "system" in case:
            raise ValueError(f"{case['id']}: this runner handles one turn and no system prompt.")

        started = time.perf_counter()
        try:
            response = client.messages.create(
                model=settings.MODEL,
                max_tokens=case["max_tokens"],
                messages=[{"role": "user", "content": case["turns"][0]}],
            )
        except anthropic.AuthenticationError:
            return key_help.explain()
        seconds = round(time.perf_counter() - started, 2)

        text = text_of(response)
        failed = [c for c in case["checks"] if not passes(c, text, response.stop_reason)]
        usage = response.usage
        cost = settings.cost(usage.input_tokens, usage.output_tokens)

        print(
            f"{'FAIL' if failed else 'PASS'}  {case['id']}  {response.stop_reason}  "
            f"{usage.input_tokens} in, {usage.output_tokens} out  ${cost:.6f}  {seconds}s"
        )
        for check in failed:
            print(f"      failed: {json.dumps(check)}")

        results.append(
            {
                "id": case["id"],
                "model": settings.MODEL,
                "passed": not failed,
                "stop_reason": response.stop_reason,
                "input_tokens": usage.input_tokens,
                "output_tokens": usage.output_tokens,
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
