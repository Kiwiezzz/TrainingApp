# Training App

**English** | [Español](./README.es.md)

Cross-platform personal workout application built with C# and .NET MAUI for Android and Windows. It lets users structure routines by sets, reps, or timed intervals, run guided workout sessions with configurable rest timers, view animated exercise demos offline, and share routines across devices through QR codes.

## Screenshots

| Welcome | Routines and offline cache | Active workout |
| :---: | :---: | :---: |
| <img src="./assets/screenshots/en/welcome.png" width="250" alt="Welcome screen" /> | <img src="./assets/screenshots/en/home.png" width="250" alt="Home routines screen" /> | <img src="./assets/screenshots/en/workout.png" width="250" alt="Active workout session" /> |

| QR routine sharing | Language and audio settings |
| :---: | :---: |
| <img src="./assets/screenshots/en/qr-share.png" width="250" alt="QR routine sharing screen" /> | <img src="./assets/screenshots/en/settings.png" width="250" alt="Settings screen" /> |

## Project background

The first version of this project was developed during the B-2024 semester as the final assignment for Programming 2 in the Systems Engineering program at Universidad de los Andes (ULA). In 2026, I revisited the codebase with the help of AI tools to fix bugs from the original submission, migrate the project to .NET 10, and add a local bilingual exercise catalog, customizable rest alerts, and QR routine sharing.

## Main features

- Local creation, editing, and persistence of workout routines with custom sets, repetitions, or countdown intervals per exercise.
- Built-in exercise catalog with animated GIF demonstrations and local caching for offline workouts.
- Guided workout runner with set tracking, rest countdowns, quick `+15s` rest extensions, and configurable audio alerts.
- Routine sharing between users through QR code generation and scanning (via camera or saved image files) as well as compressed text codes.
- Spanish and English interface with instant language switching.

## Tech stack

- C# 13 and .NET 10 MAUI (`net10.0-android`, `net10.0-windows10.0.19041.0`)
- QRCoder, SkiaSharp, and ZXing.Net.Maui for QR code generation and scanning
- Plugin.Maui.Audio for rest timer sound playback
- CsvHelper and `System.Text.Json` for local storage and catalog loading

## Installation

### Android via APK

1. Download the latest `.apk` file from the repository's **Releases** section.
2. Open it from your browser or file manager on a device running Android 5.0 (API 21) or newer.
3. If prompted by Android, allow installation from unknown sources and finish installing the app.

### From source

#### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- .NET MAUI workload installed from the terminal:
  ```bash
  dotnet workload install maui
  ```
- Visual Studio 2022 (17.14+) or Visual Studio 2026 with the .NET Multi-platform App UI development workload (includes OpenJDK and the Android SDK).
- For Android: Android SDK (API 36) and either an emulator or a physical device with USB debugging enabled.
- For Windows: Windows 10 build 17763 or newer. The project uses unpackaged mode (`WindowsPackageType=None`), so it runs without MSIX certificates.

#### Clone and run

1. Clone the repository and restore packages:
   ```bash
   git clone https://github.com/Kiwiezzz/TrainingApp.git
   cd TrainingApp
   dotnet restore
   ```

2. Run the app for your target platform:

   On Windows:
   ```bash
   dotnet build -t:Run -f net10.0-windows10.0.19041.0
   ```

   On Android (with an emulator or ADB-connected device):
   ```bash
   dotnet build -t:Run -f net10.0-android
   ```

   You can also open `TrainingApp.sln` in Visual Studio, pick a target device, and press `F5`.

#### Build a release APK

To produce a signed APK for physical Android devices (`arm64`):

```bash
dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormat=apk -p:RuntimeIdentifiers=android-arm64
```

The signed package is written to `bin/Release/net10.0-android/publish/com.ulaprojects.training-Signed.apk`.

## Credits

The original B-2024 academic submission at Universidad de los Andes was built as a team project with classmates from the Programming 2 course. This repository contains my independent 2026 update and feature expansion for portfolio purposes.
