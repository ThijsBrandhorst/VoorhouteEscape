using UnityEngine;
using SchoolEscape.UI;

namespace SchoolEscape.NPC
{
    /// <summary>Shows the supervisor's funny/strict comments as a banner when its behaviour changes.</summary>
    [AddComponentMenu("School Escape/NPC/Supervisor Barks")]
    public sealed class SupervisorBarks : MonoBehaviour
    {
        [SerializeField] private SupervisorBrain brain;
        [SerializeField] private SupervisorDialogue dialogue;
        [SerializeField] private SupervisorWarningUI warningUI;
        [SerializeField, Min(0f)] private float cooldown = 5f;
        [SerializeField] private Color textColor = new Color(1f, 0.92f, 0.6f);

        private float _nextAllowed;

        private void Awake()
        {
            if (brain == null) brain = GetComponent<SupervisorBrain>();
            if (warningUI == null) warningUI = FindFirstObjectByType<SupervisorWarningUI>();
        }

        private void OnEnable()
        {
            if (brain != null) brain.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            if (brain != null) brain.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(SupervisorStateKind from, SupervisorStateKind to)
        {
            if (dialogue == null || warningUI == null) return;

            switch (to)
            {
                case SupervisorStateKind.Chase: Say(BarkCategory.Spotted, true); break;
                case SupervisorStateKind.Suspicious: Say(BarkCategory.Noticed, false); break;
                case SupervisorStateKind.Investigate: Say(BarkCategory.Investigating, false); break;
                case SupervisorStateKind.Search: Say(from == SupervisorStateKind.Chase ? BarkCategory.GaveUp : BarkCategory.Searching, false); break;
                case SupervisorStateKind.Patrol:
                    if (from == SupervisorStateKind.Search || from == SupervisorStateKind.Investigate) Say(BarkCategory.GaveUp, false);
                    break;
            }
        }

        private void Say(BarkCategory category, bool force)
        {
            if (!force && Time.time < _nextAllowed) return;
            string line = dialogue.GetLine(category);
            if (string.IsNullOrEmpty(line)) return;
            _nextAllowed = Time.time + cooldown;
            warningUI.ShowWarning(line, dialogue.SpeakerName, textColor);
        }
    }
}
