# app-lifecycle Specification

## Purpose

Tells how the program runs in the background, how the user queries and stops it, and what it records.

## Requirements

### Requirement: Single instance
The system SHALL run only one instance per user session.

#### Scenario: Second start
- **WHEN** the user starts the program while it already runs
- **THEN** no second monitor starts

### Requirement: Invisible background start
The system SHALL start at sign-in without a window and without admin rights.

#### Scenario: Sign-in
- **WHEN** the user signs in and the start with Windows is on
- **THEN** the program monitors the headset and no window appears

### Requirement: One-time query
The system SHALL offer `--once`, which prints the state and does not switch the audio output. The exit code SHALL be 0 for not in use, 1 for in use and 2 for unknown.

#### Scenario: Query while in use
- **WHEN** the user runs `--once` while the headset is in use
- **THEN** the exit code is 1 and the audio output does not change

### Requirement: Stop command
The system SHALL offer `--stop`, which stops the program that runs.

#### Scenario: Program runs
- **WHEN** the user runs `--stop`
- **THEN** the program stops and the taskbar icon disappears

### Requirement: Log file
The system SHALL write state changes, audio output switches and errors to a log file with a size limit.

#### Scenario: State change
- **WHEN** the headset state changes
- **THEN** the log contains a line with time, state and battery level

#### Scenario: Log not writable
- **WHEN** a different program locks the log file
- **THEN** the program continues to monitor the headset
