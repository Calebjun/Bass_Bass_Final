using UnityEngine;
using System.Collections;
using UInput = UnityEngine.Input;

namespace RhythmGame.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public enum GameState { WaitingForInput, Playing, Paused, GameOver }
        public GameState State { get; private set; } = GameState.WaitingForInput;

        [Header("References")]
        public ScoreManager                  scoreManager;
        public Music.MusicLoopController     musicController;
        public NoteSpawner                   noteSpawner;
        public HitDetector                   hitDetector;
        public HitFeedbackManager            feedbackManager;
        public Fishing.FishingManager        fishingManager;

        [Header("UI")]
        public UI.PressAnyKeyDisplay         pressAnyKeyDisplay;
        public GameObject                    gameOverPanel;
        public UI.EndScreenController        endScreenController;

        private bool fishingActivated = false;
        private bool songEndTriggered = false;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            State = GameState.WaitingForInput;
            pressAnyKeyDisplay?.Show();
            if (scoreManager != null)
                scoreManager.OnBarFillChanged += OnBarFillChanged;
        }

        void OnDestroy()
        {
            if (scoreManager != null)
                scoreManager.OnBarFillChanged -= OnBarFillChanged;
        }



        void StartGame()
        {
            State = GameState.Playing;
            fishingActivated = false;
            songEndTriggered = false;
            pressAnyKeyDisplay?.Hide();
            scoreManager?.Reset();
            noteSpawner?.StartSong();
            musicController?.StartMusic();
        }

        void OnBarFillChanged(float fill)
        {
            // Fishing is now triggered by music phase change, not bar fill directly
        }

        void Update()
        {
            if (State == GameState.WaitingForInput)
            {
                if (UInput.anyKeyDown) StartGame();
            }
            else if (State == GameState.Playing || State == GameState.Paused)
            {
                if (UInput.GetKeyDown(KeyCode.Escape))
                {
                    if (State == GameState.Playing) PauseGame();
                    else ResumeGame();
                }
            }

            // Activate fishing when phase 2 starts (clip index 2 = phase 2)
            if (!fishingActivated
                && State == GameState.Playing
                && fishingManager != null
                && musicController != null
                && musicController.CurrentClipIndex >= 2)
            {
                fishingActivated = true;
                fishingManager.gameObject.SetActive(true);
                fishingManager.Activate();
            }

            // Detect song end and trigger ending sequence
            if (!songEndTriggered
                && State == GameState.Playing
                && musicController != null
                && !musicController.IsPlaying
                && musicController.CurrentClipIndex >= 0)
            {
                songEndTriggered = true;
                EndGame();
            }
        }

        public void PauseGame()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            Time.timeScale = 0f;
            musicController?.GetComponent<AudioSource>()?.Pause();
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            State = GameState.Playing;
            Time.timeScale = 1f;
            musicController?.GetComponent<AudioSource>()?.UnPause();
        }

        public void EndGame()
        {
            if (State == GameState.GameOver) return;
            State = GameState.GameOver;
            fishingManager?.StopSpawning();
            noteSpawner?.StopSong();

            // Trigger ending screen slide-in
            if (endScreenController != null)
                endScreenController.Play();
            else
                StartCoroutine(FallbackGameOver());
        }

        public void RestartToWaiting()
        {
            StopAllCoroutines();
            fishingManager?.Deactivate();
            noteSpawner?.StopSong();
            musicController?.StopMusic();
            scoreManager?.Reset();
            fishingActivated = false;
            songEndTriggered = false;
            State = GameState.WaitingForInput;
            pressAnyKeyDisplay?.Show();
        }

        IEnumerator FallbackGameOver()
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            yield return new WaitForSeconds(3f);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);

            scoreManager?.Reset();
            fishingActivated = false;
            songEndTriggered = false;
            State = GameState.WaitingForInput;
            pressAnyKeyDisplay?.Show();
        }
    }
}