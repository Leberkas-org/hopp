# Tasks

## 1. Connection

- [x] 1.1 Add the second write route with `HidD_SetOutputReport` to `IStation` and `HidStation`, with time limit and Windows error code; verify with a temporary call against the connected Nova station that it returns without blocking and a wrong report length gives an error code
- [x] 1.2 Make the device path available on `IStation` and extend `FakeStation` with failing requests, silence and answers only over the second route; verify the existing tests still pass

## 2. Recovery

- [x] 2.1 Keep the outage apart from the connection in `StationActor` and run the steps reopen, other route, ask the user; verify with actor tests for the order, an answer after each step, a second outage starting at the first step, and no steps for the Nova
- [x] 2.2 Continue the outage when requests fail or time out; verify with a test that a station whose requests always fail still gets to the request to the user
- [x] 2.3 End the outage when the station is not found and start afresh when it returns; verify with a test for unplugging and replugging after the last step
- [x] 2.4 Restart the silence clock after a gap between polls; verify with a test that a pause starts no outage and is logged

## 3. Log

- [x] 3.1 Log the start of an outage with all values from the spec, each step with its result, and the end with length and last step; verify with tests on the log file for a recovered and an unrecovered outage
- [x] 3.2 Verify with a test that a long outage, also one with failing requests, adds no lines after the last step
- [x] 3.3 Verify the new texts in German and English in the style of `LanguageTests`

## 4. Clean up

- [x] 4.1 Delete `install-reconnect.ps1`, `reconnect-station.ps1` and `StationReset.cs` with its use in `App.cs`, and rename `CanReconnect`; verify nothing refers to them except `backup/` and the archive
- [x] 4.2 Verify the request to the user fits the flyout in both languages and both themes with a screenshot
- [x] 4.3 Verify all tests pass and `publish.ps1` finishes without AOT or trim warnings
