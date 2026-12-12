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

Then run a lesson from this folder. Swap `L01-first-call` for the lesson you want. The first command runs the lesson's own question. The second runs the shared test cases in `evals/cases/`, like `dotnet run -- eval` in C#.

```powershell
python L01-first-call\first_call.py
```

```powershell
python L01-first-call\run_evals.py
```

If PowerShell won't let you activate the environment, skip that step and type `.\.venv\Scripts\python.exe` instead of `python`.

In VS Code, the Run and Debug dropdown has matching entries, such as `Python L01: evals`.

- Key: read from the `ANTHROPIC_API_KEY` environment variable.
- Model ID: one setting per lesson, so it can be changed in one place.
- Test prompts: read from `evals/cases/`, not hard-coded.
