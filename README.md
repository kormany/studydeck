# StudyDeck

A mobile flashcard app built with C# and .NET MAUI for creating, organizing, and sharing flashcards and studying with spaced repetition.

Developed as a semester project for the Mobile Application Development course at the Faculty of Informatics, Eötvös Loránd University (ELTE).

## Table of contents

- [Features](#features)
- [Architecture and technical concepts](#architecture-and-technical-concepts)
- [Getting started](#getting-started)
  - [Download](#download)
  - [Requirements](#requirements)
  - [Run the application](#run-the-application)
  - [Run the tests](#run-the-tests)
- [Importing decks and cards in JSON format](#importing-decks-and-cards-in-json-format)
- [AI-assisted development](#ai-assisted-development)
- [License](#license)

## Features

- Create, edit, organize, and archive flashcard decks.
- Study with a custom spaced repetition algorithm or free practice.
- Pause and resume practice sessions and view practice statistics.
- Import and share decks in JSON format.
- Store data locally and restore application state between launches.
- Switch between light, dark, and system themes.

## Architecture and technical concepts

The application follows the MVVM pattern, with separate projects for the View (`StudyDeck`), ViewModel, Model, and Persistence layers. JSON-based storage is implemented in `StudyDeck.Persistence.TextJSON`.

The project covers the following concepts:

- XAML, data binding, commands, and data templates.
- Dependency inversion and manual constructor injection.
- JSON serialization, data validation, and rollback on failed saves.
- Navigation, application lifecycle, and state restoration.
- Reusable UI styles, custom controls, SVG resources, and system integration.
- Unit testing with xUnit (32 test cases covering core application logic).

## Getting started

### Download

Prebuilt Android APKs are available on the [Releases](https://github.com/kormany/studydeck/releases) page.

### Requirements

- .NET 11 SDK and Visual Studio with the .NET MAUI and Android development tools installed.
- An Android emulator or device running Android 7.0 (API 24) or later.

### Run the application

```sh
git clone https://github.com/kormany/studydeck.git
cd studydeck
```

Open `StudyDeck.slnx` in Visual Studio, select `StudyDeck` as the startup project, choose an Android device or emulator, and run the application.

To build a release APK for an ARM64 Android device:

```sh
dotnet publish src/StudyDeck/StudyDeck.csproj -f net11.0-android -c Release -r android-arm64 -p:AndroidPackageFormats=apk
```

The signed APK can be found in `src/StudyDeck/bin/Release/net11.0-android/android-arm64/publish/`. Transfer it to the device and install it, or use `adb install -r` with the APK path. Use `android-arm` instead of `android-arm64` for 32-bit ARM devices.

The application was developed and tested on Android.

### Run the tests

```sh
dotnet test tests/StudyDeck.Tests/StudyDeck.Tests.csproj -c Release
```

## Importing decks and cards in JSON format

Decks can be imported from a JSON file or pasted JSON content. Each deck contains a name and a list of question-answer pairs.

```json
{
  "name": "General Knowledge",
  "cards": [
    {
      "question": "What is the largest planet in the Solar System?",
      "answer": "Jupiter"
    },
    {
      "question": "What is the chemical symbol for gold?",
      "answer": "Au"
    }
  ]
}
```

More examples are available in the [`samples`](samples/) directory. Review schedules are stored locally and are not included in shared decks.

## AI-assisted development

AI tools were used during development, including implementation, refactoring, testing, and the creation of visual assets.

## License

This project is licensed under the MIT License.
See the [LICENSE](LICENSE) file for details.
