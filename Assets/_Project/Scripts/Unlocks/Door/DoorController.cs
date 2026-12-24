using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using SchoolEscape.Audio;
using SchoolEscape.Core;
using SchoolEscape.Interaction;

namespace SchoolEscape.World {
    public enum DoorOpenMode { Rotate, Slide, Disappear }

    /// <summary>
    /// A reusable door / barricade / gate / hatch. Add UnlockRequirement components
    /// (Item, Puzzle, Event, Keypad...) to the same object to lock it.
    /// No requirements = an ordinary unlocked door.
    ///   Rotate    : swings around the pivot of "Moving Part" (door hinge).
    ///   Slide     : slides by "Open Offset".
    ///   Disappear : shrinks and disappears (barricade, boxes, rubble).
    /// Put this on the object that is the PARENT of the collider (or the same object).
    /// </summary>
    [AddComponentMenu("School Escape/Door")]
    public sealed class DoorController : InteractableBase {
        [Header("Movement")]
        [Tooltip("The part that moves. Empty = this object. For hinged doors this object's pivot must be at the hinge.")]
        [SerializeField] private Transform movingPart;
        [SerializeField] private DoorOpenMode openMode = DoorOpenMode.Rotate;
        [Tooltip("Rotate mode: local rotation added when open, e.g. (0, 90, 0).")]
        [SerializeField] private Vector3 openRotation = new Vector3(0f, 90f, 0f);
        [Tooltip("Slide mode: local offset when open.")]
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 0f, 1f);
        [SerializeField, Min(0.05f)] private float duration = 0.8f;

        [Header("Behaviour")]
        [Tooltip("When the player unlocks it by pressing E, also open it immediately.")]
        [SerializeField] private bool openWhenUnlocked = true;
        [Tooltip("When unlocked by something else (keypad on the wall, puzzle...), open by itself.")]
        [SerializeField] private bool openOnRemoteUnlock;
        [SerializeField] private bool canClose = true;
        [SerializeField] private bool autoClose;
        [SerializeField, Min(0.5f)] private float autoCloseDelay = 4f;
        [SerializeField] private string closePrompt = "Deur sluiten";

        [Header("Audio (optional)")]
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;
        [SerializeField] private AudioClip lockedClip;
        [SerializeField] private AudioClip unlockClip;

        [Header("NavMesh (optional)")]
        [Tooltip("A NavMeshObstacle (Carve on) that blocks the supervisor while the door is locked. It is switched off when the door unlocks.")]
        [SerializeField] private NavMeshObstacle blockNavMeshWhileLocked;

        [Header("Progress channels (optional, for objectives)")]
        [Tooltip("Raised when the door is unlocked.")]
        [SerializeField] private GameEventChannel unlockedChannel;
        [Tooltip("Raised when the door has opened. Give your exit door a channel and use it in an objective.")]
        [SerializeField] private GameEventChannel openedChannel;

        [Header("Events")]
        [SerializeField] private UnityEvent onUnlocked;
        [SerializeField] private UnityEvent onOpened;
        [SerializeField] private UnityEvent onClosed;

        private UnlockRequirement[] _requirements;
        private Vector3 _closedPosition, _closedScale;
        private Quaternion _closedRotation;
        private bool _unlocked, _isOpen, _busy, _handlingInteract;
        private Coroutine _routine;

        public bool IsUnlocked => _unlocked;
        public bool IsOpen => _isOpen;

        private void Awake() {
            if (movingPart == null) movingPart = transform;
            _requirements = GetComponents<UnlockRequirement>();
            _closedPosition = movingPart.localPosition;
            _closedRotation = movingPart.localRotation;
            _closedScale = movingPart.localScale;
            _unlocked = AllSatisfied();
            if (blockNavMeshWhileLocked != null) blockNavMeshWhileLocked.enabled = !_unlocked;
            WarnIfStaticBatched();
        }

        private void OnEnable() {
            if (_requirements == null) return;
            foreach (UnlockRequirement r in _requirements) r.Satisfied += OnRequirementSatisfied;
        }

        private void OnDisable() {
            if (_requirements == null) return;
            foreach (UnlockRequirement r in _requirements) if (r != null) r.Satisfied -= OnRequirementSatisfied;
        }

        private bool AllSatisfied() {
            foreach (UnlockRequirement r in _requirements) if (!r.IsSatisfied) return false;
            return true;
        }

        // ---------------------------------------------------------------- IInteractable

        public override bool CanInteract(PlayerInteractor interactor) {
            if (!base.CanInteract(interactor) || _busy) return false;
            return !_isOpen || (canClose && openMode != DoorOpenMode.Disappear);
        }

        public override string GetPrompt(PlayerInteractor interactor) {
            if (!_unlocked) {
                foreach (UnlockRequirement r in _requirements)
                    if (!r.IsSatisfied) return r.GetPrompt(interactor);
            }
            if (_isOpen) return closePrompt;
            if (!string.IsNullOrEmpty(prompt)) return prompt;
            return openMode == DoorOpenMode.Disappear ? "Weghalen" : "Deur openen";
        }

        public override void Interact(PlayerInteractor interactor) {
            if (_unlocked) {
                if (_isOpen) Close(); else Open();
                return;
            }

            _handlingInteract = true;
            try {
                foreach (UnlockRequirement r in _requirements) {
                    if (r.IsSatisfied) continue;
                    RequirementResult result = r.TryFulfil(interactor, out string feedback);
                    if (result == RequirementResult.InputRequested) return;
                    if (result == RequirementResult.NotSatisfied) {
                        interactor.ShowFeedback(feedback);
                        PlaySound(lockedClip, SoundId.DoorLocked);
                        return;
                    }
                    if (!string.IsNullOrEmpty(feedback)) interactor.ShowFeedback(feedback);
                }
                if (AllSatisfied()) Unlock(openWhenUnlocked);
            } finally {
                _handlingInteract = false;
            }
        }

        // ---------------------------------------------------------------- State

        private void OnRequirementSatisfied() {
            if (_handlingInteract || _unlocked) return;
            if (AllSatisfied()) Unlock(openOnRemoteUnlock);
        }

        private void Unlock(bool openNow) {
            if (_unlocked) return;
            _unlocked = true;
            if (blockNavMeshWhileLocked != null) blockNavMeshWhileLocked.enabled = false;
            PlaySound(unlockClip, SoundId.DoorUnlock);
            onUnlocked?.Invoke();
            if (unlockedChannel != null) unlockedChannel.Raise();
            if (openNow) Open();
        }

        public void Open() {
            if (!_unlocked || _isOpen || _busy) return;
            StartRoutine(OpenRoutine());
        }

        public void Close() {
            if (!_isOpen || _busy || !canClose || openMode == DoorOpenMode.Disappear) return;
            StartRoutine(CloseRoutine());
        }

        private void StartRoutine(IEnumerator routine) {
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(routine);
        }

        private IEnumerator OpenRoutine() {
            _busy = true;
            PlaySound(openClip, openMode == DoorOpenMode.Disappear ? SoundId.BarricadeBreak : SoundId.DoorOpen);
            yield return Animate(0f, 1f);

            _isOpen = true;
            _busy = false;
            onOpened?.Invoke();
            if (openedChannel != null) openedChannel.Raise();

            if (openMode == DoorOpenMode.Disappear) {
                movingPart.gameObject.SetActive(false);
                yield break;
            }

            if (autoClose) {
                yield return new WaitForSeconds(autoCloseDelay);
                if (_isOpen) yield return CloseRoutine();
            }
        }

        private IEnumerator CloseRoutine() {
            _busy = true;
            PlaySound(closeClip, SoundId.DoorClose);
            yield return Animate(1f, 0f);
            _isOpen = false;
            _busy = false;
            onClosed?.Invoke();
        }

        private IEnumerator Animate(float from, float to) {
            float t = 0f;
            while (t < 1f) {
                t += Time.deltaTime / duration;
                Apply(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t))));
                yield return null;
            }
            Apply(to);
        }

        private void Apply(float k) {
            switch (openMode) {
                case DoorOpenMode.Rotate:
                    movingPart.localRotation = _closedRotation * Quaternion.Euler(openRotation * k);
                    break;
                case DoorOpenMode.Slide:
                    movingPart.localPosition = _closedPosition + openOffset * k;
                    break;
                case DoorOpenMode.Disappear:
                    movingPart.localScale = Vector3.Lerp(_closedScale, Vector3.zero, k);
                    break;
            }
        }

        // A door with the "Static" flag is merged into a static batch at play time: its collider moves but its
        // rendered mesh does not. Untick Static (Batching Static) on the door and all its children.
        private void WarnIfStaticBatched() {
            foreach (Renderer r in movingPart.GetComponentsInChildren<Renderer>(true)) {
                if (!r.isPartOfStaticBatch) continue;
                Debug.LogError($"DoorController '{name}': the model '{r.name}' is static batched, so it cannot move (only its collider does). " +
                               "Untick 'Static' / 'Batching Static' on the door object and its children. " +
                               "In the editor you can also right-click this component > 'Fix: make door non-static'.", this);
                break;
            }
        }

#if UNITY_EDITOR
        // Runs when the component is added or changed in the editor: clears 'Batching Static' on the door and its
        // children (other static flags such as baked lighting are kept) so the door model can actually move.
        private void OnValidate() {
            if (Application.isPlaying) return;
            UnityEditor.EditorApplication.delayCall += RemoveBatchingStatic;
        }

        private void RemoveBatchingStatic() {
            if (this == null || Application.isPlaying) return;
            Transform root = movingPart != null ? movingPart : transform;
            bool changed = false;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) {
                UnityEditor.StaticEditorFlags flags = UnityEditor.GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                if ((flags & UnityEditor.StaticEditorFlags.BatchingStatic) == 0) continue;
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags & ~UnityEditor.StaticEditorFlags.BatchingStatic);
                UnityEditor.EditorUtility.SetDirty(t.gameObject);
                changed = true;
            }
            if (changed) Debug.Log($"DoorController '{name}': 'Batching Static' was turned off on the door so its model can move.", this);
        }

        [ContextMenu("Fix: make door non-static")]
        private void FixStatic() {
            foreach (Transform t in GetComponentsInChildren<Transform>(true)) {
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                UnityEditor.EditorUtility.SetDirty(t.gameObject);
            }
            Debug.Log($"DoorController '{name}': door and children are now non-static.", this);
        }
#endif

        // A clip assigned on this door wins; otherwise the sound comes from the Audio Library.
        private void PlaySound(AudioClip clip, SoundId fallback) {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);
            else AudioManager.PlayAt(fallback, transform.position + Vector3.up);
        }
    }
}