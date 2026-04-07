using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;

namespace RhythmGame.Fishing
{
    public class FishingManager : MonoBehaviour
    {
        public static FishingManager Instance { get; private set; }

        [Header("References")]
        public Core.ScoreManager scoreManager;
        public PinkBarController pinkBar;
        public Transform circleCenter;
        public Transform fishSpawnParent;

        [Header("Fish Prefabs (easy → hard)")]
        public GameObject tealPrefab;
        public GameObject butterPrefab;
        public GameObject charliePrefab;
        public GameObject orangePrefab;
        public GameObject speedyMcFastPrefab;

        [Header("UI")]
        public GameObject fishingUIRoot;
        public Animator fishingUIAnimator;
        public TMP_Text resultMessageText;
        public float resultMessageDuration = 1.2f;

        [Header("Spin Mouse Prompt")]
        public GameObject spinMousePrompt;
        public float promptPopDuration = 0.35f;

        [Header("Settings")]
        public float spawnAngleVariance = 180f;

        [Header("Spawn Timing (scales with song progress)")]
        public float earlyDelay  = 15f;   // delay between fish at the start
        public float lateDelay   = 4f;    // delay between fish near the end
        [Range(0f, 1f)]
        public float stopAtProgress = 0.92f; // stop spawning fish at this song progress (0.92 ≈ halfway through phase 4)

        [Header("Music Reference")]
        public Music.MusicLoopController musicController;

        public bool IsActive { get; private set; } = false;
        public bool AllFishDone { get; private set; } = false;
        public int FishCaughtCount { get; private set; } = 0;
        public int TotalFishSpawned { get; private set; } = 0;

        private FishController currentFish;
        private Coroutine resultMessageCoroutine;
        private Coroutine promptCoroutine;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (spinMousePrompt != null) spinMousePrompt.SetActive(false);
        }

        // Fixed fish order that cycles: Butter → Speedy → Orange → Charlie → Teal → repeat
        private (FishPatternType pattern, GameObject prefab)[] fishOrder;
        private int fishIndex = 0;

        public void Activate()
        {
            if (IsActive) return;
            IsActive = true;
            AllFishDone = false;
            FishCaughtCount = 0;
            TotalFishSpawned = 0;
            fishIndex = 0;
            gameObject.SetActive(true);

            fishOrder = new (FishPatternType, GameObject)[]
            {
                (FishPatternType.Butter,       butterPrefab),
                (FishPatternType.SpeedyMcFast, speedyMcFastPrefab),
                (FishPatternType.Orange,       orangePrefab),
                (FishPatternType.Charlie,      charliePrefab),
                (FishPatternType.Teal,         tealPrefab),
            };

            StartCoroutine(RunFishingSequence());
        }

        public void StopSpawning()
        {
            IsActive = false;
            StopAllCoroutines();

            if (currentFish != null)
            {
                currentFish.ForceStop();
                Destroy(currentFish.gameObject);
                currentFish = null;
            }

            if (spinMousePrompt != null) spinMousePrompt.SetActive(false);
        }

        public void Deactivate()
        {
            if (!IsActive) return;
            IsActive = false;

            if (currentFish != null)
            {
                currentFish.ForceStop();
                Destroy(currentFish.gameObject);
                currentFish = null;
            }

            if (fishingUIRoot != null) fishingUIRoot.SetActive(false);
            if (spinMousePrompt != null) spinMousePrompt.SetActive(false);
        }

        IEnumerator RunFishingSequence()
        {
            yield return StartCoroutine(ShowFishingUI());

            // Keep spawning fish until we hit the progress cutoff, cycling through the list
            while (IsActive && musicController != null && musicController.IsPlaying
                   && musicController.Progress < stopAtProgress)
            {
                float progress = musicController.Progress; // 0 → 1

                // Delay shrinks as song progresses: earlyDelay → lateDelay
                float baseDelay = Mathf.Lerp(earlyDelay, lateDelay, progress);
                float delay = baseDelay * Random.Range(0.7f, 1.3f); // ±30% variance
                Debug.Log($"[Fishing] Next fish in {delay:F1}s (progress={progress:P0})");
                yield return new WaitForSeconds(delay);

                if (!IsActive || !musicController.IsPlaying
                    || musicController.Progress >= stopAtProgress) break;

                // Cycle through fixed order: Butter → Speedy → Orange → Charlie → Teal → repeat
                var pick = fishOrder[fishIndex % fishOrder.Length];
                fishIndex++;
                yield return StartCoroutine(SpawnAndRunFish(pick.pattern, pick.prefab));
            }

            AllFishDone = true;
            Debug.Log($"[Fishing] Fishing done! Caught {FishCaughtCount}/{TotalFishSpawned}.");
        }

        IEnumerator ShowFishingUI()
        {
            if (fishingUIRoot == null) yield break;
            fishingUIRoot.SetActive(true);
            if (fishingUIAnimator != null)
            {
                fishingUIAnimator.SetTrigger("Spawn");
                yield return new WaitForSeconds(0.6f);
            }
        }

        IEnumerator SpawnAndRunFish(FishPatternType patternType, GameObject prefab)
        {
            if (circleCenter == null) yield break;

            float startAngle = Random.Range(-spawnAngleVariance * 0.5f, spawnAngleVariance * 0.5f);

            FishPatternData pattern = FishPatternFactory.CreatePattern(patternType, startAngle);
            ScalePatternToRadius(pattern, pinkBar != null ? pinkBar.circleRadius : 1f);

            if (prefab == null)
            {
                Debug.LogError($"[FishingManager] No prefab assigned for pattern {patternType}");
                yield break;
            }

            GameObject fishGO = Instantiate(prefab, circleCenter.position, Quaternion.identity, fishSpawnParent);
            currentFish = fishGO.GetComponent<FishController>();

            if (currentFish == null)
            {
                Debug.LogError("[FishingManager] Fish prefab is missing FishController component.");
                Destroy(fishGO);
                yield break;
            }

            TotalFishSpawned++;
            Debug.Log($"[Fishing] Spawned {patternType} (#{TotalFishSpawned})");

            // Show "spin mouse to catch" prompt
            ShowPrompt();

            FishResult result = FishResult.None;
            currentFish.OnFishResult += (r, f) => result = r;
            currentFish.Spawn(pattern, circleCenter, pinkBar, startAngle);

            yield return new WaitUntil(() => result != FishResult.None);

            // Hide prompt when fish is done
            HidePrompt();

            HandleFishResult(result, patternType);
            currentFish = null;
        }

        void HandleFishResult(FishResult result, FishPatternType patternType)
        {
            if (result == FishResult.Caught)
            {
                FishCaughtCount++;
                ShowResultMessage("CAUGHT!", Color.cyan);
                Debug.Log($"[Fishing] {patternType} caught! ({FishCaughtCount}/5)");
            }
            else
            {
                ShowResultMessage("MISSED!", Color.red);
                Debug.Log($"[Fishing] {patternType} escaped!");
            }
        }

        void ShowResultMessage(string msg, Color color)
        {
            if (resultMessageText == null) return;
            if (resultMessageCoroutine != null) StopCoroutine(resultMessageCoroutine);
            resultMessageCoroutine = StartCoroutine(DisplayMessage(msg, color));
        }

        IEnumerator DisplayMessage(string msg, Color color)
        {
            resultMessageText.text = msg;
            resultMessageText.color = color;
            resultMessageText.gameObject.SetActive(true);
            yield return new WaitForSeconds(resultMessageDuration);
            resultMessageText.gameObject.SetActive(false);
        }

        // ── Spin Mouse Prompt Animation ─────────────────────────────────

        void ShowPrompt()
        {
            if (spinMousePrompt == null) return;
            if (promptCoroutine != null) StopCoroutine(promptCoroutine);
            spinMousePrompt.SetActive(true);
            promptCoroutine = StartCoroutine(PopIn(spinMousePrompt.transform));
        }

        void HidePrompt()
        {
            if (spinMousePrompt == null) return;
            if (promptCoroutine != null) StopCoroutine(promptCoroutine);
            promptCoroutine = StartCoroutine(PopOut(spinMousePrompt.transform));
        }

        IEnumerator PopIn(Transform t)
        {
            float elapsed = 0f;
            t.localScale = Vector3.zero;
            while (elapsed < promptPopDuration)
            {
                elapsed += Time.deltaTime;
                float norm = Mathf.Clamp01(elapsed / promptPopDuration);
                // Overshoot ease: goes to ~1.15 then settles to 1
                float ease = 1f + (0.3f * Mathf.Sin(norm * Mathf.PI)) * (1f - norm) + norm - 1f;
                float scale = Mathf.LerpUnclamped(0f, 1f, BounceEaseOut(norm));
                t.localScale = Vector3.one * scale;
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        IEnumerator PopOut(Transform t)
        {
            float elapsed = 0f;
            Vector3 startScale = t.localScale;
            float halfDur = promptPopDuration * 0.5f;
            while (elapsed < halfDur)
            {
                elapsed += Time.deltaTime;
                float norm = Mathf.Clamp01(elapsed / halfDur);
                t.localScale = Vector3.Lerp(startScale, Vector3.zero, norm * norm);
                yield return null;
            }
            t.localScale = Vector3.zero;
            spinMousePrompt.SetActive(false);
        }

        static float BounceEaseOut(float t)
        {
            // Cute overshoot bounce: peaks at ~1.15 then settles
            if (t < 0.6f)
                return (t / 0.6f) * (t / 0.6f) * 1.2f;
            float decay = (t - 0.6f) / 0.4f;
            return 1.2f - 0.2f * (decay * decay * (3f - 2f * decay) / 1f);
        }

        void ScalePatternToRadius(FishPatternData pattern, float targetRadius)
        {
            foreach (var wp in pattern.waypoints)
                wp.radius *= targetRadius;
        }
    }
}
