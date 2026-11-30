using System;
using UnityEngine;
using SchoolEscape.Interaction;

namespace SchoolEscape.World
{
    public enum RequirementResult { Satisfied, NotSatisfied, InputRequested }

    /// <summary>
    /// Base class for one unlocking condition of a door. Add as many requirement components
    /// to a DoorController object as you like; the door opens when ALL are satisfied.
    /// New mechanics = new subclass, the door never changes.
    /// </summary>
    public abstract class UnlockRequirement : MonoBehaviour
    {
        public event Action Satisfied;

        public bool IsSatisfied { get; private set; }

        /// <summary>Text after [E] while this requirement is not met.</summary>
        public abstract string GetPrompt(PlayerInteractor who);

        /// <summary>Called when the player presses E on the (locked) door.</summary>
        public abstract RequirementResult TryFulfil(PlayerInteractor who, out string feedback);

        protected void MarkSatisfied()
        {
            if (IsSatisfied) return;
            IsSatisfied = true;
            Satisfied?.Invoke();
        }
    }
}
