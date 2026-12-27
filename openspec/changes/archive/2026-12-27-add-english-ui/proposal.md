# Proposal

## Why

The project page is available in English and shows an English flyout, but the program itself only speaks German. Both should match before the first release.

## What Changes

- Hopp shows its texts in German on a German Windows and in English on any other.
- This covers the flyout, the tooltip of the taskbar icon, the command line and the log.
- There is no language setting.

## Capabilities

### New Capabilities

- `app-language`: which language the program uses, and where

### Modified Capabilities

None. The other specs name German labels, which stay the same on a German Windows.

## Impact

- Code: a small new class for the language, and every place in `src/Hopp` that shows or logs a text.
- Stored settings stay valid.
- No new dependency.
