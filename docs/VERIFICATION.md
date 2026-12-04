# Verification — 2026-12-04

Unity 6000.3.14f1 on Windows. Tests and Editor actions were run through MCP for Unity v10.0.0 using its official Python MCP client over loopback HTTP.

## Automated checks

- EditMode: 6 passed, 0 failed. Verified crit boundaries, accumulated sacrifice XP, multi-level XP carry, negative-XP rejection, CSV data and stage-40 linear scaling, and corrupt-primary save backup recovery.
- PlayMode: 5 passed, 0 failed. Verified the actual initial squad defeats authored stage 1, deadline loss and clean battle restart, pointer-click events on UIScreenNavigator roster/play/leave buttons, native desktop mouse availability, and mouse press/release through EventSystem raycasting and InputSystemUIInputModule without invoking button callbacks directly.
- Latest PlayMode job: `a7334b8fd711414fbc528fcb1bc5119b`, total test duration 9.5065 seconds. EditMode passing job: `9706ab2436474796aeb5f98bc70abd47`.
- Unity Console had 0 errors after the passing PlayMode checks and during the subsequent manual preview.

## Runtime and build

- Generated scene, data asset, six screen prefabs and pooled battle prefabs successfully through the Boss Rush Editor menu.
- Entered Play mode through MCP, started a normal battle and observed the victory screen with stage advancement and coin reward.
- Captured and visually inspected live Game view screenshots of Home, battle HUD/units and Victory. The screenshots in Preview are low-resolution Editor captures, not design mockups.
- Windows x64 development player built into `Artifacts/Windows/BossRushIntern.exe`, with data directory and required runtime files alongside it. The build command's MCP reply timed out while Unity was still building; the build continued. Unity produced its Build Report, returned to normal Editor operation, and the resulting executable was launched successfully.
- Standalone process initialized Direct3D, loaded assemblies and initialized Windows input. Its startup log contained no application exception. It used `Artifacts/SmokeSave`, isolated from the user's normal player save.
- Native Computer Use could identify the standalone game window but its capture returned the wrong window. No native mouse clicks were performed from that invalid screenshot. Automated pointer-event UI tests and visual inspection inside Unity passed; physical mouse interaction in the standalone player remains for user playtesting.

## Editor input regression follow-up

The user confirmed the standalone executable worked but the running Editor did not accept interaction. Before restarting, the Editor's InputSystem device report contained no devices and mouse NONE. Active Input Handling had been switched to the new system after that Editor process started. A graceful Editor restart restored both native Keyboard and Mouse as enabled. Scene recovery backups were preserved locally under Assets/_Recovery.

After restart, the five-test PlayMode suite passed. Computer Use raised the actual Unity Editor window, captured Game view, physically clicked ENTER BATTLE, and captured the resulting combat HUD with spawned units and decreasing boss health. This verifies mouse interaction inside the Editor in addition to the automated tests. The Editor was left in Play mode at Home for the user. No executable rebuild was necessary because the user confirmed it was already working.

## Remaining limits

No real Firebase project is configured, so cloud save, login/logout and online conflict handling are unimplemented and untested. All 40 stages have data, but only the first stage's default battle balance was tested automatically. Audio and final visual polish are pending. Embedded package patches require domain reload to remain enabled.
