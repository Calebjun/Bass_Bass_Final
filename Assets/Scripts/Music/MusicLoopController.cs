using UnityEngine;

namespace RhythmGame.Music
{
    public class MusicLoopController : MonoBehaviour
    {
        public static MusicLoopController Instance { get; private set; }

        [Header("Song Clips (played in order, gapless)")]
        public AudioClip[] songClips;

        private AudioSource sourceA;
        private AudioSource sourceB;
        private AudioSource activeSource;

        public enum MusicPhase { Stopped, Playing }

        public MusicPhase CurrentPhase { get; private set; } = MusicPhase.Stopped;
        public AudioSource ActiveSource => activeSource;
        public bool IsPlaying { get; private set; } = false;

        /// <summary>Total elapsed time since the song started (spans all clips).</summary>
        public float SongTime { get; private set; } = 0f;

        /// <summary>Total duration of all clips combined.</summary>
        public float TotalDuration
        {
            get
            {
                if (songClips == null) return 0f;
                float total = 0f;
                foreach (var c in songClips)
                    if (c != null) total += c.length;
                return total;
            }
        }

        /// <summary>Song progress from 0 to 1.</summary>
        public float Progress => TotalDuration > 0f ? Mathf.Clamp01(SongTime / TotalDuration) : 0f;

        public int CurrentClipIndex { get; private set; } = -1;
        private double clipStartDspTime;
        private double nextClipDspTime;
        private float cumulativeOffset;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            sourceA = gameObject.AddComponent<AudioSource>();
            sourceB = gameObject.AddComponent<AudioSource>();
            foreach (var src in new[] { sourceA, sourceB })
            {
                src.loop = false;
                src.playOnAwake = false;
            }
            activeSource = sourceA;
        }

        public void StartMusic()
        {
            if (IsPlaying) return;
            if (songClips == null || songClips.Length == 0)
            {
                Debug.LogWarning("[Music] No song clips assigned!");
                return;
            }

            IsPlaying = true;
            CurrentPhase = MusicPhase.Playing;
            CurrentClipIndex = 0;
            cumulativeOffset = 0f;

            double startAt = AudioSettings.dspTime + 0.05;
            clipStartDspTime = startAt;

            // Play first clip
            sourceA.clip = songClips[0];
            sourceA.PlayScheduled(startAt);
            activeSource = sourceA;
            nextClipDspTime = startAt + songClips[0].length;

            // Pre-schedule second clip for gapless playback
            if (songClips.Length > 1 && songClips[1] != null)
            {
                sourceB.clip = songClips[1];
                sourceB.PlayScheduled(nextClipDspTime);
            }

            Debug.Log($"[Music] Song started: {songClips.Length} clips.");
        }

        public void StopMusic()
        {
            sourceA.Stop();
            sourceB.Stop();
            IsPlaying = false;
            CurrentPhase = MusicPhase.Stopped;
            SongTime = 0f;
            CurrentClipIndex = -1;
        }

        void Update()
        {
            if (!IsPlaying || songClips == null || CurrentClipIndex < 0) return;

            double dspNow = AudioSettings.dspTime;
            SongTime = cumulativeOffset + Mathf.Max(0f, (float)(dspNow - clipStartDspTime));

            // Advance to next clip when current one finishes
            if (dspNow >= nextClipDspTime)
            {
                float prevLen = songClips[CurrentClipIndex] != null ? songClips[CurrentClipIndex].length : 0f;
                cumulativeOffset += prevLen;
                clipStartDspTime = nextClipDspTime;
                CurrentClipIndex++;

                if (CurrentClipIndex >= songClips.Length)
                {
                    Debug.Log("[Music] Song finished.");
                    IsPlaying = false;
                    CurrentPhase = MusicPhase.Stopped;
                    return;
                }

                // Swap active source (the new clip was already pre-scheduled)
                activeSource = (activeSource == sourceA) ? sourceB : sourceA;

                float curLen = songClips[CurrentClipIndex] != null ? songClips[CurrentClipIndex].length : 0f;
                nextClipDspTime += curLen;

                // Pre-schedule the clip after this one
                int nextIdx = CurrentClipIndex + 1;
                if (nextIdx < songClips.Length && songClips[nextIdx] != null)
                {
                    AudioSource nextSrc = (activeSource == sourceA) ? sourceB : sourceA;
                    nextSrc.clip = songClips[nextIdx];
                    nextSrc.PlayScheduled(nextClipDspTime);
                }

                Debug.Log($"[Music] Now playing clip {CurrentClipIndex}: {songClips[CurrentClipIndex]?.name}");
            }
        }

        public MusicPhase GetCurrentPhase() => CurrentPhase;
    }
}