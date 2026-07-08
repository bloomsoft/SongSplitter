# MP3 Album Auto Splitter

A production-ready **.NET 8 Console Application** that automatically splits a long MP3 file containing multiple songs into separate MP3 files by detecting silence between songs using **FFmpeg**.

Built following **Clean Architecture**, **SOLID Principles**, and utilizing Dependency Injection and structured logging.

## Features

- **Automated Silence Detection**: Uses FFmpeg's `silencedetect` filter to locate song boundaries.
- **Configurable Silence Processing**:
  - **Remove Silence**: Discards silence intervals, producing clean track starts and ends.
  - **Keep Silence**: Mid-splits the silence intervals and retains them at the beginning/end of adjacent tracks.
- **Configurable Output File Naming**: Support for pattern templates: `Song000`, `Song_000`, `Track_000`, or `000`.
- **Large File Support**: Safely streams processing via FFmpeg processes without reading the entire MP3 into memory (supports > 2GB files).
- **Metadata Generation**: Automatically generates a structured `metadata.json` and a `songs.csv` in the output folder.
- **Robust Error Handling**: Handles missing FFmpeg executables, corrupt files, empty tracks, and permission issues gracefully.

## Project Structure

```text
Mp3SongSplitter
│
├── Program.cs             # Application Entry Point & DI container bootstrapping
├── appsettings.json       # Config settings
├── Mp3SongSplitter.csproj # .NET 8 Project file
│
├── Models/
│     SongSegment.cs       # Strong-typed model for calculated track segments
│     SilenceInfo.cs       # Start/End values for detected silence periods
│     SplitOptions.cs      # Bound options structure
│
├── Services/
│     FFmpegService.cs           # Low-level FFmpeg process runner
│     SilenceDetectionService.cs # Silence detection output parser
│     SongCalculationService.cs  # Business logic mapping silences to tracks
│     SongSplitService.cs        # Orchestrator coordinating flow and writing metadata
│
├── Helpers/
│     TimeHelper.cs        # Time span parsing and formatting
│     FileHelper.cs        # Input validations and directory checks
│     ProcessHelper.cs     # Asynchronous external process executor
│
├── Interfaces/
│     IFFmpegService.cs
│     ISilenceDetectionService.cs
│     ISongCalculationService.cs
│     ISongSplitService.cs
│
├── Output/                # Default directory for split audio and metadata
└── Logs/                  # Application runtime logs (splitter.log)
```

## Setup & Prerequisites

1. **FFmpeg Installation**:
   Download and install FFmpeg on your system. Note down the path to `ffmpeg.exe` (e.g. `C:\FFmpeg\bin\ffmpeg.exe`).
2. **Configuration**:
   Modify `appsettings.json` to configure the application defaults:
   ```json
   {
     "FFmpegPath": "C:\\FFmpeg\\bin\\ffmpeg.exe",
     "InputFile": "Input\\Album.mp3",
     "OutputFolder": "Output",
     "SilenceThreshold": "-35dB",
     "MinimumSilenceDuration": 2,
     "RemoveSilence": true,
     "OutputFormat": "mp3",
     "LogLevel": "Information",
     "NamingPattern": "Song000"
   }
   ```

## Running the Application

### 1. Using appsettings.json defaults
Place your input album file inside the `Input` folder (or matching path) and run:
```bash
dotnet run
```

### 2. Passing arguments via Command Line
You can pass the input file path as the first positional argument, followed by overrides:
```bash
dotnet run -- "Input/MyAlbum.mp3" --output="CustomOutput" --threshold="-40dB" --removesilence=false
```

Parameters supported:
- First positional argument (input file path)
- `--input` or `-i`: Input file path
- `--output` or `-o`: Output folder path
- `--ffmpeg` or `-f`: Path to `ffmpeg.exe`
- `--threshold` or `-t`: Silence threshold (e.g., `-35dB`)
- `--duration` or `-d`: Minimum silence duration (in seconds)
- `--removesilence` or `-r`: `true` or `false`
- `--format`: Output file extension (`mp3`, `wav`, etc.)
- `--pattern` or `-p`: Naming pattern (`Song000`, `Song_000`, `Track_000`, `000`)

## Running Unit Tests

To run the automated suite verifying the silence parser, timing calculations, and segment boundary logic:
```bash
dotnet test
```
