using System;
using Cysharp.Threading.Tasks;
using Gamenator.Core.Replays.Data;
using Gamenator.Core.ReplaysEvents.Interfaces;
using UnityEngine;

namespace Gamenator.Core.Replays.Runtime
{
    /// <inheritdoc />
    public sealed class ReplayService : IReplayService
    {
        /* ───────── ctor & DI ──────────────────────────────── */

        public ReplayService(IReplayRecordService recordService,
                             IReplayPlaybackService playbackService)
        {
            _record = recordService;
            _playback = playbackService;
        }

        private readonly IReplayRecordService _record;
        private readonly IReplayPlaybackService _playback;

        /* ───────── mode control ───────────────────────────── */

        public ReplayRuntimeMode Mode { get; private set; } = ReplayRuntimeMode.Idle;
        public bool IsRecording => Mode == ReplayRuntimeMode.Record && _record.IsRecording;

        /* ───────── recording façade ───────────────────────── */

        public int CurrentReplayGameNumber => Mode == ReplayRuntimeMode.Record ? _record.CurrentReplayGameNumber : _playback.CurrentReplayGameNumber;
        public int CurrentChunk => Mode == ReplayRuntimeMode.Record ? _record.CurrentChunk : _playback.CurrentChunk;


        /* ───────── events ────────────────────────────────── */

        public event Action RecordingStarted;
        public event Action RecordingStopped;

        public void StartRecording(Transform playerTransform,
                          string serverId,
                          string gameId,
                          int replayGameNumber,
                          RecorderMetaData meta,
                          float chunkDurationSec,
                          float recordingStartTime,
                          float serverTimeGlobal, // NEW: global server time
                          int recordingStartChunk,
                          int tickRate,
                          int serverTickGlobal,
                          int recordingStartTick)
        {
            if (Mode == ReplayRuntimeMode.Playback) return;

            SetMode(ReplayRuntimeMode.Record);
            _record.Start(playerTransform, serverId, gameId, replayGameNumber, meta, chunkDurationSec, recordingStartTime, serverTimeGlobal, recordingStartChunk, tickRate, serverTickGlobal, recordingStartTick);
            RecordingStarted?.Invoke();
        }

        public void RecordTick(float deltaTime, float currentTime)
        {
            if (Mode != ReplayRuntimeMode.Record) return;
            _record.Tick(deltaTime, currentTime);
        }

        public void PauseRecording() { Debug.Log($"IReplayService.PauseRecording() {Mode}"); if (Mode == ReplayRuntimeMode.Record) _record.Pause(); }
        public void ResumeRecording() { Debug.Log($"IReplayService.ResumeRecording() {Mode}"); if (Mode == ReplayRuntimeMode.Record) _record.Resume(); }
        public void StopRecording(bool flushChunk) { Debug.Log($"IReplayService.StopRecording() {Mode}"); if (Mode == ReplayRuntimeMode.Record) { _record.Stop(flushChunk); SetMode(ReplayRuntimeMode.Idle); RecordingStopped?.Invoke(); } }

        public void RecordEvent(IReplayEvent evt)
        {
            if (Mode != ReplayRuntimeMode.Record) return;
            _record.RecordEvent(evt);
        }

        public void UpdateRecordingMeta(Action<RecorderMetaData> mutator)
        {
            if (Mode != ReplayRuntimeMode.Record) return;
            _record.UpdateMeta(mutator);
        }

        /* ───────── playback façade ───────────────────────── */

        public event Action<string> GameChanged
        {
            add => _playback.GameChanged += value;
            remove => _playback.GameChanged -= value;
        }

        public event Action<int> ChunkChanged
        {
            add
            {
                _record.ChunkChanged += value;
                _playback.ChunkChanged += value;
                // if (Mode == ReplayRuntimeMode.Record) _record.ChunkChanged += value;
                // else if (Mode == ReplayRuntimeMode.Playback) _playback.ChunkChanged += value;
            }
            remove
            {
                _record.ChunkChanged -= value;
                _playback.ChunkChanged -= value;
                // if (Mode == ReplayRuntimeMode.Record) _record.ChunkChanged -= value;
                // else if (Mode == ReplayRuntimeMode.Playback) _playback.ChunkChanged -= value;
            }
        }

        public async UniTask PreloadStreamAsync(string streamId)
        {
            if (Mode == ReplayRuntimeMode.Record) return;
            SetMode(ReplayRuntimeMode.Playback);
            await _playback.PreloadStreamAsync(streamId);
        }

        public async UniTask StartPlaybackAsync(string streamId,
                                                int gameNumber)
        {
            if (Mode == ReplayRuntimeMode.Record) return;
            SetMode(ReplayRuntimeMode.Playback);
            await _playback.StartAsync(streamId,
                                    _playback.GetGameIdByNumber(gameNumber) ?? string.Empty,
                                    gameNumber);
        }

        public void StopPlayback()
        {
            if (Mode != ReplayRuntimeMode.Playback) return;
            _playback.Stop();
            SetMode(ReplayRuntimeMode.Idle);
        }

        public string GetGameIdByNumber(int number) => _playback.GetGameIdByNumber(number);

        public void SetPlaybackSpeed(float speed)
        {
            if (Mode == ReplayRuntimeMode.Playback)
                _playback.SetPlaybackSpeed(speed);
        }

        /* ───────── IDisposable ───────────────────────────── */

        public void Dispose()
        {
            _record?.Stop(false);
            _playback?.Stop();
        }

        /* ───────── private ───────────────────────────── */

        /// <summary>
        /// Switches the active mode.<br/>
        /// Switching to another mode automatically stops the currently
        /// running subsystem(s).
        /// </summary>
        private void SetMode(ReplayRuntimeMode newMode)
        {
            Debug.Log($"IReplayService.SetMode(): old {Mode} -> new {newMode}");
            if (Mode == newMode) return;

            Mode = newMode;
        }
    }
}
