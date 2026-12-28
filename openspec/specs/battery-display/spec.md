# battery-display Specification

## Purpose

Shows the headset battery level as an icon in the notification area of the Windows 11 taskbar, or optionally at its left edge, and gives access to the flyout.

## Requirements

### Requirement: Show battery while in use
The system SHALL show the battery level as a number above a small battery in the notification area while the headset is in use and the display is on the right, and in percent in its tooltip.

#### Scenario: Headset in use
- **WHEN** the state is in use with 75 % and the display is on the right
- **THEN** the icon shows "75" above a battery that is three quarters full

#### Scenario: Volume panel open
- **WHEN** the user opens the Windows volume panel
- **THEN** the icon stays visible

### Requirement: Icon without battery level
The system SHALL show the Hopp logo instead of a battery level in the notification area while the display is on the right and the headset is not in use or its state is unknown.

#### Scenario: Headset switched off
- **WHEN** the state changes to not in use and the display is on the right
- **THEN** the icon shows the logo and still opens the flyout when clicked

### Requirement: Low battery colour
The system SHALL show the battery level in red at 20 % or less, regardless of the chosen colour.

#### Scenario: Low battery
- **WHEN** the battery drops to 20 %
- **THEN** the display is red

### Requirement: Colour choice
The system SHALL offer the colours black, red, yellow, blue and pink and an automatic colour that matches the taskbar theme. Automatic SHALL be the default.

#### Scenario: Colour chosen
- **WHEN** the user picks a colour
- **THEN** the display uses it at once and after a restart

### Requirement: Optional display at the left edge
The system SHALL let the user choose between showing the battery level on the left, at the left edge of the taskbar, and on the right, as the icon in the notification area. Right SHALL be the default. Left SHALL be available only while the taskbar is centred and its widgets button is off, because the Start button or the widgets button is there otherwise, and not with a taskbar at the side of the screen. While left is not available, the flyout SHALL NOT offer the choice. Whenever the display cannot be shown on the left, the icon in the notification area SHALL be shown.

#### Scenario: Right chosen
- **WHEN** the user chooses right
- **THEN** the display at the left edge disappears and the icon in the notification area appears

#### Scenario: Left chosen
- **WHEN** the user chooses left
- **THEN** a headset symbol with the percentage appears there, the icon in the notification area disappears, and a click on the display opens the flyout

#### Scenario: Left edge taken later
- **WHEN** the display is on the left and the user aligns the taskbar left or turns the widgets on
- **THEN** the icon in the notification area appears instead, and the display returns to the left once the edge is free again

#### Scenario: Left not available
- **WHEN** the user opens the flyout while left is not available
- **THEN** the flyout has no line for the side and no explanation

#### Scenario: Left display fails
- **WHEN** Windows refuses the display on the left
- **THEN** the icon in the notification area stays and the error is logged once

#### Scenario: Side changed in the flyout
- **WHEN** the user changes the side
- **THEN** the open flyout moves to that side

#### Scenario: Quick settings open
- **WHEN** the user opens or closes the quick settings (sound, network) while the display is on the left
- **THEN** the display stays visible

#### Scenario: Full screen
- **WHEN** a program covers the taskbar in full screen
- **THEN** the display is hidden

### Requirement: Flyout at the click
The system SHALL open the flyout next to the taskbar, centred on the click but completely on the screen, whatever edge of the screen the taskbar is at and whatever the scaling is.

#### Scenario: Click on the display
- **WHEN** the user clicks the icon or the display on the left
- **THEN** the flyout opens directly beside it

#### Scenario: Opened without a click
- **WHEN** the flyout opens because Hopp was started again
- **THEN** it opens on the side of the battery level
