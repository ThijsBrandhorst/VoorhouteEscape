using System;
using UnityEngine;
using SchoolEscape.Core;
using SchoolEscape.Inventory;
using SchoolEscape.Puzzles;
using SchoolEscape.Stealth;

namespace SchoolEscape.Objectives
{
    /// <summary>One step of an objective. Pick a type and fill in the matching field.</summary>
    [Serializable]
    public sealed class ObjectiveRequirement
    {
        [SerializeField] private RequirementType type = RequirementType.SolvePuzzle;
        [Tooltip("Your own text for this step (Dutch). Empty = a text is made automatically.")]
        [SerializeField] private string customLabel = string.Empty;

        [Header("Solve Puzzle")]
        [SerializeField] private PuzzleDefinition puzzle;
        [Header("Collect Item")]
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int amount = 1;
        [Header("Reach Zone")]
        [Tooltip("The 'Zone Id' of a School Zone.")]
        [SerializeField] private string zoneId = string.Empty;
        [Header("Progression Flag")]
        [SerializeField] private string flagId = string.Empty;
        [Header("Event Raised")]
        [SerializeField] private GameEventChannel channel;

        public RequirementType Type => type;
        public PuzzleDefinition Puzzle => puzzle;
        public ItemDefinition Item => item;
        public string ZoneId => zoneId;
        public string FlagId => flagId;
        public GameEventChannel Channel => channel;
        public int Target => type == RequirementType.CollectItem ? Mathf.Max(1, amount) : 1;

        public string GetLabel(ZoneManager zones)
        {
            if (!string.IsNullOrWhiteSpace(customLabel)) return customLabel;
            switch (type)
            {
                case RequirementType.SolvePuzzle:
                    return puzzle != null ? "Los de opdracht op: " + puzzle.Title : "Los een opdracht op";
                case RequirementType.CollectItem:
                    return item != null ? "Vind: " + item.DisplayName : "Vind een voorwerp";
                case RequirementType.ReachZone:
                    SchoolZone zone = zones != null ? zones.FindZone(zoneId) : null;
                    return "Ga naar: " + (zone != null ? zone.DisplayName : zoneId);
                default:
                    return "Voltooi de taak";
            }
        }

        // Factories (used by the sample creator and by tools)
        public static ObjectiveRequirement ForPuzzle(PuzzleDefinition p, string label = "")
            => new ObjectiveRequirement { type = RequirementType.SolvePuzzle, puzzle = p, customLabel = label };

        public static ObjectiveRequirement ForItem(ItemDefinition i, int count = 1, string label = "")
            => new ObjectiveRequirement { type = RequirementType.CollectItem, item = i, amount = count, customLabel = label };

        public static ObjectiveRequirement ForZone(string id, string label = "")
            => new ObjectiveRequirement { type = RequirementType.ReachZone, zoneId = id, customLabel = label };

        public static ObjectiveRequirement ForFlag(string id, string label)
            => new ObjectiveRequirement { type = RequirementType.ProgressionFlag, flagId = id, customLabel = label };

        public static ObjectiveRequirement ForEvent(GameEventChannel c, string label)
            => new ObjectiveRequirement { type = RequirementType.EventRaised, channel = c, customLabel = label };
    }
}
