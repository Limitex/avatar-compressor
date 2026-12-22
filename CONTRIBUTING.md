# Contributing

Thank you for your interest in contributing to Avatar Compressor!
(Issues and Pull Requests in Japanese are also welcome!)

## Requirements

- Unity 2022.3.22f1, the version VRChat specifies

## Architecture

### Project Structure

```text
Runtime/
├── Components/          # User-facing MonoBehaviours
├── Models/              # Runtime data models
└── Presets/             # Built-in custom preset assets

Editor/
├── <Feature>/
│   ├── Plugin/          # NDMF integration
│   ├── Core/            # Processing logic
│   ├── Analysis/        # Analysis algorithms
│   ├── Resize/          # Texture resizing
│   ├── Integrations/    # Bridges to optional shader packages
│   └── UI/              # Inspector components
└── Common/              # Shared utilities
```

### Namespaces

| Namespace                                           | Usage                       |
| --------------------------------------------------- | --------------------------- |
| `dev.limitex.avatar.compressor`                     | Runtime components & models |
| `dev.limitex.avatar.compressor.editor`              | Common editor base classes  |
| `dev.limitex.avatar.compressor.editor.ui`           | Common editor UI utilities  |
| `dev.limitex.avatar.compressor.editor.<feature>`    | Feature editor classes      |
| `dev.limitex.avatar.compressor.editor.<feature>.ui` | Feature UI components       |
| `dev.limitex.avatar.compressor.tests`               | Test classes                |

Example: For the `texture` feature, namespaces are `dev.limitex.avatar.compressor.editor.texture`, `dev.limitex.avatar.compressor.editor.texture.ui`, etc.

## Coding Style

- Use PascalCase for types, members, and constants, `_camelCase` for private fields, and camelCase for parameters and local variables.
- Write comments that explain why the code does something or point out a pitfall. Skip comments that only repeat what the code says.
- Use interfaces for testability.

### Code Formatting

This project uses [CSharpier](https://csharpier.com/) for code formatting. Format your code before committing:

```bash
dotnet csharpier format .
```

Pull requests are checked with `dotnet csharpier check .`.

## Key Conventions

- Call `ObjectRegistry.RegisterReplacedObject()` whenever you replace an asset, so NDMF can track it.
- Declare the extension contexts a pass needs with `WithRequiredExtensions` (e.g., `AnimatorServicesContext`).

## Localization

Editor UI strings live in `Editor/Common/Localization/`. Edit source text in `en-US.po` and translations in each locale's `.po` file (e.g., `ja-JP.po`).

- Draw UI strings through `AvatarCompressorLocalization` and the shared localized UI controls.
- Keys use the form `Scope:kind:name`, with `:tooltip` appended for tooltips. Keep a key unchanged unless its meaning changes.
- Keep placeholders such as `{0}` in translations, and leave an entry empty if it is not translated.
- To add a locale, add a `.po` file named after it (e.g., `zh-Hans.po`) together with its `.meta`. The locale comes from the file name, and the `Language` header does not change it.

## Running Tests

Window > General > Test Runner > EditMode > Run All

Tests are located in `Tests/Editor/`. All tests must pass before a pull request is merged.

## Commit Messages

Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/) and use the form `type: description`.

| Type       | Usage                    |
| ---------- | ------------------------ |
| `feat`     | New feature              |
| `fix`      | Bug fix                  |
| `refactor` | Code refactoring         |
| `test`     | Adding or updating tests |
| `docs`     | Documentation changes    |
| `chore`    | Maintenance tasks        |

Examples:

- `feat: add perceptual complexity strategy`
- `fix: preserve alpha channel in BC7 compression`

## Pull Requests

1. Fork the repository and create a feature branch
2. Make your changes
3. Run `dotnet csharpier format .` to format the code
4. Add tests for new functionality
5. Add an entry to `CHANGELOG.md` under `[Unreleased]`, following the [Keep a Changelog](https://keepachangelog.com/) format
6. Open the pull request

Pull requests that only change files under `Editor/Common/Localization/` do not need a CHANGELOG entry.
