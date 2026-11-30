using UnityEngine;
using UnityEngine.Events;
using SchoolEscape.Core;
using SchoolEscape.Interaction;
using SchoolEscape.UI;

namespace SchoolEscape.World
{
    /// <summary>
    /// A wall keypad. A correct code raises a GameEventChannel / UnityEvent.
    /// Connect a door with an Event Requirement on the same channel.
    /// </summary>
    [AddComponentMenu("School Escape/Keypad Station")]
    public sealed class KeypadStation : InteractableBase, ICodeTarget
    {
        [Tooltip("Digits only, e.g. 4271.")]
        [SerializeField] private string code = "1234";
        [SerializeField] private string title = "CODESLOT";
        [SerializeField] private KeypadWindow window;
        [Tooltip("Raised when the correct code is entered.")]
        [SerializeField] private GameEventChannel onCorrectChannel;
        [SerializeField] private UnityEvent onCorrect;
        [SerializeField] private bool disableAfterSolved = true;
        [SerializeField] private string solvedPrompt = "Code al ingevoerd";

        private bool _solved;

        public string CodeTitle => title;
        public int CodeLength => code.Length;

        private void Awake()
        {
            if (window == null) window = FindFirstObjectByType<KeypadWindow>();
            if (window == null) Debug.LogError("KeypadStation: no KeypadWindow in the scene. Add one to GameSystems.", this);
        }

        public bool TrySubmitCode(string entered)
        {
            if (entered != code) return false;
            _solved = true;
            if (onCorrectChannel != null) onCorrectChannel.Raise();
            onCorrect?.Invoke();
            return true;
        }

        public override bool CanInteract(PlayerInteractor interactor)
            => base.CanInteract(interactor) && window != null && !(_solved && disableAfterSolved);

        public override string GetPrompt(PlayerInteractor interactor)
        {
            if (_solved && disableAfterSolved) return solvedPrompt;
            return string.IsNullOrEmpty(prompt) ? "Code invoeren" : prompt;
        }

        public override void Interact(PlayerInteractor interactor) => window.Show(this);

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(code) || !System.Text.RegularExpressions.Regex.IsMatch(code, @"^\d+$"))
                Debug.LogWarning("KeypadStation: code must contain digits only.", this);
        }
    }
}
