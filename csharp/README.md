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

In VS Code, the Run and Debug dropdown has matching entries, such as `C# L02: chat` and `C# L02: evals`.

- Target: .NET 10 (LTS).
- SDK: the official `Anthropic` NuGet package.
- Key: read from the `ANTHROPIC_API_KEY` environment variable.
- Model ID: one setting per project, so it can be changed in one place.
- Test prompts: read from `evals/cases/`, not hard-coded.
