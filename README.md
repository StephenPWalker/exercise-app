# Muscle Focus — Workout Builder

A cross-platform desktop app (C# / .NET 8 / [Avalonia](https://avaloniaui.net)) that builds a workout for the muscles you want to train.

1. **Pick muscles** by clicking them on the front/back body diagram (or use the quick presets).
2. **Tell it your setup**: goal (hypertrophy, strength, endurance), experience level, session length and the equipment you own.
3. **Get a routine**: warm-up, exercises with sets/reps/rest and form cues, a cool-down, and progression notes. Use *Copy* to paste it anywhere, or *Export* to save it as text, Markdown, HTML or JSON, or open a print-friendly page to save as PDF.

## Plans, swapping and history

- **Training days**: tick the weekdays you train. With more than one, your muscles are split into themed groups (push / pull / legs / core) that rotate through those weekdays, and each session is labelled with its weekday. Repeated groups get different exercises, and a single muscle is capped at 3 sessions a week (spread across your chosen days). If your chosen days put the same muscles back-to-back, the plan says so.
- **Whole body**: a preset that selects every muscle and, if you only had one day chosen, switches to Mon/Wed/Fri so it isn't crammed into one session.
- **Injuries tab**: mark muscles on the body diagram (or use the Arms / Shoulders / Back / Legs presets). Marked muscles are never trained, and any exercise that uses them, even as a helper, is left out of routines, swaps and re-rolls. This is deliberately cautious: marking Triceps also removes most pressing exercises. The plan tells you when a muscle couldn't be covered because of it. Injuries are remembered between launches and saved with plans.
- **Rest-day awareness**: the app warns when muscles you've picked (or a session on screen) were trained today or yesterday, using your logged history.
- **Swap**: replace any exercise with a different one for the same muscles that fits your equipment and level.
- **Keep + Re-roll**: tick *Keep* on exercises you like, then *Re-roll* rebuilds the rest of that session around them.
- **Save…**: store a plan (including swaps and kept exercises) under a name; reopen or delete it from the *Saved* tab. Saving under an existing name updates it.
- **Mark as done**: log a session. The *Progress* tab shows a month calendar: days you trained are filled in (with a count if you trained twice), upcoming sessions from your plan are marked, and clicking any date shows what you did that day. It also shows when each muscle was last trained.
- Saved plans and history live in `library.json` next to `settings.json` in your user config folder (`%APPDATA%\MuscleFocus` on Windows, `~/.config/MuscleFocus` on Linux).

## Accessibility

- **Text size**: A− / A+ buttons (or `Ctrl` + `+` / `-`, `Ctrl 0` to reset), 80–200%.
- **Themes**: system, light, dark, plus a **high-contrast** mode (black, white, yellow, heavy outlines) under *Display*.
- **Keyboard and screen readers**: every muscle can also be toggled from the muscle list below the diagram; controls have accessible names. `Ctrl Enter` builds the routine.
- **Not colour-only**: selected muscles get a heavier outline as well as a different colour.
- Preferences and your last-used options are saved to `settings.json` in your user config folder.

## Run

```bash
dotnet run --project src/ExerciseApp.Desktop
```

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download). Runs on Windows and Linux (and macOS).

## Build everything (Windows)

Run `build.bat` in the repo root: it produces `dist\windows\MuscleFocus.exe` and `dist\MuscleFocus.apk` (`build.bat windows`, `build.bat android`, or add `test` to run the tests). The first Android build downloads about 1 GB and accepts the Android SDK licences; see the comments at the top of the script.

## Publish a standalone build

```bash
dotnet publish src/ExerciseApp.Desktop -c Release -r win-x64   --self-contained -o publish/win
dotnet publish src/ExerciseApp.Desktop -c Release -r linux-x64 --self-contained -o publish/linux
```

## Test

```bash
dotnet test
```

## Android

The app is built to run on Android from the same code as the desktop version. The phone layout (bottom tabs: *Body*, *Setup*, *Plan*, with a Front/Back switch so muscles are big enough to tap) is used automatically whenever the window or screen is narrower than 900 units. You can see it on the desktop by making the window narrow.

> **Status:** the Android project builds and packages into a signed, installable APK (checked with .NET 8.0.428, JDK 17, Android SDK platform 34). It has **not yet been run on a device or emulator**.

You need the Android workload, a JDK 17 and the Android SDK. Note that **Ubuntu's packaged `dotnet` does not include the Android workload** (`dotnet workload install android` says "not recognized"); install Microsoft's SDK instead, e.g. with the official [dotnet-install script](https://dot.net/v1/dotnet-install.sh) (`--channel 8.0`), then:

```bash
dotnet workload install android
# Install the Android SDK components (accepts the Android SDK licences) and build the APK:
dotnet build src/ExerciseApp.Android -t:InstallAndroidDependencies -f net8.0-android \
    -p:AndroidSdkDirectory=$HOME/android-sdk -p:JavaSdkDirectory=/path/to/jdk-17 -p:AcceptAndroidSDKLicenses=True
dotnet publish src/ExerciseApp.Android -c Release \
    -p:AndroidSdkDirectory=$HOME/android-sdk -p:JavaSdkDirectory=/path/to/jdk-17
# -> src/ExerciseApp.Android/bin/Release/net8.0-android/publish/com.musclefocus.app-Signed.apk

# install on a phone (USB debugging) or emulator:
adb install -r src/ExerciseApp.Android/bin/Release/net8.0-android/publish/com.musclefocus.app-Signed.apk
```

The Release APK is signed with a debug key, which is fine for testing but not for the Play Store.

The Android project is deliberately not in `ExerciseApp.sln`, so `dotnet build` and `dotnet test` keep working on machines without the Android SDK. Printing to a browser (*Print / save as PDF*) is hidden on phones; use *Export* there.

## Layout

| Path | Contents |
| --- | --- |
| `src/ExerciseApp.Core` | UI-free logic: muscle groups, exercise library (120+ exercises), `RoutineGenerator`, plan splitting, saved plans and history, settings |
| `src/ExerciseApp.UI` | Everything visual, shared by every platform: `App`, `MainView` (the whole UI as a hostable view), the desktop and phone layouts, the body-diagram controls, view models, styles |
| `src/ExerciseApp.Desktop` | Windows / Linux / macOS launcher (a window around `MainView`) |
| `src/ExerciseApp.Android` | Android launcher (an activity around `MainView`); not in the solution, see above |
| `tests/ExerciseApp.Tests` | xUnit tests for the library, generator, storage and view models |

To add another platform (iOS, browser), add a small head project that references `ExerciseApp.UI` and starts `App`; no UI code needs to change.

## How routines are built

The generator filters the library to exercises that fit your level and equipment, then repeatedly picks an exercise for the least-covered selected muscle until the time budget is used. Each muscle starts with a compound lift and is finished with isolation work; exercises hitting several chosen muscles are favoured. Compounds are ordered first, core work last. Sets, reps and rest come from your goal and level. Each press of *Build my routine* varies the selection a little.

## Extending

- **More exercises**: add a line to `ExerciseLibrary.Build()`.
- **Diagram shapes**: edit the path data in `Controls/BodyRegions.cs` (left half only; it is mirrored).
