# Shared evals

Both languages run the same cases, so a behavior difference between C# and Python shows up as a failed case.

- `cases/<lesson>.jsonl`: one case per line. Committed.
- `results/`: run outputs. Gitignored.

## Case format (proposed, built from lessons 1 and 2)

```json
{"id": "L01-capital", "turns": ["What is the capital of France? Answer in one word."], "max_tokens": 1024, "checks": [{"type": "stop_reason", "equals": "end_turn"}, {"type": "contains", "value": "Paris"}]}
```

- `turns`: user messages sent in order. The model's replies fill in the turns between them.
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

Add a check type only when a lesson needs one, in both languages.

Every run records model ID, input and output tokens, estimated cost and elapsed time. From L02 it also records input tokens for each turn.

Lesson 5 turns this into a proper golden set with a regression report. Lesson 8 adds an LLM judge calibrated against human labels.
