# C#

One console project per lesson, named like its Python twin: `csharp/L01-first-call/` and `python/L01-first-call/`.

Run a lesson from this folder. Each lesson has its own program, and every lesson also runs the shared test cases in `evals/cases/` when you add `-- eval`.

**L01: first call**

```powershell
dotnet run --project L01-first-call
```

```powershell
dotnet run --project L01-first-call -- eval
```

**L02: conversations.** An interactive chat: type at the `you>` prompt, `/reset` starts a new session, `/quit` leaves.

```powershell
dotnet run --project L02-conversations
```

The same chat without the helpdesk rules (the system prompt):

```powershell
dotnet run --project L02-conversations -- --no-system
```

```powershell
dotnet run --project L02-conversations -- eval
```

**L03: streaming.** An interactive chat that types as the reply arrives. `/quit` leaves.

```powershell
dotnet run --project L03-streaming
```

The buggy reader that stops at the first block, to see what goes wrong:

```powershell
dotnet run --project L03-streaming -- --naive
```

See every event in order, cut a reply short, or break the stream on purpose:

```powershell
dotnet run --project L03-streaming -- --events
```

```powershell
dotnet run --project L03-streaming -- --max-tokens 300
```

```powershell
dotnet run --project L03-streaming -- --drop-after 5
```

The test cases, with the fixed reader and with the buggy one (which should fail):

```powershell
dotnet run --project L03-streaming -- eval
```

```powershell
dotnet run --project L03-streaming -- eval --naive
```

**L04: errors, retries and fallbacks.** The L03 chat, now ready for failures. Run it against the real API like any other lesson:

```powershell
dotnet run --project L04-errors-retries
```

Chat with a pretend API on your own machine that fails on purpose, so you can watch the retries (nothing is billed, and your key is not used). `--fault` takes the name of a case in `evals/cases/L04.jsonl` without the `L04-` prefix; running it with a wrong name lists them all:

```powershell
dotnet run --project L04-errors-retries -- --fault overloaded-recovers
```

```powershell
dotnet run --project L04-errors-retries -- --fault refusal-falls-back
```

Turn the SDK's retries off, or see the careless handling (retry everything, three times, on top of the SDK):

```powershell
dotnet run --project L04-errors-retries -- --fault always-overloaded --max-retries 0
```

```powershell
dotnet run --project L04-errors-retries -- --fault always-overloaded --naive
```

Break a request on purpose against the real API and read the error (`model`, `tokens`, `key` or `prefill`):

```powershell
dotnet run --project L04-errors-retries -- --break model
```

The test cases run against the same pretend API, so they cost nothing. Add `--naive` to watch the careless version fail:

```powershell
dotnet run --project L04-errors-retries -- eval
```

```powershell
dotnet run --project L04-errors-retries -- eval --naive
```

In VS Code, the Run and Debug dropdown has matching entries, such as `C# L03: chat`, `C# L04: chat with the fault server (pick a script)` and `C# L04: evals`.

- Target: .NET 10 (LTS).
- SDK: the official `Anthropic` NuGet package.
- Key: read from the `ANTHROPIC_API_KEY` environment variable.
- Model ID: one setting per project, so it can be changed in one place.
- Test prompts: read from `evals/cases/`, not hard-coded.
