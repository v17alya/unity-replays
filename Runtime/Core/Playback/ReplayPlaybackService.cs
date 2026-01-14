// ──────────────────────────────────────────────────────────────────────────────
//  ReplayPlaybackService  –  tick–accurate timeline, fake-tick aware
// ──────────────────────────────────────────────────────────────────────────────
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Gamenator.Core.Replays.Bots;
using Gamenator.Core.Replays.Config;
using Gamenator.Core.Replays.Data;
using Gamenator.Core.Replays.IO;
using Gamenator.Core.Replays.Networking;
using UnityEngine;

namespace Gamenator.Core.Replays.Runtime
{
    public sealed class ReplayPlaybackService : IReplayPlaybackService, IDisposable
    {
        /* ───────── constants ───────── */
        private const int ChunkStep = ReplaySettings.ChunkStep;   // 30-second zip names

        /* ───────── public API ───────── */
        public int CurrentReplayGameNumber { get; private set; }
        public int CurrentChunk => _playChunk;        // last flushed ZIP
        public int CurrentTick => Mathf.FloorToInt(_playTime * _estimatedTickRate);  // estimated tick for legacy compatibility
        public float CurrentTime => _playTime;       // current timeline time

        public event Action<string> GameChanged;
        public event Action<int> ChunkChanged;

        /* ───────── ctor / DI ───────── */
        public ReplayPlaybackService(IReplayDownloader downloader,
                                     IChunkReader reader,
                                     IGhostFactory factory,
                                     IRecorderBinarySerializer serializer,
                                     IStreamInfoProvider info)
        {
            _downloader = downloader ?? new LocalFileReplayDownloader();
            _chunkReader = reader ?? new ZipChunkReader();
            _ghostFactory = factory;
            _serializer = serializer;
            _infoProvider = info;
        }

        /* ───────── start / stop ────── */
        public async UniTask StartAsync(string streamId, string gameId, int replayGameNumber)
        {
            Stop();
            IGhost.GhostCounter = 0;

            _streamId = streamId;
            _gameId = gameId;              // may be ""
            _chunkNext = ChunkStep;           // first zip to ask = 0030
            _playChunk = 0;                   // nothing flushed yet
            _playTime = 0f;                   // timeline starts at 0
            _timeAccum = 0f;
            _streamEnded = false;
            CurrentReplayGameNumber = replayGameNumber;
            _currentChunkStartTimeGlobal = 0f;

            _ghosts.Clear();
            _pending.Clear();
            _cts = new CancellationTokenSource();

            /* bootstrap first zip */
            var res = await FetchAndProcessAsync(_cts.Token);
            if (_cts.IsCancellationRequested) return;

            if (res == ChunkResult.Success)
            {
                _playChunk = _chunkNext;
                
                // IMPORTANT: Set _playTime to earliest ghost time so spawning works immediately
                if (_pending.Count > 0)
                {
                    float earliestTime = _pending.Min(pg => pg.FirstTimeGlobal);
                    _playTime = earliestTime;
                    Debug.Log($"ReplayPlaybackService: Starting timeline at {_playTime} (earliest ghost time)");
                }
                
                // ChunkChanged?.Invoke(_playChunk);
                TrySpawnByTime(_playTime);                  // spawn immediately with correct time
                _chunkNext += ChunkStep;                    // request 0060 next
            }

            _ = TimelineLoop(_cts.Token);                   // run background loop
        }

        public void Stop()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            DisposeAllGhosts();
        }

        public async UniTask PreloadStreamAsync(string streamId)
        {
            Stop();
            _cts = new CancellationTokenSource();
            _streamInfo = await _infoProvider.GetStreamInfoAsync(streamId, _cts.Token);
        }

        public string GetGameIdByNumber(int n) =>
            _streamInfo?.Games.FirstOrDefault(g => g.Number == n)?.GameId;

        public void Dispose() => Stop();

        /* ───────── dependencies ────── */
        private readonly IReplayDownloader _downloader;
        private readonly IChunkReader _chunkReader;
        private readonly IGhostFactory _ghostFactory;
        private readonly IRecorderBinarySerializer _serializer;
        private readonly IStreamInfoProvider _infoProvider;

        /* ───────── state ───────────── */
        private CancellationTokenSource _cts;
        private string _streamId, _gameId;
        private int _chunkNext;                    // zip we *will* request
        private int _playChunk;                    // last flushed zip
        private float _playTime;                   // current timeline time
        private bool _streamEnded;
        private float _timeAccum;                  // sub-frame time accumulator for smooth playback
        private int _estimatedTickRate = 0;   // estimated tick rate for compatibility
        private float _playbackSpeed = 1f;

        // ───── additional fields (add near other state fields) ─────
        private UniTask<ChunkResult> _dlTask;  // currently running download
        private bool _busy;    // true while _dlTask is in-flight


        private StreamInfo _streamInfo;

        /* ───────── helpers ─────────── */
        private static bool IsFake(RecorderTickData t) => t.timestamp <= float.MinValue;

        private static float EstimateDuration(RecorderData data)
        {
            var list = data.recorderTickDatas;
            if (list == null || list.Count == 0) return 0f;

            // Find first and last real timestamps
            int firstIdx = list.FindIndex(t => t.timestamp > float.MinValue);
            int lastIdx = -1;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].timestamp > float.MinValue) { lastIdx = i; break; }
            }

            if (firstIdx >= 0 && lastIdx >= firstIdx)
            {
                float duration = list[lastIdx].timestamp - list[firstIdx].timestamp;
                if (duration > 0f) return duration;
            }

            // Fallback to tick-rate estimate if timestamps are missing or non-increasing
            float tickRate = data.metaData.TickRate > 0 ? data.metaData.TickRate : 30f;
            return list.Count > 1 ? (list.Count - 1) / tickRate : 0f;
        }

        private float NormalizeRaw(float rawTs)
        {
            if (_globalOriginRawTs == float.MaxValue) return float.MinValue;
            if (rawTs <= float.MinValue) return float.MinValue;
            return Mathf.Max(0f, (rawTs - _globalOriginRawTs) + _globalTimeShift);
        }

        private static float GetFirstRealTimestamp(RecorderData data)
        {
            foreach (var t in data.recorderTickDatas)
            {
                if (t.timestamp > float.MinValue) return t.timestamp;
            }
            return float.MinValue;
        }

        private static float GetLastRealTimestamp(RecorderData data)
        {
            for (int i = data.recorderTickDatas.Count - 1; i >= 0; i--)
            {
                if (data.recorderTickDatas[i].timestamp > float.MinValue)
                    return data.recorderTickDatas[i].timestamp;
            }
            return float.MinValue;
        }

        /* ───────── bookkeeping ─────── */
        private sealed class PendingGhost
        {
            public RecorderMetaData Meta;
            public readonly List<RecorderData> Buffers = new();
            public float FirstTimeGlobal;   // when to spawn on the timeline (time-based)
            public int LastChunkSeen;
            public IGhost Instance;         // set after spawn
            public float TailTimeGlobal;    // last appended time for this ghost
            public float AccumulatedDurationBeforeSpawn; // sums duration of pre-spawn buffers
        }

        private readonly Dictionary<string, PendingGhost> _ghosts = new();
        private readonly List<PendingGhost> _pending = new();
        private readonly int _baseServerTick = 0;   // offset that makes the very first real tick = 0
        private float _currentChunkStartTimeGlobal = 0f; // advances by actual content duration per zip
        private float _globalOriginRawTs = float.MaxValue; // earliest real raw timestamp across sessions
        private float _globalTimeShift = 0f;               // accumulated shift to stitch sessions
        private float _lastSeenRawTs = float.MinValue;     // for restart detection

        /* ───────── download / unzip ── */

        private enum ChunkResult { Success, Empty, Error }

        private async UniTask<ChunkResult> FetchAndProcessAsync(CancellationToken ct)
        {
            byte[] zip;
            try
            {
                zip = await _downloader.DownloadChunkAsync(
                         _streamId, _gameId, _chunkNext, CurrentReplayGameNumber, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                Debug.LogWarning($"[Replay] {_chunkNext:D4}.zip  download error: {ex.Message}");
                return ChunkResult.Error;
            }

            if (zip == null || zip.Length == 0) return ChunkResult.Empty;
            ProcessZip(zip);
            return ChunkResult.Success;
        }

        private void ProcessZip(byte[] zip)
        {
            float thisChunkStart = _currentChunkStartTimeGlobal;
            float maxDurationInZip = 0f;
            foreach (var pair in _chunkReader.ReadChunk(zip))
            {
                string id = pair.Key;
                RecorderData data = _serializer.Deserialize(pair.Value);

                /* set estimated tick rate from first data */
                if (_estimatedTickRate == 0 && data.metaData.TickRate > 0)
                {
                    _estimatedTickRate = data.metaData.TickRate;
                }
                
                // stitch sessions: detect raw timestamp reset across zips
                float firstRealTsInData = GetFirstRealTimestamp(data);
                if (firstRealTsInData > float.MinValue)
                {
                    if (_globalOriginRawTs == float.MaxValue)
                        _globalOriginRawTs = firstRealTsInData;

                    if (_lastSeenRawTs > float.MinValue && firstRealTsInData + 5f < _lastSeenRawTs)
                    {
                        // server restarted: align new raw timeline to current global time
                        _globalTimeShift = _currentChunkStartTimeGlobal - (firstRealTsInData - _globalOriginRawTs);
                    }
                    if (firstRealTsInData > _lastSeenRawTs)
                        _lastSeenRawTs = firstRealTsInData;
                }

                /* ghost entry (create if missing) */
                if (!_ghosts.TryGetValue(id, out var g))
                {
                    g = new PendingGhost
                    {
                        Meta = data.metaData,
                        FirstTimeGlobal = NormalizeRaw(firstRealTsInData),
                        LastChunkSeen = _chunkNext
                    };
                    _ghosts[id] = g;
                    _pending.Add(g);
                }

                g.LastChunkSeen = _chunkNext;
                if (g.Instance == null)
                {
                    g.Buffers.Add(data);
                    g.AccumulatedDurationBeforeSpawn += EstimateDuration(data);
                    // no tail yet; will be computed on spawn using raw timestamps
                }
                else
                {
                    // Append using normalized raw timestamp; keep monotonicity with tail
                    float aligned = NormalizeRaw(GetFirstRealTimestamp(data));
                    float insertAt = g.TailTimeGlobal > 0f ? Mathf.Max(g.TailTimeGlobal, aligned) : aligned;
                    g.Instance.AddTicks(data, insertAt);
                    float last = NormalizeRaw(GetLastRealTimestamp(data));
                    g.TailTimeGlobal = last > float.MinValue ? Mathf.Max(insertAt, last) : insertAt + EstimateDuration(data);
                }

                // Track the longest stream duration contained in this zip
                maxDurationInZip = Mathf.Max(maxDurationInZip, EstimateDuration(data));
            }

            // Advance the global start for the next zip by actual max duration in this one
            _currentChunkStartTimeGlobal += maxDurationInZip;
        }

        // No longer used: global time is advanced by actual zip content duration
        
        // Removed obsolete CalcFirstRealGlobalTick - use CalcFirstRealGlobalTime instead

        /* ───────── timeline loop ───── */

        // ───── TimelineLoop rewritten ─────
        private async UniTaskVoid TimelineLoop(CancellationToken ct)
        {
            try
            {
                float dlTimer = 0f;          // start cadence timer (0.25 s)
                float idleTimer = 0f;

                while (!ct.IsCancellationRequested && _ghosts.Count > 0)
                {
                    /* 1) advance local playback timeline every frame */
                    float dt = Time.deltaTime;
                    _timeAccum += dt;
                    dlTimer += dt;
                    idleTimer += dt;

                    // Advance play time and check for spawns
                    float timeStep = 1f / _estimatedTickRate; // use estimated tick rate for smooth playback
                    while (_timeAccum >= timeStep)
                    {
                        _timeAccum -= timeStep;
                        _playTime += timeStep * _playbackSpeed;
                        TrySpawnByTime(_playTime);
                    }

                    /* 2) handle background ZIP downloads */
                    if (!_streamEnded)
                    {
                        // a) start a new HTTP request every 0.25 s IF none is running
                        if (!_busy && dlTimer >= .25f)
                        {
                            dlTimer = 0f;
                            _busy = true;
                            _dlTask = FetchAndProcessAsync(ct);
                        }

                        // b) poll for completion without awaiting (keeps loop running)
                        if (_busy && _dlTask.Status.IsCompleted())
                        {
                            var res = _dlTask.GetAwaiter().GetResult();
                            _busy = false;          // ready for the next download

                            switch (res)
                            {
                                case ChunkResult.Success:
                                    _playChunk = _chunkNext;
                                    ChunkChanged?.Invoke(_playChunk);
                                    _chunkNext += ChunkStep;  // request the following ZIP
                                    break;

                                case ChunkResult.Empty:
                                    _streamEnded = true;      // no more data on server
                                    break;

                                    // ChunkResult.Error → leave _chunkNext unchanged;
                                    //                     next iteration will retry
                            }
                        }
                    }

                    if (idleTimer > .25f)
                    {
                        CleanIdleGhosts();
                        idleTimer = 0;
                    }
                    await UniTask.Yield();   // keep UI thread responsive
                }
            }
            catch (OperationCanceledException) { /* normal shutdown path */ }
        }

        /* ───────── spawn logic ─────── */

        private void TrySpawnByTime(float time)
        {
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                var pg = _pending[i];
                if (pg.Instance != null) { _pending.RemoveAt(i); continue; }

                if (time < pg.FirstTimeGlobal) continue;    // not yet

                /* spawn */
                pg.Instance = _ghostFactory.SpawnGhost(pg.Meta);
                Debug.Log("TrySpawnByTime: SpawnGhost " + time + " " + pg.FirstTimeGlobal);
                foreach (var buf in pg.Buffers) 
                {
                    float aligned = NormalizeRaw(GetFirstRealTimestamp(buf));
                    if (aligned <= float.MinValue) continue;
                    float insertAt = pg.TailTimeGlobal > 0f ? Mathf.Max(pg.TailTimeGlobal, aligned) : aligned;
                    pg.Instance.AddTicks(buf, insertAt);
                    float last = NormalizeRaw(GetLastRealTimestamp(buf));
                    pg.TailTimeGlobal = last > float.MinValue ? Mathf.Max(insertAt, last) : insertAt + EstimateDuration(buf);
                }
                pg.Buffers.Clear();

                pg.Instance.ReplayFinished += OnGhostFinished;
                pg.Instance.GameChanged += OnGameChanged;
                pg.Instance.SetPlaybackSpeed(_playbackSpeed);

                _pending.RemoveAt(i);
            }
        }
        
        public void SetPlaybackSpeed(float speed)
        {
            _playbackSpeed = Mathf.Max(0.05f, speed);

            // propagate to already spawned ghosts
            foreach (var kv in _ghosts)
                kv.Value.Instance?.SetPlaybackSpeed(_playbackSpeed);
        }
        
        // Removed obsolete TrySpawnByTick - use TrySpawnByTime instead

        /* ───────── cleanup ─────────── */

        private void OnGhostFinished(IGhost g)
        {
            var kv = _ghosts.FirstOrDefault(p => ReferenceEquals(p.Value.Instance, g));
            if (kv.Equals(default)) return;

            bool skipped = kv.Value.LastChunkSeen < _playChunk;
            if (_streamEnded || skipped)
            {
                g.Dispose();
                _ghosts.Remove(kv.Key);
            }
        }


        private void CleanIdleGhosts()
        {
            foreach (var kv in _ghosts.ToArray())
            {
                var pg = kv.Value;
                if (pg.Instance == null) continue;
                bool skipped = pg.LastChunkSeen < _playChunk;
                if (pg.Instance.WaitingForChunk == true &&
                    (_streamEnded || skipped))
                {
                    pg.Instance.ReplayFinished -= OnGhostFinished;
                    pg.Instance.Dispose();
                    _ghosts.Remove(kv.Key);
                }
            }
        }


        private void OnGameChanged(string id)
        {
            Debug.Log("ReplayPlaybackService.OnGameChanged: " + id);
            GameChanged?.Invoke(id);
            GameChanged = null;            // one-shot
        }

        private void DisposeAllGhosts()
        {
            foreach (var pg in _ghosts.Values)
                pg.Instance?.Dispose();
            _ghosts.Clear();
            _pending.Clear();
        }
    }
}
