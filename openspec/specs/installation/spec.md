# installation Specification

## Purpose

Covers how Hopp gets onto a PC and off it again, and how an installable version is published.

## Requirements

### Requirement: Install without admin rights
The system SHALL provide an installer that sets up Hopp for the current user without admin rights and without other software being installed first.

#### Scenario: Fresh PC
- **WHEN** a user without admin rights runs the installer on a Windows 11 PC without .NET
- **THEN** Hopp is installed and running, and can be started from the start menu

### Requirement: Show itself after installation
The system SHALL open the flyout once after it has been installed.

#### Scenario: Installer finished
- **WHEN** the installer starts Hopp for the first time
- **THEN** the flyout is open and the outputs can be chosen

### Requirement: Keep existing settings
Installing, updating and uninstalling SHALL leave the stored settings unchanged.

#### Scenario: Self-built copy used before
- **WHEN** Hopp is installed on a PC where a self-built copy has stored settings
- **THEN** the installed copy uses these settings

#### Scenario: Reinstalled
- **WHEN** Hopp is uninstalled and installed again
- **THEN** the earlier outputs and colour apply

### Requirement: Uninstall
The system SHALL be removable through the Windows app settings, including its start with Windows.

#### Scenario: Uninstalled
- **WHEN** the user uninstalls Hopp
- **THEN** the program ends, its program files are gone and Windows no longer starts it at sign-in

### Requirement: Publish a version by release pull request
Merging the release pull request SHALL publish a release with an installer that carries the version of the pull request.

#### Scenario: Release pull request merged
- **WHEN** the release pull request for version 1.2.0 is merged and all tests pass
- **THEN** a public release `v1.2.0` offers an installer for version 1.2.0

#### Scenario: Tests fail
- **WHEN** the release pull request is merged and a test fails
- **THEN** no release is published
