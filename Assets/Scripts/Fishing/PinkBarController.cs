using UnityEngine;
using UInput = UnityEngine.Input;

namespace RhythmGame.Fishing
{
    /// <summary>
    /// A dot that rides along the fishing circle.  The player spins their
    /// mouse in a circle and the dot follows at the same angle, always
    /// locked to the circle edge.  The dot must overlap the fish to score hits.
    /// </summary>
    public class PinkBarController : MonoBehaviour
    {
        [Header("References")]
        public Camera gameCamera;
        public Transform circleCenter;

        [Header("Settings")]
        public float circleRadius = 1.582f;

        [Header("Dot Visuals")]
        [Tooltip("Optional transform for the dot. Auto-created if null.")]
        public Transform dotObject;
        public Color dotColor = new Color(1f, 0.3f, 0.6f, 1f);
        public float dotScale = 0.7f;

        // Current state
        public float DotAngle { get; private set; } = 0f;
        public Vector3 DotWorldPosition { get; private set; }

        // ─── Lifecycle ──────────────────────────────────────────────────────────

        void Start()
        {
            ValidateDotVisual();

            // Make sure the dot renders in front of other sprites
            if (dotObject != null)
            {
                SpriteRenderer sr = dotObject.GetComponent<SpriteRenderer>();
                if (sr != null)
                    sr.sortingOrder = 10;
            }
        }

        void Update()
        {
            if (gameCamera == null || circleCenter == null) return;

            // Convert mouse screen pos to world pos on the same Z plane as the circle
            float targetZ = circleCenter.position.z;
            float distToPlane = Mathf.Abs(gameCamera.transform.position.z - targetZ);
            Vector3 mouseScreen = UInput.mousePosition;
            mouseScreen.z = distToPlane;
            Vector3 mouseWorld = gameCamera.ScreenToWorldPoint(mouseScreen);

            // Compute angle from circle center to mouse
            Vector3 dir = mouseWorld - circleCenter.position;
            DotAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            // Place the dot on the circle edge at that angle
            float rad = DotAngle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(rad) * circleRadius, Mathf.Sin(rad) * circleRadius, 0f);
            DotWorldPosition = circleCenter.position + offset;

            // Update visual
            if (dotObject != null)
                dotObject.position = DotWorldPosition;
        }

        // ─── Collision helpers (used by FishController) ─────────────────────────

        public bool IsNearPosition(Vector3 worldPos, float hitRadius = 0.5f)
        {
            return Vector3.Distance(DotWorldPosition, worldPos) <= hitRadius;
        }

        // Legacy method kept for compatibility
        public bool ContainsAngle(float angle) => false;

        // ─── Visual validation ──────────────────────────────────────────────────

        void ValidateDotVisual()
        {
            if (dotObject == null)
                Debug.LogWarning("[PinkBarController] Dot Object is not assigned! Drag a GameObject with your sprite into the Dot Object field in the Inspector.");
        }

        // ─── Gizmos ────────────────────────────────────────────────────────────

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.6f, 0.6f);
            Gizmos.DrawWireSphere(DotWorldPosition, 0.3f);
        }
    }
}
