using UnityEngine;
using SchoolEscape.Interaction;
using SchoolEscape.Inventory;

namespace SchoolEscape.World
{
    /// <summary>Needs an item: a key for a lock, a hammer for a barricade, a crowbar for a crate...</summary>
    [AddComponentMenu("School Escape/Doors/Item Requirement")]
    public sealed class ItemRequirement : UnlockRequirement
    {
        public enum ConsumeMode { FollowItem, Always, Never }

        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int amount = 1;
        [Tooltip("The item must be SELECTED in the hotbar (in the hand). Use for tools like a hammer.")]
        [SerializeField] private bool mustBeHeld;
        [Tooltip("FollowItem = the item's 'Is Consumable' setting decides.")]
        [SerializeField] private ConsumeMode consume = ConsumeMode.FollowItem;
        [Tooltip("Optional custom message when the player does not have the item.")]
        [SerializeField] private string missingMessage = string.Empty;
        [SerializeField] private string promptWhenReady = "Ontgrendelen";
        [SerializeField] private string promptWhenMissing = "Op slot";

        public override string GetPrompt(PlayerInteractor who)
        {
            PlayerInventory inv = who.Inventory;
            bool ready = item != null && inv != null && inv.HasItem(item.ItemId, amount);
            return ready ? promptWhenReady : promptWhenMissing;
        }

        public override RequirementResult TryFulfil(PlayerInteractor who, out string feedback)
        {
            feedback = string.Empty;
            PlayerInventory inv = who.Inventory;
            if (item == null || inv == null)
            {
                Debug.LogError("ItemRequirement: item or player inventory is missing.", this);
                feedback = "Dit slot is nog niet ingesteld.";
                return RequirementResult.NotSatisfied;
            }

            if (!inv.HasItem(item.ItemId, amount))
            {
                feedback = string.IsNullOrWhiteSpace(missingMessage) ? $"Je hebt {item.DisplayName} nodig." : missingMessage;
                return RequirementResult.NotSatisfied;
            }

            if (mustBeHeld && !inv.IsHolding(item.ItemId))
            {
                feedback = $"Pak {item.DisplayName} in je hand (kies het vakje met de cijfertoetsen).";
                return RequirementResult.NotSatisfied;
            }

            bool use = consume == ConsumeMode.Always || (consume == ConsumeMode.FollowItem && item.IsConsumable);
            if (use) inv.RemoveItem(item.ItemId, amount);

            feedback = $"Je gebruikt {item.DisplayName}.";
            MarkSatisfied();
            return RequirementResult.Satisfied;
        }
    }
}
