"""A deliberately small checker for the cases in evals/cases/L03.jsonl.

Lesson 5 replaces it with a proper eval runner.
New here: every case is streamed, and we time the first text as well as the whole reply.
Run with --naive to watch the buggy reader fail.
"""

import json
import sys
from pathlib import Path

import anthropic

import key_help
import reply_reader
import settings
import stop_reasons

ROOT = Path(__file__).resolve().parents[2]
CASES = ROOT / "evals" / "cases" / "L03.jsonl"
RESULTS = ROOT / "evals" / "results"


def passes(check: dict, text: str, stop_reason: str, truncated: bool) -> bool:
    match check["type"]:
        case "stop_reason":
            return stop_reason == check["equals"]
        case "flagged_truncated":
            return truncated == check["equals"]
        case "contains":
            return check["value"].lower() in text.lower()
        case "min_words":
            return len(text.split()) >= check["value"]
        case other:
            raise ValueError(f"Unknown check type: {other}")


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    if key_help.unusable():  # the Python SDK can't send with a missing or padded key
        return key_help.explain()
    client = anthropic.Anthropic()
    naive = "--naive" in sys.argv[1:]
    read = reply_reader.read_naive if naive else reply_reader.read
    lines = CASES.read_text(encoding="utf-8").splitlines()
    results = []

    print("Reader: NAIVE (stops at the first block)\n" if naive else "Reader: fixed\n")

    for case in (json.loads(line) for line in lines if line.strip()):
        history = [{"role": "user", "content": case["prompt"]}]
        request = reply_reader.request_for(history, case["max_tokens"])

        try:
            reply = read(client, request, lambda piece: None)
        except anthropic.AuthenticationError:
            return key_help.explain()

        truncated = stop_reasons.is_truncated(reply.stop_reason)
        failed = [c for c in case["checks"] if not passes(c, reply.text, reply.stop_reason, truncated)]

        usage = reply.message.usage if reply.message else None  # the naive reader never gets one
        cost = settings.cost(usage.input_tokens, usage.output_tokens) if usage else None
        first = None if reply.first_text_seconds is None else round(reply.first_text_seconds, 2)
        seconds = round(reply.total_seconds, 2)

        print(
            f"{'FAIL' if failed else 'PASS'}  {case['id']}  stop: {reply.stop_reason or '(none)'}  "
            f"first text {'never' if first is None else f'{first}s'}, done {seconds}s  "
            f"{'cost not read' if cost is None else f'${cost:.6f}'}"
        )
        if reply.failure:
            print(f"      stream failed: {reply.failure}")
        for check in failed:
            print(f"      failed: {json.dumps(check)}")

        results.append(
            {
                "id": case["id"],
                "model": settings.MODEL,
                "reader": "naive" if naive else "fixed",
                "passed": not failed,
                "stop_reason": reply.stop_reason,
                "flagged_truncated": truncated,
                "first_text_seconds": first,
                "seconds": seconds,
                "input_tokens": usage.input_tokens if usage else None,
                "output_tokens": usage.output_tokens if usage else None,
                "cost_usd": None if cost is None else round(cost, 6),
            }
        )

    RESULTS.mkdir(parents=True, exist_ok=True)
    results_file = RESULTS / ("L03-python-naive.jsonl" if naive else "L03-python.jsonl")
    results_file.write_text("".join(json.dumps(r) + "\n" for r in results), encoding="utf-8")

    passed = sum(r["passed"] for r in results)
    if naive:
        print(f"\n{passed}/{len(results)} passed. The calls were billed, but this reader never reads the usage.")
    else:
        total_cost = sum(r["cost_usd"] or 0 for r in results)
        print(f"\n{passed}/{len(results)} passed, total cost ${total_cost:.6f}")
    return 0 if passed == len(results) else 1


if __name__ == "__main__":
    sys.exit(main())
