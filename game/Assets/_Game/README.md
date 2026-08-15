# Shanhai TD P0 bootstrap

This folder is the self-contained P0 game layer. Unity generates the `.meta` files and
the `Boot.unity` scene; neither is maintained by hand.

## Runtime

`BootMarker` applies a 60 FPS target before scene load, shows the build version inside
the device safe area, and records the product, Unity, platform, and frame-rate versions
in the player log.

## Editor entry points

Run Unity 6000.3 with the project path and one of these fully qualified methods:

- `ShanhaiTD.Editor.ProjectBootstrap.ConfigureProject`
- `ShanhaiTD.Editor.ProjectBootstrap.ConfigureAndCreateBootScene`
- `ShanhaiTD.Editor.ProjectBootstrap.BuildAndroidDevelopment`

The Android build entry point is idempotent: it configures the P0 settings, recreates
`Assets/_Game/Scenes/Boot.unity`, then builds only that scene. Launch Unity with
`-buildTarget Android -batchmode -quit` and use `-executeMethod` for the build method.

Successful output for this workspace:

`E:\War_With_Nan\artifacts\android\ShanhaiTD-P0-0.0.1.apk`

The method throws on a wrong active platform, a failed Unity build report, or a missing
output APK, so command-line automation cannot silently report success.
