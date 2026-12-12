# C#

One console project per lesson, named like its Python twin: `csharp/L01-first-call/` and `python/L01-first-call/`.

Run a lesson from this folder. The first command runs the lesson's own question. The second runs the shared test cases in `evals/cases/`.

```powershell
dotnet run --project L01-first-call
```

```powershell
dotnet run --project L01-first-call -- eval
```

In VS Code, the Run and Debug dropdown has matching entries, such as `C# L01: evals`.

- Target: .NET 10 (LTS).
- SDK: the official `Anthropic` NuGet package.
- Key: read from the `ANTHROPIC_API_KEY` environment variable.
- Model ID: one setting per project, so it can be changed in one place.
- Test prompts: read from `evals/cases/`, not hard-coded.
