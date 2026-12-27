# Spec Delta

## ADDED Requirements

### Requirement: Start with Windows
The flyout SHALL offer a switch for starting Hopp at sign-in. It SHALL be off until the user turns it on, and work without admin rights.

#### Scenario: Turned on
- **WHEN** the user turns the switch on and signs in again
- **THEN** Hopp runs and no window appears

#### Scenario: Turned off
- **WHEN** the user turns the switch off and signs in again
- **THEN** Hopp is not running

#### Scenario: Earlier scheduled task
- **WHEN** the scheduled task `Hopp` from an earlier version exists and the user changes the switch
- **THEN** the task is removed and only the switch decides whether Hopp starts

#### Scenario: Change fails
- **WHEN** the setting cannot be changed in Windows
- **THEN** the switch shows the actual state and the log contains the reason
