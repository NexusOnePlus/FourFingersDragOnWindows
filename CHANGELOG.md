# Changelog

All notable changes to this project are documented in this file.
Format: Keep a Changelog. Versioning: Semantic Versioning.

## [Unreleased]

## [2.1.1] - Unreleased

### Fixed
- **Four-finger drag broken in v2.1.0:** `TouchpadHelper.ParseInput` wrongly discarded reports whose HID Contact Count is 0. Hybrid touchpads (e.g. ELAN) send one contact per report sharing the same Scan Time: the first report carries the Contact Count and contact 0, the rest carry Contact Count 0 plus contacts 1..3. Guard removed; the drag engine works again.
- **Four-finger double tap now works on hybrid touchpads:** `TouchpadHelper` exposes the last report's Contact Count and Scan Time; `ContactsManager` reconstructs real frames (one per Scan Time, complete when the reported contact count is reached); `FourFingerDoubleTapDetector` works on those frames plus a silence watchdog (`System.Threading.Timer`) because the touchpad sends no report when all fingers lift.
- Double tap rules: tap = 4-contact run of 20–300 ms with no drag; second tap must start 50 ms–interval after the first ends (default 400 ms); 500 ms cooldown; tap+hold and hold+tap do not trigger.

## [2.1.0] - Unreleased

### Added
- Four-finger double tap sends **Win+Shift+S** (screenshot shortcut; handled by whatever app owns it). New setting `FourFingersDoubleTapScreenshot` (default on) and `FourFingersDoubleTapScreenshotInterval` (default 400 ms) in the Four Fingers tab.
- Detection runs on raw touchpad contact counts: a tap is a short 4-finger interval (<=250 ms) followed by a real release (<=1 contact) with no drag; tap+hold and hold+tap do not trigger; cooldown 500 ms after firing.
- `KeyboardOperations` (SendInput keyboard combo helper) + `FourFingerDoubleTapDetector`.

### Fixed
- `TouchpadHelper.ParseInput`: a 0-contact report now returns an empty array instead of a possible ghost contact.

## [2.0.4] - Unreleased

### Fixed
- Actually copy `ThreeFingersDragOnWindows/Assets` (incl. `Assets/icon.ico`) into the publish payload. v2.0.3 workflow edit silently missed it, so the tray icon was still invisible.

## [2.0.3] - Unreleased

### Fixed
- Tray icon invisible after Scoop/publish install: `Assets/` (including `Assets/icon.ico` used by `ms-appx:///Assets/icon.ico`) was not copied by `dotnet publish`. Workflow now stages `ThreeFingersDragOnWindows/Assets` into the payload.

## [2.0.2] - Unreleased

### Changed
- Release packaging: self-contained (.NET 11 + Windows App SDK runtime bundled); `WindowsAppSDKSelfContained=true`; `dotnet publish --self-contained true`.
- Removed unused `<PublishProfile>`.

## [2.0.1]

### Changed
- Migrate to .NET 11 (net11.0 / net11.0-windows10.0.19041.0); SDK 11.0.100.
- RuntimeIdentifiers win10-* -> win-*; UseRidGraph=true.

### Fixed
- Four-finger: FourFingersDragCursorSpeed / FourFingersDragCursorAcceleration were ignored (three-finger values used); now honored.
- Four-finger acceleration independent of speed (mouseVelocity measured on raw delta before speed/120).
- hasFingersReleased: require contacts to actually change/drop (elapsed>30 && !areContactsIdsCommons); slow frames no longer reset trusted/quarantine or drop delta.
- DistanceManager: contact already trusted no longer re-added to quarantine / duplicated; quarantine not rebuilt each event.

### Added
- Four-finger temporal acceleration (TemporalAccelerator): boost ramps while moving, resets on stop. accel=0 disables. (Not perceptually verified.)
- GitHub Actions release workflow + Scoop manifest.

### Performance
- Fewer per-event allocations; cached Marshal.SizeOf<Input>; HashSet trusted contacts; single timestamps; dx*dx+dy*dy.
