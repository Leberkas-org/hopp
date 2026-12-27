# battery-display Specification

## Purpose

Shows the headset battery level as an icon in the notification area of the Windows 11 taskbar and gives access to the flyout.

## Requirements

### Requirement: Show battery while in use
The system SHALL show the battery level as a number above a small battery in the notification area while the headset is in use, and in percent in its tooltip.

#### Scenario: Headset in use
- **WHEN** the state is in use with 75 %
- **THEN** the icon shows "75" above a battery that is three quarters full

#### Scenario: Volume panel open
- **WHEN** the user opens the Windows volume panel
- **THEN** the icon stays visible

### Requirement: Icon without battery level
The system SHALL show the Hopp logo instead of a battery level while the headset is not in use or its state is unknown.

#### Scenario: Headset switched off
- **WHEN** the state changes to not in use
- **THEN** the icon shows the logo and still opens the flyout when clicked

### Requirement: Low battery colour
The system SHALL show the battery level in red at 20 % or less, regardless of the chosen colour.

#### Scenario: Low battery
- **WHEN** the battery drops to 20 %
- **THEN** the display is red

### Requirement: Colour choice
The system SHALL offer the colours Schwarz, Rot, Gelb, Blau and Pink and an automatic colour that matches the taskbar theme. Automatic SHALL be the default.

#### Scenario: Colour chosen
- **WHEN** the user picks a colour
- **THEN** the display uses it at once and after a restart
