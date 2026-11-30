using UnityEngine;
using SchoolEscape.Core;
using SchoolEscape.Interaction;

namespace SchoolEscape.World
{
    /// <summary>
    /// Satisfied when a GameEventChannel is raised. Connects remote things to a door:
    /// a keypad on the wall, a lever, a puzzle reward, a switch...
    /// </summary>
    [AddComponentMenu("School Escape/Doors/Event Requirement")]
    public sealed class EventRequirement : UnlockRequirement
    {
        [SerializeField] private GameEventChannel channel;
        [SerializeField] private string lockedMessage = "Deze deur zit op slot. Misschien opent iets anders hem.";
        [SerializeField] private string lockedPrompt = "Op slot";

        private void OnEnable()
        {
            if (channel != null) channel.Raised += MarkSatisfied;
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= MarkSatisfied;
        }

        public override string GetPrompt(PlayerInteractor who) => lockedPrompt;

        public override RequirementResult TryFulfil(PlayerInteractor who, out string feedback)
        {
            feedback = lockedMessage;
            return RequirementResult.NotSatisfied;
        }
    }
}
