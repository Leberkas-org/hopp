# battery-display Specification

## Purpose

Shows the battery level of the headset as an icon in the notification area of the Windows 11 taskbar. As an option, shows it at the left edge of the taskbar. Gives access to the flyout.

## Requirements

### Requirement: Show battery while in use
While the headset is in use and the display is on the right, the system SHALL show the battery level in the notification area. The icon SHALL show a number above a small battery, and the tooltip SHALL show the level in percent.

#### Scenario: Headset in use
- **WHEN** the state is in use with 75 % and the display is on the right
- **THEN** the icon shows "75" above a battery that is three quarters full

#### Scenario: Volume panel open
- **WHEN** the user opens the Windows volume panel
- **THEN** the icon stays visible

### Requirement: Icon without battery level
While the display is on the right, the system SHALL show the Hopp logo in the notification area when the headset is not in use. It SHALL also show the logo when the state is unknown. The logo replaces the battery level.

#### Scenario: Headset turned off
- **WHEN** the state changes to not in use and the display is on the right
- **THEN** the icon shows the logo, and a click on it still opens the flyout

### Requirement: Low battery color
The system SHALL show the battery level in red at 20 % or less, for all chosen colors.

#### Scenario: Low battery
- **WHEN** the battery level decreases to 20 %
- **THEN** the display is red

### Requirement: Color choice
The system SHALL offer the colors black, red, yellow, blue and pink. It SHALL also offer an automatic color that agrees with the taskbar theme. Automatic SHALL be the default.

#### Scenario: Color chosen
- **WHEN** the user chooses a color
- **THEN** the display uses it immediately and after a restart

### Requirement: Optional display at the left edge
The system SHALL let the user choose the side of the battery level. Left is the left edge of the taskbar. Right is the icon in the notification area. Right SHALL be the default.

Left SHALL be available only while the taskbar is centered and its widgets button is off. If not, the Start button or the widgets button is at the left edge. Left SHALL NOT be available with a taskbar at the side of the screen.

While left is not available, the flyout SHALL NOT offer the choice. When the system cannot show the display on the left, it SHALL show the icon in the notification area.

#### Scenario: Right chosen
- **WHEN** the user chooses right
- **THEN** the display at the left edge disappears and the icon in the notification area appears

#### Scenario: Left chosen
- **WHEN** the user chooses left
- **THEN** a headset symbol with the percentage appears at the left edge
- **AND** the icon in the notification area disappears
- **AND** a click on the display opens the flyout

#### Scenario: Left edge taken later
- **WHEN** the display is on the left and the user aligns the taskbar left or turns the widgets on
- **THEN** the icon in the notification area replaces the display
- **AND** the display comes back to the left when the edge is free again

#### Scenario: Left not available
- **WHEN** the user opens the flyout while left is not available
- **THEN** the flyout has no line for the side and no explanation

#### Scenario: Left display fails
- **WHEN** Windows refuses the display on the left
- **THEN** the icon in the notification area stays and Hopp logs the error one time

#### Scenario: Side changed in the flyout
- **WHEN** the user changes the side
- **THEN** the open flyout moves to that side

#### Scenario: Quick settings open
- **WHEN** the user opens or closes the quick settings (sound, network) while the display is on the left
- **THEN** the display stays visible

#### Scenario: Full screen
- **WHEN** a program covers the taskbar in full screen
- **THEN** the display is not visible

### Requirement: Flyout at the click
The system SHALL open the flyout next to the taskbar, with its center at the click. The full flyout SHALL be on the screen. This applies to a taskbar at each edge of the screen and to each scale.

#### Scenario: Click on the display
- **WHEN** the user clicks the icon or the display on the left
- **THEN** the flyout opens directly adjacent to it

#### Scenario: Opened without a click
- **WHEN** the flyout opens because the user started Hopp again
- **THEN** it opens on the side of the battery level
