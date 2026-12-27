# Design

## Context

See proposal.md for motivation. There are about 40 texts, written directly in the code. The program is built with `InvariantGlobalization`, so .NET does not know the Windows language. The page's demo (`site/demo.js`) already has English wording for the flyout.

## Goals / Non-Goals

**Goals:**
- Both wordings next to each other in the code, so neither is forgotten when a text changes.

**Non-Goals:**
- More languages, a language setting, switching while running.
- The texts of the installer, which come from Velopack.
- The PowerShell script for the A50 reconnect task.

## Decisions

**Two texts at the place of use.** A small static class offers `Language.Text("Nicht umschalten", "Do not switch")`. Alternatives: resource files need culture data and satellite assemblies and are awkward with Native AOT. A central table separates texts from the code that fills them in, which is not worth it for two languages.

**Ask Windows for the language.** `GetUserDefaultUILanguage` returns the display language, and its primary part tells German from the rest. It is read once at start. Turning culture data on instead would change number formats elsewhere and make the program larger.

**The log follows the language too.** Unknown states carry a reason that is both shown in the flyout and logged. A log in a fixed language would need every reason twice.

**Colours keep their German names as stored values.** `BatteryStyle` gets a display name beside the stored one. This way existing settings need no conversion.

**English wording as on the page.** The flyout uses the words from `site/demo.js`, so page and program match.

## Risks / Trade-offs

- [A text is missed and stays German] → a check on the English flyout and a search for the remaining German texts in the code.
- [English texts are longer than German ones] → checked with a screenshot of the flyout in both languages.
