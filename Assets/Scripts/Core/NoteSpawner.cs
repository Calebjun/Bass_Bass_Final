using UnityEngine;
using System.Collections.Generic;

namespace RhythmGame.Core
{
    public class NoteSpawner : MonoBehaviour
    {
        public static NoteSpawner Instance { get; private set; }

        [Header("Circular Layout")]
        public Transform centerPoint;

        [Header("References")]
        public NotePoolManager pool;
        public Music.MusicLoopController musicController;

        [Header("BPM (must match ChartSetup)")]
        public float bpm = 116f;

        public float SongTime { get; private set; } = 0f;
        private bool isRunning = false;

        private int lastSpawnedNoteIndex;
        private List<(float hitTime, NoteData data)> flatNoteList = new List<(float, NoteData)>();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        /// <summary>
        /// Called by ChartSetup to load the merged chart covering all clips.
        /// </summary>
        public void SetChart(ChartData chart)
        {
            flatNoteList.Clear();
            lastSpawnedNoteIndex = 0;

            if (chart == null) return;

            float effectiveBpm = chart.bpm > 0 ? chart.bpm : bpm;
            float secondsPerBar = (60f / effectiveBpm) * 4f;

            for (int b = 0; b < chart.bars.Length; b++)
            {
                var bar = chart.bars[b];
                if (bar == null || bar.notes == null) continue;
                foreach (var note in bar.notes)
                {
                    float hitTime = (b * secondsPerBar) + note.beatTime;
                    flatNoteList.Add((hitTime, note));
                }
            }

            flatNoteList.Sort((a, b2) => a.hitTime.CompareTo(b2.hitTime));
            Debug.Log($"[NoteSpawner] Chart loaded: {chart.bars.Length} bars, {flatNoteList.Count} notes, secondsPerBar={secondsPerBar:F4}");
        }

        public void StartSong()
        {
            SongTime = 0f;
            lastSpawnedNoteIndex = 0;
            isRunning = true;
        }

        public void StopSong()
        {
            isRunning = false;
        }

        void Update()
        {
            if (!isRunning || musicController == null) return;

            SongTime = musicController.SongTime;
            ProcessSpawnQueue();
        }

        void ProcessSpawnQueue()
        {
            while (lastSpawnedNoteIndex < flatNoteList.Count)
            {
                var entry = flatNoteList[lastSpawnedNoteIndex];
                float spawnTime = entry.hitTime - NoteObject.LookAheadTime;

                if (SongTime >= spawnTime)
                {
                    SpawnNote(entry.data, entry.hitTime);
                    lastSpawnedNoteIndex++;
                }
                else break;
            }
        }

        void SpawnNote(NoteData data, float absoluteHitTime)
        {
            if (pool == null || data.lane < 0 || data.lane >= 4) return;

            NoteObject note = pool.GetNote(data.lane);
            if (note == null) return;

            Vector3 center = centerPoint != null ? centerPoint.position : Vector3.zero;
            Vector3 pos = NoteObject.GetSpawnPosition(data.lane, center);

            note.transform.position = pos;
            note.Initialize(data.lane, absoluteHitTime, data.noteType, pool);
        }

        public void ClearNotes()
        {
            flatNoteList.Clear();
            lastSpawnedNoteIndex = 0;
        }
    }
}