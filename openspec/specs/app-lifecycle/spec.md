# app-lifecycle Specification

## Purpose

Covers how the program runs in the background, is queried and stopped, and records what it does.

## Requirements

### Requirement: Single instance
The system SHALL run only once per user session.

#### Scenario: Second start
- **WHEN** the program is started while it is already running
- **THEN** no second monitor is started

### Requirement: Invisible background start
The system SHALL start at sign-in without showing a window and without admin rights.

#### Scenario: Sign-in
- **WHEN** the user signs in with autostart set up
- **THEN** monitoring runs and no window appears

### Requirement: One-time query
The system SHALL offer `--once`, which prints the state without switching the output and exits with 0 for not in use, 1 for in use and 2 for unknown.

#### Scenario: Query while in use
- **WHEN** `--once` is run while the headset is in use
- **THEN** the exit code is 1 and the output device is unchanged

### Requirement: Stop command
The system SHALL offer `--stop`, which ends the running program.

#### Scenario: Program running
- **WHEN** `--stop` is run
- **THEN** the running program ends and the taskbar icon disappears

### Requirement: Log file
The system SHALL log state changes, output switches and errors to a file of limited size.

#### Scenario: State change
- **WHEN** the headset state changes
- **THEN** the log contains a line with time, state and battery level

#### Scenario: Log not writable
- **WHEN** the log file is locked
- **THEN** monitoring continues
