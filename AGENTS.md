# Rules for this repository

They apply to everyone who changes something here, people and coding agents alike.

## Commits

- Use [Conventional Commits](https://www.conventionalcommits.org): `type: what changes`. The version and the changelog are derived from them.

  | Prefix | For | Version |
  |---|---|---|
  | `feat:` | something new for the user | minor |
  | `fix:` | a bug the user could run into | patch |
  | `feat!:`, `fix!:` | a breaking change | major |
  | `docs:`, `refactor:`, `test:`, `ci:`, `build:`, `chore:` | everything else | none |

- `feat:` and `fix:` subjects appear in the changelog, so write them for users.
- Subject line only, 74 characters at most. No body, no trailers.
- Keep the history of `main` linear: rebase, then fast-forward. No merge commits and no leftover branches.

## Releases

- Versions, tags and `CHANGELOG.md` are automated, never change them by hand.
- Agents never merge the release pull request: it ships the update to all users.

## Language

- Everything is in English: code, comments, test names, scripts, workflows, specs and commits.
- Write English text in [ASD-STE100](https://www.asd-ste100.org) (Simplified Technical English): short sentences, active voice, simple tenses, one instruction per sentence, and always the same word for the same thing. Technical names such as API or product names stay as they are.
- German belongs only in texts that users see: `src/Hopp/Language.cs` and the German pages in `site`.

## Before committing

These also run for every pull request:

```powershell
dotnet test --project tests/Hopp.Tests
dotnet tool restore
dotnet slopwatch analyze -d . --fail-on warning
./publish.ps1
```

- `publish.ps1` makes the Native AOT build, which can fail although the tests pass.
- Do not skip tests, suppress warnings or leave catch blocks empty to get through. Do not add new findings to `.slopwatch/baseline.json`.
- Package versions belong in `Directory.Packages.props`.

## Specs

- `openspec/specs` describes how Hopp behaves. Plan changes to the behaviour as an OpenSpec change and keep the specs up to date.
- Checks that need a real release or a push do not belong in `tasks.md`.

## Documentation

- The README is for users. Change it only when something they do changes, in as few words as possible. Details belong in code comments or specs.
- No ASCII art. Use an SVG or an HTML page when something needs a picture.
