# Shared evals

Both languages run the same cases, so a behavior difference between C# and Python shows up as a failed case.

- `cases/<lesson>.jsonl`: one case per line. Committed.
- `results/`: run outputs. Gitignored.

## Case format (proposed, built from lesson 1)

```json
{"id": "L01-capital", "turns": ["What is the capital of France? Answer in one word."], "max_tokens": 1024, "checks": [{"type": "stop_reason", "equals": "end_turn"}, {"type": "contains", "value": "Paris"}]}
```

- `turns`: user messages sent in order. The model's replies fill in the turns between them.
- `system`: optional system prompt.
- `checks`: run against the last reply. Start with `stop_reason`, `contains` and `not_contains`; add types only when a lesson needs one.

Every run records model ID, input and output tokens, estimated cost and elapsed time.

Lesson 5 turns this into a proper golden set with a regression report. Lesson 8 adds an LLM judge calibrated against human labels.
