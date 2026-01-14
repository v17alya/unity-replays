using System;
using System.Collections.Concurrent;
using System.Threading;
using Cysharp.Threading.Tasks;
using Gamenator.Core.Replays.Config;
using Gamenator.Core.Replays.Data;
using Gamenator.Core.Replays.IO;
using Gamenator.Core.Replays.Networking;
using Gamenator.Core.ReplaysEvents.Interfaces;
using UnityEngine;

namespace Gamenator.Core.Replays.Runtime
{
    public sealed class ReplayRecordService : IReplayRecordService, IDisposable
    {
        private const int ChunkStep = ReplaySettings.ChunkStep;   // 30-sec ZIP names

        /* ─────────────── public API ─────────────── */
        public int CurrentReplayGameNumber { get; private set; }
        public int CurrentChunk { get; private set; }
        public bool IsRecording => _running;
        public event Action<int> ChunkChanged;

        /* ─────────────── ctor / DI ──────────────── */
        private readonly IReplayUploader _uploader;
        private readonly IRecorderBinarySerializer _ser = new RecorderBinarySerializer();
        private readonly IChunkWriter _zips = new ZipChunkWriter();
        public ReplayRecordService(IReplayUploader uploader) => _uploader = uploader;

        /* ─────────────── runtime fields ─────────── */
        private Transform _playerTR;
        private string _serverId, _gameId;
        private float _chunkDurationSec;
        private float _recordingStartTime;
        private float _serverTimeGlobal; // NEW: global server time
        private float _lastSimulationTime;
        private float _eventTimeOffset; // NEW: micro-increment for events in same frame
        private int _recordingStartChunk;
        private int _tickRate; // keep for calculations

        private ReplayRecorder _recorder;
        private RecorderMetaData _meta;
        private bool _chunkHasRealTick;

        private int _currentChunkIndex;
        private float _currentChunkTime;
        private bool _running, _paused;
        private string _replayId;

        /* ─────────────── upload queue ───────────── */

        /// <summary>Self-contained description of one ZIP upload.</summary>
        private sealed class UploadJob
        {
            public readonly int ZipName;
            public readonly byte[] Blob;
            public readonly string ServerId;
            public readonly string GameId;
            public readonly int GameNumber;
            public readonly bool WaitForReplayId;

            public UploadJob(int zipName, byte[] blob,
                             string serverId, string gameId,
                             int gameNumber, bool waitForReplayId)
            {
                ZipName = zipName;
                Blob = blob;
                ServerId = serverId;
                GameId = gameId;
                GameNumber = gameNumber;
                WaitForReplayId = waitForReplayId;
            }
        }

        private readonly ConcurrentQueue<UploadJob> _uploadQ = new();
        private readonly CancellationTokenSource _upCts = new();
        private bool _uploadLoopStarted;

        /* ─────────────── public API ─────────────── */
        public void Start(Transform playerTransform,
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
            if (_running) return;

            Debug.Log($"ReplayRecordService: Start() [chunkDurationSec={chunkDurationSec}][recordingStartTime={recordingStartTime}][serverTimeGlobal={serverTimeGlobal}][recordingStartChunk={recordingStartChunk}][tickRate={tickRate}][serverTickGlobal={serverTickGlobal}][recordingStartTick={recordingStartTick}][replayGameNumber={replayGameNumber}][serverId={serverId}][gameId={gameId}]");

            _playerTR = playerTransform;
            _serverId = serverId;
            _gameId = gameId;
            _recordingStartTime = recordingStartTime;
            _serverTimeGlobal = serverTimeGlobal;
            _recordingStartChunk = recordingStartChunk;
            _tickRate = Mathf.Max(1, tickRate);
            _chunkDurationSec = Mathf.Max(1f, chunkDurationSec);
            _meta = meta.Clone();
            // Important: first chunk must own an immutable snapshot of meta at chunk start
            _recorder = new ReplayRecorder(_meta.Clone());
            _paused = false;
            _replayId = null;
            CurrentReplayGameNumber = replayGameNumber;

            // Initialize time tracking - will be updated in first Tick()
            _lastSimulationTime = serverTimeGlobal;
            _eventTimeOffset = 0f; // Reset event offset for new recording session

            /* Calculate current chunk based on recording start chunk and elapsed time */
            float elapsedTime = Math.Max(0f, serverTimeGlobal - recordingStartTime); // time elapsed since recording start
            int elapsedChunks = Mathf.FloorToInt(elapsedTime / _chunkDurationSec);
            int currentChunk = recordingStartChunk + elapsedChunks * ChunkStep;
            
            /* Calculate time offset within current chunk */
            float offsetTime = elapsedTime % _chunkDurationSec;

            _currentChunkIndex = currentChunk + ChunkStep;
            CurrentChunk = currentChunk;
            _currentChunkTime = offsetTime;

            /* gap padding - add one fake record for time offset */
            if (_currentChunkTime > 0f && _playerTR != null)
            {
                Vector3 p = _playerTR.position;
                float y = _playerTR.eulerAngles.y;
                _recorder.Recording(p, y, float.MinValue, default);
            }
            _chunkHasRealTick = false; // no real ticks recorded in this chunk yet

            if (!_uploadLoopStarted)
            {
                _uploadLoopStarted = true;
                _ = UploadLoopAsync(_upCts.Token);
            }
            _running = true;
            var timeForNextChunk = _chunkDurationSec - _currentChunkTime;

            Debug.Log($"ReplayRecordService: Start() [_currentChunkTime={_currentChunkTime}][timeForNextChunk={timeForNextChunk}][CurrentChunk={CurrentChunk}][_currentChunkIndex={_currentChunkIndex}][_chunkDurationSec={_chunkDurationSec}][_recordingStartChunk={_recordingStartChunk}][replayGameNumber={replayGameNumber}][serverId={serverId}][gameId={gameId}]");
        }

        public void Tick(float deltaTime, float currentTime)
        {
            if (!_running || _paused || _playerTR == null || !_playerTR) return;

            // Reset event time offset for new frame - ensures events get unique timestamps
            _eventTimeOffset = 0f;
            
            // Calculate real deltaTime based on SimulationTime difference
            float realDeltaTime = currentTime - _lastSimulationTime;
            _lastSimulationTime = currentTime;
            
            // Use the larger of provided deltaTime or calculated deltaTime
            // This handles cases where page was minimized
            float effectiveDeltaTime = Mathf.Max(deltaTime, realDeltaTime);

            // Debug.Log($"ReplayRecordService: Tick() [CurrentChunk={CurrentChunk}][_currentChunkIndex={_currentChunkIndex}][_currentChunkTime={_currentChunkTime}][deltaTime={deltaTime}][realDeltaTime={realDeltaTime}][effectiveDeltaTime={effectiveDeltaTime}][currentTime={currentTime}]");

            // Handle large delta time - if user minimized browser, we might need to create empty chunks
            if (effectiveDeltaTime > _chunkDurationSec * 2f)
            {
                HandleLargeDeltaTime(effectiveDeltaTime, currentTime);
                return;
            }

            _currentChunkTime += effectiveDeltaTime;

            Vector3 p = _playerTR.position;
            float y = _playerTR.eulerAngles.y;
            _recorder.Recording(p, y, currentTime, default);
            _chunkHasRealTick = true;

            if (_currentChunkTime >= _chunkDurationSec)
            {
                FlushChunk();
                _currentChunkTime = _currentChunkTime - _chunkDurationSec; // carry over excess time
            }
        }

        public void RecordEvent(IReplayEvent evt)
        {
            if (!_running || _paused || _playerTR == null || !_playerTR) return;

            // Use micro-increments to ensure unique timestamps for multiple events in same frame
            float currentTime = _lastSimulationTime + _eventTimeOffset;
            _eventTimeOffset += 0.001f; // 1ms increment per event
            
            Debug.Log($"ReplayRecordService: RecordEvent() [_currentChunkTime={_currentChunkTime}][currentTime={currentTime}][offset={_eventTimeOffset}][CurrentChunk={CurrentChunk}][_currentChunkIndex={_currentChunkIndex}][event={evt.GetType()}]");
            Vector3 p = _playerTR.position;
            float y = _playerTR.eulerAngles.y;
            _recorder.Recording(p, y, currentTime, evt);
            _chunkHasRealTick = true;
        }

        public void Pause() => _paused = true;
        public void Resume() => _paused = false;

        /// <summary>
        ///  Stops *recording* immediately, but leaves the upload loop alive
        ///  so that every enqueued ZIP is still delivered to the backend.
        /// </summary>
        public void Stop(bool flushChunk)
        {
            if (!_running) return;

            /* 1)  push the last partially-filled ZIP if requested  */
            if (flushChunk)
                FlushChunk(true);      // ->   _uploadQ.Enqueue(…)

            /* 2)  recording-only state to safe defaults            */
            _running = false;   // <- flag for Tick()
            _paused = false;   // no residual "pause"
            _playerTR = null;    // detach from scene object

            _currentChunkTime = 0f;
            _lastSimulationTime = 0f;
            _recordingStartTime = 0f;
            _recordingStartChunk = 0;

            _currentChunkIndex = 0;       // next Start() will recalc
            CurrentChunk = 0;       // user-facing property

            /* keep meta & recorder intact – they are needed only when
               a new Start() happens, but resetting them is harmless   */
            // _recorder?.Reset(_meta?.Clone() ?? new RecorderMetaData());
        }


        public void UpdateMeta(Action<RecorderMetaData> mutator)
        {
            if (_meta == null) return;
            mutator?.Invoke(_meta);
            // Allow the current chunk to reflect updates only if no real tick has been recorded yet
            if (!_chunkHasRealTick && _recorder?.RecordedData != null)
            {
                _recorder.RecordedData.metaData = _meta.Clone();
            }
        }

        /// <summary>
        /// Calculates the current chunk based on the current time, recording start time, and chunk duration.
        /// </summary>
        /// <param name="currentTime">Current simulation time</param>
        /// <returns>Current chunk number</returns>
        public int CalculateCurrentChunk(float currentTime)
        {
            if (_recordingStartTime == 0f || _chunkDurationSec == 0f)
                return 0;

            float elapsedTime = Math.Max(0f, currentTime - _recordingStartTime);
            int elapsedChunks = Mathf.FloorToInt(elapsedTime / _chunkDurationSec);
            return _recordingStartChunk + elapsedChunks * ChunkStep;
        }

        public void Dispose()
        {
            Stop(false);                // finish recording session
            _upCts.Cancel();       // finally stop uploader thread
            _upCts.Dispose();
        }

        /* ─────────────── flush & enqueue ─────────────── */

        private void FlushChunk(bool stopRecording = false)
        {
            if (_recorder.RecordedData.recorderTickDatas.Count == 0) return;

            byte[] data = _zips.CreateChunk(_ser.Serialize(_recorder.RecordedData));

            bool firstZip = _replayId == null;
            Debug.Log($"ReplayRecordService: FlushChunk() [data={data?.Length}][records={_recorder.RecordedData.recorderTickDatas.Count}][_currentChunkTime={_currentChunkTime}][replayGameNumber={CurrentReplayGameNumber}][serverId={_serverId}][gameId={_gameId}][_currentChunkIndex={_currentChunkIndex}]");
            _uploadQ.Enqueue(new UploadJob(
                _currentChunkIndex, data,
                _serverId, _gameId, CurrentReplayGameNumber,
                !firstZip));

            CurrentChunk = _currentChunkIndex;
            _recorder.Reset(_meta.Clone());
            _chunkHasRealTick = false;
            _currentChunkIndex += ChunkStep;
            // ChunkChanged?.Invoke(_currentChunkIndex);
            ChunkChanged?.Invoke(stopRecording ? 0 : CurrentChunk);
        }

        /* ─────────────── background uploader ─────────────── */

        private async UniTaskVoid UploadLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    if (!_uploadQ.TryPeek(out var next))
                    {
                        await UniTask.Delay(50, cancellationToken: ct);
                        continue;
                    }

                    if (next.WaitForReplayId && _replayId == null)
                    {
                        await UniTask.Delay(50, cancellationToken: ct);
                        continue;
                    }

                    _uploadQ.TryDequeue(out var job);

                    try
                    {
                        string id = await _uploader.UploadChunkAsync(
                                        job.ServerId, job.GameId,
                                        _replayId,
                                        job.ZipName,
                                        job.GameNumber,
                                        job.Blob, ct);

                        if (id != null) _replayId = id; 
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[Record] upload {job.ZipName:D4} failed: {ex.Message}");
                        _uploadQ.Enqueue(job);
                        await UniTask.Delay(1000, cancellationToken: ct);
                    }
                }
            }
            catch (OperationCanceledException) { /* graceful exit */ }
        }

        /// <summary>
        /// Handles large delta time by creating empty chunks to maintain timeline consistency.
        /// </summary>
        private void HandleLargeDeltaTime(float deltaTime, float currentTime)
        {
            Debug.Log($"ReplayRecordService: HandleLargeDeltaTime() [deltaTime={deltaTime}][currentTime={currentTime}]");

            float remainingTime = deltaTime;

            while (remainingTime > _chunkDurationSec)
            {
                // Complete current chunk
                float timeToFillCurrentChunk = _chunkDurationSec - _currentChunkTime;

                if (timeToFillCurrentChunk > 0f)
                {
                    // Add one record to complete current chunk
                    Vector3 p = _playerTR.position;
                    float y = _playerTR.eulerAngles.y;
                    _recorder.Recording(p, y, _lastSimulationTime - remainingTime + timeToFillCurrentChunk, default);
                    _chunkHasRealTick = true;

                    FlushChunk();
                    _currentChunkTime = 0f;
                    remainingTime -= timeToFillCurrentChunk;
                }
                else
                {
                    // Current chunk is already complete
                    FlushChunk();
                    _currentChunkTime = 0f;
                }

                // Create empty chunks for full chunk durations
                while (remainingTime >= _chunkDurationSec)
                {
                    // Add one minimal record for empty chunk
                    Vector3 p = _playerTR.position;
                    float y = _playerTR.eulerAngles.y;
                    _recorder.Recording(p, y, float.MinValue, default);

                    FlushChunk();
                    _currentChunkTime = 0f;
                    remainingTime -= _chunkDurationSec;
                }
            }

            // Handle remaining time
            _currentChunkTime = remainingTime;

            // Record current position
            Vector3 pos = _playerTR.position;
            float yaw = _playerTR.eulerAngles.y;
            _recorder.Recording(pos, yaw, currentTime, default);
            _chunkHasRealTick = true;
        }
    }
}
