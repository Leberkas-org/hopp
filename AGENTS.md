# Rules for this repository

These rules apply to all people and coding agents that change this repository.

## Commits

- Use [Conventional Commits](https://www.conventionalcommits.org): `type: what changes`. The release automation uses the prefixes to make the version and the changelog.

  | Prefix | For | Version |
  |---|---|---|
  | `feat:` | something new for the user | minor |
  | `fix:` | a bug the user could run into | patch |
  | `feat!:`, `fix!:` | a breaking change | major |
  | `docs:`, `refactor:`, `test:`, `ci:`, `build:`, `chore:` | everything else | none |

- The changelog shows the `feat:` and `fix:` subjects. Write them for users.
- Write only a subject line, with a maximum of 74 characters. Do not add a body or trailers.
- Keep the history of `main` linear: rebase, then fast-forward. Do not make merge commits. Delete branches after you use them.

## Releases

- Do not change versions, tags or `CHANGELOG.md` by hand. The release automation does this.
- Agents must not merge the release pull request. The merge sends the update to all users.

## Language

- Write everything in English: code, comments, test names, scripts, workflows, specs and commits.
- Write English text in [ASD-STE100](https://www.asd-ste100.org) (Simplified Technical English). Use short sentences, the active voice and simple tenses. Give one instruction per sentence. Always use the same word for the same thing. Do not change technical names, such as API or product names.
- Use German only in texts that users see: `src/Hopp/Language.cs` and the German pages in `site`.

## Before committing

Run these commands. CI also runs them for each pull request:

```powershell
dotnet test --project tests/Hopp.Tests
dotnet tool restore
dotnet slopwatch analyze -d . --fail-on warning
./publish.ps1
```

- `publish.ps1` makes the Native AOT build. This build can fail when the tests pass.
- Do not skip tests, suppress warnings or leave catch blocks empty. Do not add new findings to `.slopwatch/baseline.json`.
- Put package versions in `Directory.Packages.props`.

## Specs

- `openspec/specs` describes how Hopp behaves. Plan each change of the behavior as an OpenSpec change. Keep the specs up to date.
- Do not put checks that need a real release or a push in `tasks.md`.

## Documentation

- The README is for users. Change it only when users must do something differently. Use as few words as possible. Put details in code comments or specs.
- Do not use ASCII art. If you need a picture, use an SVG or an HTML page.
