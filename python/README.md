# Python

One folder per lesson, named like its C# twin. Build the C# version first, then port.

Setup from this folder, in PowerShell:

```powershell
py -m venv .venv
```

```powershell
.\.venv\Scripts\Activate.ps1
```

```powershell
pip install -r requirements.txt
```

Then run a lesson from this folder. Every lesson also has a `run_evals.py` that runs the shared test cases in `evals/cases/`, like `dotnet run -- eval` in C#.

**L01: first call**

```powershell
python L01-first-call\first_call.py
```

```powershell
python L01-first-call\run_evals.py
```

**L02: conversations.** An interactive chat: type at the `you>` prompt, `/reset` starts a new session, `/quit` leaves.

```powershell
python L02-conversations\chat.py
```

The same chat without the helpdesk rules (the system prompt):

```powershell
python L02-conversations\chat.py --no-system
```

```powershell
python L02-conversations\run_evals.py
```

**L03: streaming.** An interactive chat that types as the reply arrives. `/quit` leaves.

```powershell
python L03-streaming\chat.py
```

The buggy reader that stops at the first block, to see what goes wrong:

```powershell
python L03-streaming\chat.py --naive
```

See every event in order, cut a reply short, or break the stream on purpose:

```powershell
python L03-streaming\chat.py --events
```

```powershell
python L03-streaming\chat.py --max-tokens 300
```

```powershell
python L03-streaming\chat.py --drop-after 5
```

The test cases, with the fixed reader and with the buggy one (which should fail):

```powershell
python L03-streaming\run_evals.py
```

```powershell
python L03-streaming\run_evals.py --naive
```

**L04: errors, retries and fallbacks.** The L03 chat, now ready for failures. Run it against the real API like any other lesson:

```powershell
python L04-errors-retries\chat.py
```

Chat with a pretend API on your own machine that fails on purpose, so you can watch the retries (nothing is billed, and your key is not used). `--fault` takes the name of a case in `evals/cases/L04.jsonl` without the `L04-` prefix; running it with a wrong name lists them all:

```powershell
python L04-errors-retries\chat.py --fault overloaded-recovers
```

```powershell
python L04-errors-retries\chat.py --fault refusal-falls-back
```

Turn the SDK's retries off, or see the careless handling (retry everything, three times, on top of the SDK):

```powershell
python L04-errors-retries\chat.py --fault always-overloaded --max-retries 0
```

```powershell
python L04-errors-retries\chat.py --fault always-overloaded --naive
```

Break a request on purpose against the real API and read the error (`model`, `tokens`, `key` or `prefill`):

```powershell
python L04-errors-retries\chat.py --break model
```

The test cases run against the same pretend API, so they cost nothing. Add `--naive` to watch the careless version fail:

```powershell
python L04-errors-retries\run_evals.py
```

```powershell
python L04-errors-retries\run_evals.py --naive
```

If PowerShell won't let you activate the environment, skip that step and type `.\.venv\Scripts\python.exe` instead of `python`.

In VS Code, the Run and Debug dropdown has matching entries, such as `Python L03: chat`, `Python L04: chat with the fault server (pick a script)` and `Python L04: evals`.

- Key: read from the `ANTHROPIC_API_KEY` environment variable.
- Model ID: one setting per lesson, so it can be changed in one place.
- Test prompts: read from `evals/cases/`, not hard-coded.
