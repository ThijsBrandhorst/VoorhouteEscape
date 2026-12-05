using System.Collections;
using UnityEngine;
using SchoolEscape.Player;
using SchoolEscape.UI;

namespace SchoolEscape.Stealth
{
    /// <summary>
    /// Child-friendly caught sequence: controls lock, the player looks at the supervisor who says a line,
    /// fade to black, the player is moved to the respawn point, suspicion is reset, fade back in.
    /// Nothing is taken from the player: items and solved puzzles are kept.
    /// Place on the "StealthSystems" object.
    /// </summary>
    [AddComponentMenu("School Escape/Stealth/Caught Player Handler")]
    public sealed class CaughtPlayerHandler : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SuspicionManager suspicion;
        [SerializeField] private PlayerControlLock controlLock;
        [SerializeField] private PlayerLook playerLook;
        [SerializeField] private PlayerStealthTarget player;
        [SerializeField] private CharacterController playerController;
        [SerializeField] private CaughtScreenUI screen;
        [Tooltip("Where the player ends up. Empty = where the player started the game.")]
        [SerializeField] private Transform respawnPoint;

        [Header("Dialogue (Dutch)")]
        [SerializeField] private string speakerName = "Toezichthouder";
        [SerializeField, TextArea(2, 3)] private string[] caughtLines =
        {
            "Hé, jij hoort hier helemaal niet te zijn! De school is al gesloten. Terug naar de aula!",
            "Er is hier niets voor jou te zoeken. Terug naar de aula, alsjeblieft."
        };

        [Header("Timing (seconds)")]
        [SerializeField, Min(0.5f)] private float lookAtSupervisorSeconds = 2.6f;
        [SerializeField, Min(30f)] private float lookTurnSpeed = 240f;
        [SerializeField, Min(0.1f)] private float fadeOutSeconds = 0.8f;
        [SerializeField, Min(0f)] private float blackHoldSeconds = 0.7f;
        [SerializeField, Min(0.1f)] private float fadeInSeconds = 0.9f;
        [Tooltip("Height of the supervisor the player looks at.")]
        [SerializeField, Min(0f)] private float lookAtHeight = 1.5f;

        private Vector3 _startPosition;
        private float _startYaw;
        private bool _running;

        public void SetRespawnPoint(Transform point) => respawnPoint = point;

        private void Awake()
        {
            if (suspicion == null) suspicion = FindFirstObjectByType<SuspicionManager>();
            if (controlLock == null) controlLock = FindFirstObjectByType<PlayerControlLock>();
            if (playerLook == null) playerLook = FindFirstObjectByType<PlayerLook>();
            if (player == null) player = FindFirstObjectByType<PlayerStealthTarget>();
            if (screen == null) screen = FindFirstObjectByType<CaughtScreenUI>();
            if (playerController == null && player != null) playerController = player.GetComponent<CharacterController>();

            if (suspicion == null || controlLock == null || playerLook == null || player == null || screen == null)
            {
                Debug.LogError("CaughtPlayerHandler: a reference is missing (Suspicion, Control Lock, Look, Player, Screen).", this);
                enabled = false;
                return;
            }
            _startPosition = player.Position;
            _startYaw = player.transform.eulerAngles.y;
        }

        private void OnEnable()
        {
            if (suspicion != null) suspicion.PlayerCaught += OnPlayerCaught;
        }

        private void OnDisable()
        {
            if (suspicion != null) suspicion.PlayerCaught -= OnPlayerCaught;
        }

        private void OnPlayerCaught()
        {
            if (!_running) StartCoroutine(CaughtSequence(suspicion.Catcher));
        }

        private IEnumerator CaughtSequence(Transform catcher)
        {
            _running = true;
            controlLock.AddLock(this);

            // A puzzle or keypad may be open: close it (the player keeps the progress).
            PuzzleWindow puzzle = FindFirstObjectByType<PuzzleWindow>();
            if (puzzle != null) puzzle.Close();
            KeypadWindow keypad = FindFirstObjectByType<KeypadWindow>();
            if (keypad != null) keypad.Close();

            string line = caughtLines != null && caughtLines.Length > 0 ? caughtLines[Random.Range(0, caughtLines.Length)] : string.Empty;
            screen.ShowDialogue(speakerName, line);

            // Look at the supervisor
            float t = 0f;
            while (t < lookAtSupervisorSeconds)
            {
                if (catcher != null) TurnTowards(catcher.position + Vector3.up * lookAtHeight, Time.unscaledDeltaTime);
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return screen.Fade(1f, fadeOutSeconds);

            MovePlayerToRespawn();
            suspicion.ResetSuspicion();
            suspicion.NotifyPlayerRespawned();

            yield return new WaitForSecondsRealtime(blackHoldSeconds);
            screen.HideDialogue();
            yield return screen.Fade(0f, fadeInSeconds);

            controlLock.RemoveLock(this);
            _running = false;
        }

        private void TurnTowards(Vector3 worldTarget, float dt)
        {
            Vector3 eye = player.DetectionPoint.position;
            Vector3 dir = worldTarget - eye;
            float flat = Mathf.Sqrt(dir.x * dir.x + dir.z * dir.z);
            float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float targetPitch = -Mathf.Atan2(dir.y, flat) * Mathf.Rad2Deg;

            float yaw = Mathf.MoveTowardsAngle(playerLook.Yaw, targetYaw, lookTurnSpeed * dt);
            float pitch = Mathf.MoveTowards(playerLook.Pitch, targetPitch, lookTurnSpeed * dt);
            playerLook.SetLookRotation(yaw, pitch);
        }

        private void MovePlayerToRespawn()
        {
            Vector3 position = respawnPoint != null ? respawnPoint.position : _startPosition;
            float yaw = respawnPoint != null ? respawnPoint.eulerAngles.y : _startYaw;

            bool wasEnabled = playerController != null && playerController.enabled;
            if (playerController != null) playerController.enabled = false;
            player.transform.position = position;
            if (playerController != null) playerController.enabled = wasEnabled;
            playerLook.SetLookRotation(yaw, 0f);
        }
    }
}
