# Misato
AdultSpaceAdventure

## C# lint

With the Unity project open at least once to generate `Assembly-CSharp.csproj`, run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\lint.ps1
```

The check requires the .NET SDK and checks formatting and analyzer diagnostics for C# scripts under `Assets/Script`.
