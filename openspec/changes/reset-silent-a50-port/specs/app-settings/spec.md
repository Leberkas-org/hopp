# app-settings

## ADDED Requirements

### Requirement: Reconnect a silent A50
When an A50 station is connected, the flyout SHALL offer a switch to reset the USB port of a silent station. The switch SHALL be off until the user turns it on. A change SHALL need admin rights, and Windows asks the user for them.

#### Scenario: Turned on
- **WHEN** the user turns the switch on and agrees to the question of Windows
- **THEN** the switch is on and Windows does not ask again during an outage

#### Scenario: Refused
- **WHEN** the user turns the switch on and refuses the question of Windows
- **THEN** the switch is off and the log contains the reason

#### Scenario: No A50 station
- **WHEN** no A50 station is connected and the reset is off
- **THEN** the flyout does not show the switch
