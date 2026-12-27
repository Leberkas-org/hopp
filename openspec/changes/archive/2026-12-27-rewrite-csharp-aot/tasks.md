# Tasks

## 1. Feasibility

- [x] 1.1 Read the Nova status while switching the headset on and off with SteelSeries GG running; verify that offline and online are reported and note the delay in design.md
- [x] 1.2 Read the Nova status while charging by cable, both on and off; record the state bytes in design.md
- [x] 1.3 Publish a small AOT program with an Akka actor, an Avalonia window and the audio device list; verify it runs and the publish shows no unexplained AOT warnings
- [x] 1.4 Decide between Akka and channels from 1.3 and record it in design.md

## 2. Project setup

- [x] 2.1 Create solution, app and test project for .NET 10 with pinned package versions; verify build and an empty test run succeed

## 3. Headset status

- [x] 3.1 Implement the shared state model and both protocol parsers; verify with unit tests on recorded reports, including unrelated reports
- [x] 3.2 Implement device lookup and HID read/write; verify the Nova station is found and answers
- [x] 3.3 Implement the station actor with polling, silence timeout and retry; verify with tests using a fake device
- [ ] 3.4 Implement `--once`; verify the exit codes with the Nova on, off and unplugged

## 4. Audio switching

- [x] 4.1 Implement listing and setting output devices with generated COM; verify the published AOT build switches the default for all roles
- [x] 4.2 Implement switching on state change with retries; verify with tests for manual choice, unknown in between and missing device

- [x] 4.3 Switch the call device separately; verify with tests for own device, same as sound and a missing call device

## 5. Settings and lifecycle

- [x] 5.1 Implement the settings file; verify with tests for missing and unreadable files
- [x] 5.2 Implement single instance, `--stop` and log file; verify a second start, stopping and a locked log file
- [x] 5.3 Implement choosing outputs, opened by a second start; verify a new choice applies at the next switch

## 6. Battery display

- [ ] 6.1 Draw the battery level as a notification area icon with number and battery; verify in light and dark theme and at another scaling
- [x] 6.2 Replace the window over the taskbar; verify the icon stays visible
- [x] 6.3 Implement colour menu and low battery colour; verify the colour survives a restart

- [x] 6.4 Rename the program to Hopp with logo and icon; verify exe, autostart task and settings folder
- [x] 6.5 Replace menu and settings window with the flyout; verify opening, call switch and device list
- [ ] 6.6 Verify with the headset off: the icon shows the logo, a click opens the flyout, the point moves, a click elsewhere closes it

## 7. A50 reconnect and setup

- [x] 7.1 Connect the elevated reconnect task to the station actor with the attempt limit; verify the limit with tests
- [x] 7.2 Provide autostart setup and update the README setup steps; verify them as written on this PC

## 8. Integration

- [ ] 8.1 Verify on the Nova PC: on, off, battery, output switching and sign-in start, plus the state while charging a partly empty battery with the headset on and off
- [ ] 8.2 Verify on the A50 PC: dock, undock, battery, output switching and reconnect
- [ ] 8.3 Delete the `backup` folder after 8.1 and 8.2; verify nothing refers to them
