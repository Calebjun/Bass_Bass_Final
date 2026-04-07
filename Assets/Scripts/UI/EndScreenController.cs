using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

namespace RhythmGame.UI
{
    /// <summary>
    /// Handles end-of-game sequence: ending screen slides into frame with 2 buttons.
    /// 
    /// Setup in Unity:
    /// 1. Create a panel called "EndingScreen" (your ending artwork + 2 buttons).
    ///    - Anchor it so it fills the screen.
    ///    - Add a "CreditsButton" and a second button (e.g. Retry / Main Menu).
    ///    - The panel starts inactive — this script handles activation and slide.
    /// 2. Create a panel called "CreditsPanel" (starts inactive).
    ///    - Add an Image child with your credits picture.
    ///    - Add a "CloseCreditsButton" to go back.
    /// 3. Assign all references on this component in the Inspector.
    /// </summary>
    public class EndScreenController : MonoBehaviour
    {
        [Header("Ending Screen")]
        public RectTransform endingScreen;     // the ending screen panel (RectTransform for sliding)
        public float slideDuration = 0.8f;     // how long the slide animation takes
        public float slideDelay    = 0.5f;     // delay before slide starts (brief pause after song ends)

        [Header("Slide Direction")]
        public SlideFrom slideFrom = SlideFrom.Bottom;

        [Header("Buttons")]
        public Button playButton;              // restarts the game
        public Button creditsButton;           // opens credits

        [Header("Credits")]
        public GameObject creditsPanel;        // panel with the credits image
        public Button closeCreditsButton;      // button to close credits and go back

        public enum SlideFrom { Top, Bottom, Left, Right }

        void Awake()
        {
            if (endingScreen != null) endingScreen.gameObject.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);

            if (playButton != null)
                playButton.onClick.AddListener(RestartGame);
            if (creditsButton != null)
                creditsButton.onClick.AddListener(ShowCredits);
            if (closeCreditsButton != null)
                closeCreditsButton.onClick.AddListener(HideCredits);
        }

        /// <summary>
        /// Call this to start the end sequence (slide ending screen into view).
        /// </summary>
        public void Play()
        {
            StartCoroutine(EndSequence());
        }

        IEnumerator EndSequence()
        {
            yield return new WaitForSecondsRealtime(slideDelay);

            if (endingScreen == null) yield break;

            endingScreen.gameObject.SetActive(true);

            // Calculate the off-screen start position
            Vector2 targetPos = Vector2.zero;
            Vector2 startPos  = GetOffScreenPosition();

            endingScreen.anchoredPosition = startPos;

            // Slide in with ease-out
            float elapsed = 0f;
            while (elapsed < slideDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / slideDuration);
                float ease = 1f - Mathf.Pow(1f - t, 3f); // cubic ease-out
                endingScreen.anchoredPosition = Vector2.Lerp(startPos, targetPos, ease);
                yield return null;
            }
            endingScreen.anchoredPosition = targetPos;
        }

        Vector2 GetOffScreenPosition()
        {
            // Get canvas size to know how far off-screen to place the panel
            Canvas canvas = endingScreen.GetComponentInParent<Canvas>();
            RectTransform canvasRect = canvas != null ? canvas.GetComponent<RectTransform>() : null;
            float w = canvasRect != null ? canvasRect.rect.width  : Screen.width;
            float h = canvasRect != null ? canvasRect.rect.height : Screen.height;

            switch (slideFrom)
            {
                case SlideFrom.Top:    return new Vector2(0f,  h);
                case SlideFrom.Bottom: return new Vector2(0f, -h);
                case SlideFrom.Left:   return new Vector2(-w,  0f);
                case SlideFrom.Right:  return new Vector2( w,  0f);
                default:               return new Vector2(0f, -h);
            }
        }

        void ShowCredits()
        {
            if (creditsPanel != null) creditsPanel.SetActive(true);
            if (endingScreen != null) endingScreen.gameObject.SetActive(false);
        }

        void HideCredits()
        {
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (endingScreen != null) endingScreen.gameObject.SetActive(true);
        }

        void RestartGame()
        {
            Time.timeScale = 1f;

            // Hide end screens
            if (endingScreen != null) endingScreen.gameObject.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);

            // Tell GameManager to reset to the start
            if (Core.GameManager.Instance != null)
                Core.GameManager.Instance.RestartToWaiting();
        }
    }
}
