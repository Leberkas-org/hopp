# installation Specification

## Purpose

Tells how the user installs and removes Hopp, and how an installable version becomes public.

## Requirements

### Requirement: Install without admin rights
The system SHALL provide an installer that installs Hopp for the current user without admin rights. The installer SHALL NOT need other software.

#### Scenario: Fresh PC
- **WHEN** a user without admin rights runs the installer on a Windows 11 PC without .NET
- **THEN** Hopp is on the PC and runs, and the user can start it from the start menu

### Requirement: Show itself after installation
The system SHALL open the flyout one time after the installation.

#### Scenario: Installer finished
- **WHEN** the installer starts Hopp for the first time
- **THEN** the flyout is open and the user can choose the audio outputs

### Requirement: Keep existing settings
An installation, an update or a removal of Hopp SHALL NOT change the stored settings.

#### Scenario: Self-built copy used before
- **WHEN** the user installs Hopp on a PC that has stored settings from a self-built copy
- **THEN** the installed copy uses these settings

#### Scenario: Installed again
- **WHEN** the user uninstalls Hopp and installs it again
- **THEN** the earlier audio outputs and color apply

### Requirement: Uninstall
The user SHALL be able to remove the system, and its start with Windows, through the Windows app settings.

#### Scenario: Uninstalled
- **WHEN** the user uninstalls Hopp
- **THEN** the program stops, its program files are gone and Windows does not start it at sign-in

### Requirement: Publish a version by release pull request
A merge of the release pull request SHALL publish a release with an installer that has the version of the pull request.

#### Scenario: Release pull request merged
- **WHEN** a maintainer merges the release pull request for version 1.2.0 and all tests pass
- **THEN** a public release `v1.2.0` offers an installer for version 1.2.0

#### Scenario: Tests fail
- **WHEN** a maintainer merges the release pull request and a test fails
- **THEN** no release becomes public
