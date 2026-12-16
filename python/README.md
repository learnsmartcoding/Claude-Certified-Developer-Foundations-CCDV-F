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

If PowerShell won't let you activate the environment, skip that step and type `.\.venv\Scripts\python.exe` instead of `python`.

In VS Code, the Run and Debug dropdown has matching entries, such as `Python L02: chat` and `Python L02: evals`.

- Key: read from the `ANTHROPIC_API_KEY` environment variable.
- Model ID: one setting per lesson, so it can be changed in one place.
- Test prompts: read from `evals/cases/`, not hard-coded.
