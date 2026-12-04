# Repository Guidelines

## Project Structure & Module Organization
`LangStudio.sln` contains two projects:
- `LangStudio/`: WPF desktop app (`net10.0-windows`) with MVVM-style structure.
- `LangStudioTests/`: MSTest unit tests for models and view models.

Main folders in `LangStudio/`:
- `ViewModel/`: UI behavior and commands (for example `MainViewModel.cs`).
- `Models/`: translation domain objects.
- `Helpers/`: utility code (JSON flattening, converters).
- `Views/`: XAML views and code-behind.
- `Properties/`: app settings and generated designer files.

## Build, Test, and Development Commands
Run from repo root:
- `dotnet restore LangStudio.sln` - restore NuGet packages.
- `dotnet build LangStudio.sln -c Debug` - build app and tests.
- `dotnet test LangStudio.sln` - run all MSTest tests (also used in CI).
- `dotnet run --project LangStudio/LangStudio.csproj` - launch the desktop app locally.

CI workflow (`.github/workflows/dotnet-desktop.yml`) validates test execution and build on Windows for `Debug` and `Release`.

## Coding Style & Naming Conventions
Use standard C# conventions with 4-space indentation and braces on new lines (matching existing files).
- `PascalCase`: types, methods, public properties.
- `camelCase`: private fields and locals.
- Keep MVVM responsibilities separated: UI logic in `ViewModel`, data objects in `Models`, parsing/helpers in `Helpers`.

`LangStudio.csproj` sets `EnforceCodeStyleInBuild=true`; keep warnings clean before opening a PR.

## Testing Guidelines
Testing uses `MSTest` (`Microsoft.NET.Test.Sdk` + `MSTest` package).
- Put tests under `LangStudioTests/` mirroring app namespaces (for example `ViewModel/`, `Models/`).
- Name test methods descriptively, usually `Subject_Should_ExpectedBehavior`.
- Cover translation parsing, incomplete-language detection, and filtering behavior when changing related logic.

Run `dotnet test` before every commit.

## Commit & Pull Request Guidelines
Current history favors short, imperative commit subjects (for example `Update README.md`, `add test`).
- Prefer: `<Verb> <scope>` (example: `Fix filter for incomplete entries`).
- Keep commits focused; avoid mixing refactor and behavior changes.

For pull requests:
- Explain what changed and why.
- Link related issues.
- Include screenshots/GIFs for UI changes (`Views/`, XAML styling).
- Confirm build/test commands executed locally.
