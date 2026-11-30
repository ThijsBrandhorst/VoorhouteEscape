using UnityEngine;
using SchoolEscape.Interaction;
using SchoolEscape.UI;

namespace SchoolEscape.World
{
    /// <summary>A keypad built into the door itself: E opens the keypad screen.</summary>
    [AddComponentMenu("School Escape/Doors/Keypad Requirement")]
    public sealed class KeypadRequirement : UnlockRequirement, ICodeTarget
    {
        [Tooltip("Digits only, e.g. 4271.")]
        [SerializeField] private string code = "1234";
        [SerializeField] private string title = "CODESLOT";
        [Tooltip("Optional. Found automatically when empty.")]
        [SerializeField] private KeypadWindow window;

        public string CodeTitle => title;
        public int CodeLength => code.Length;

        private void Awake()
        {
            if (window == null) window = FindFirstObjectByType<KeypadWindow>();
        }

        public bool TrySubmitCode(string entered)
        {
            if (entered != code) return false;
            MarkSatisfied();
            return true;
        }

        public override string GetPrompt(PlayerInteractor who) => "Code invoeren";

        public override RequirementResult TryFulfil(PlayerInteractor who, out string feedback)
        {
            feedback = string.Empty;
            if (window == null)
            {
                Debug.LogError("KeypadRequirement: no KeypadWindow found. Add one to GameSystems.", this);
                feedback = "Dit slot is nog niet ingesteld.";
                return RequirementResult.NotSatisfied;
            }
            window.Show(this);
            return RequirementResult.InputRequested;
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(code) || !System.Text.RegularExpressions.Regex.IsMatch(code, @"^\d+$"))
                Debug.LogWarning("KeypadRequirement: code must contain digits only.", this);
        }
    }
}
