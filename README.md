# Gamenator Replay System

Replay recording and playback system for Unity with chunked ZIP storage, event capture, and local or HTTP streaming.

## Contents
- [Features](#features)
- [Requirements](#requirements)
- [Quick Start](#quick-start)
- [Storage Modes](#storage-modes)
- [Folder Structure](#folder-structure)

## Features
- Record player transforms and custom replay events
- Chunked ZIP output for efficient upload and playback
- Async streaming for download and upload workflows
- Local disk and HTTP backends for storage
- Ghost playback via configurable factory

## Requirements
- Unity 2021.3+ (LTS recommended)
- UniTask package (`com.cysharp.unitask`)

## Quick Start
1. Add the package to your Unity project.
2. Provide implementations for `IReplayUploader`, `IReplayDownloader`, and `IStreamInfoProvider` (or use the local file helpers).
3. Create `ReplayRecordService` and `ReplayPlaybackService`, then compose `ReplayService`.
4. Call `StartRecording`, `RecordTick`, and `StopRecording` during gameplay.
5. Use `PreloadStreamAsync` and `StartPlaybackAsync` to play back a stream.

```csharp
using Gamenator.Core.Replays.Runtime;
using Gamenator.Core.Replays.IO;
using Gamenator.Core.Replays.Networking;

var uploader = new LocalFileReplayUploader();
var downloader = new LocalFileReplayDownloader();
var streamInfo = new LocalDirectoryStreamInfoProvider();

var recordService = new ReplayRecordService(uploader);
var playbackService = new ReplayPlaybackService(
    downloader,
    new ZipChunkReader(),
    ghostFactory,
    new RecorderBinarySerializer(),
    streamInfo);

var replayService = new ReplayService(recordService, playbackService);
```

## Storage Modes
- `ReplayStorageMode.Server` uses HTTP upload and download.
- `ReplayStorageMode.LocalDisk` reads and writes to `Replays/Local` in the project folder.

## Folder Structure
- `Runtime/Core` - recording, playback, IO, and networking logic
- `Tests` - play mode and edit mode tests
- `Editor` - editor-only extensions (empty by default)
