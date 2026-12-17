# Shared evals

Both languages run the same cases, so a behavior difference between C# and Python shows up as a failed case.

- `cases/<lesson>.jsonl`: one case per line. Committed.
- `results/`: run outputs. Gitignored.

## Case format (proposed, built from lessons 1 to 4)

```json
{"id": "L01-capital", "turns": ["What is the capital of France? Answer in one word."], "max_tokens": 1024, "checks": [{"type": "stop_reason", "equals": "end_turn"}, {"type": "contains", "value": "Paris"}]}
```

- `turns`: user messages sent in order. The model's replies fill in the turns between them.
- `prompt`: lesson 3 uses one user message instead of `turns`, and its system prompt comes from the program.
- `system`: optional system prompt. Lesson 2's cases carry a copy of the helpdesk prompt (`Settings.SystemPrompt` in C#, `SYSTEM_PROMPT` in Python). Lesson 6 moves prompts into versioned files so there is one copy.
- `max_tokens`: the output limit for each turn. Thinking counts toward it.
- `checks`: all must pass. Most run against the last reply.

| Check | Passes when | Added in |
|---|---|---|
| `stop_reason` (`equals`) | the last reply stopped for that reason | L01 |
| `contains` (`value`) | the last reply has the text, ignoring case | L01 |
| `not_contains` (`value`) | the last reply does not | L01 |
| `max_words` (`value`) | the last reply has at most that many words | L02 |
| `input_tokens_grow` | input tokens rise on every turn (needs two or more turns) | L02 |
| `flagged_truncated` (`equals`) | the program did (or did not) see that the reply was cut off | L03 |
| `min_words` (`value`) | the reply has at least that many words | L03 |

Add a check type only when a lesson needs one, in both languages.

Every run records model ID, input and output tokens, estimated cost and elapsed time. From L02 it also records input tokens for each turn. From L03 it records the time to first text, and `-- eval --naive` (Python: `run_evals.py --naive`) writes a separate results file for the buggy reader.

### Lesson 4: fault-injection cases

L04's cases do not call the real API. Each one plays a script against a pretend API on your own machine (`FaultServer.cs`, `fault_server.py`), so a run costs nothing and gives the same result every time. A case has a `prompt`, `max_tokens`, a `script` and `checks`, and optionally `client` settings (`max_retries`, `timeout_seconds`).

The `script` is a list of steps, one for each request the program makes. When the list runs out, the last step repeats. A step has these fields (all optional): `status`, `delay` (seconds), `drop` (hang up), `headers`, `error_type`, `message`, `error_code`, `text`, `stop_reason`, `category`, `fail_after_pieces`, `fail_type`. Both fault servers document them at the top of the file. L04 results record the outcome, the number of attempts, the models tried and the cost of the attempts that were billed (not model tokens, which are made-up numbers here).

| Check | Passes when | Added in |
|---|---|---|
| `outcome` (`equals`) | the program ended as expected: `success`, `refused`, or what went wrong (`bad_request`, `auth`, `billing`, `permission`, `not_found`, `too_large`, `rate_limited`, `spend_cap`, `overloaded`, `server_error`, `timeout`, `connection`) | L04 |
| `attempts` (`equals`) | the pretend API received exactly that many requests, SDK retries included | L04 |
| `max_attempts` (`value`) | it received at most that many | L04 |
| `min_seconds` (`value`) | the whole call took at least that long (proves a `retry-after` wait) | L04 |
| `answered_by` (`equals`) | that model wrote the reply that was kept | L04 |
| `contains` / `not_contains` (`value`) | what the user saw (reply, notices and explanation) has, or lacks, the text | L04 (L01 for the reply) |

Lesson 5 turns this into a proper golden set with a regression report. Lesson 8 adds an LLM judge calibrated against human labels.
