using UnityEngine;
using SchoolEscape.Interaction;
using SchoolEscape.Puzzles;

namespace SchoolEscape.World
{
    /// <summary>Satisfied once a specific puzzle has been solved.</summary>
    [AddComponentMenu("School Escape/Doors/Puzzle Requirement")]
    public sealed class PuzzleRequirement : UnlockRequirement
    {
        [SerializeField] private PuzzleDefinition puzzle;
        [Tooltip("Optional. Found automatically when empty.")]
        [SerializeField] private PuzzleManager manager;
        [SerializeField] private string lockedPrompt = "Op slot";

        private void Awake()
        {
            if (manager == null) manager = FindFirstObjectByType<PuzzleManager>();
        }

        private void OnEnable()
        {
            if (manager != null) manager.PuzzleCompleted += OnPuzzleCompleted;
        }

        private void OnDisable()
        {
            if (manager != null) manager.PuzzleCompleted -= OnPuzzleCompleted;
        }

        private void Start()
        {
            if (manager != null && puzzle != null && manager.IsCompleted(puzzle.PuzzleId)) MarkSatisfied();
        }

        private void OnPuzzleCompleted(PuzzleDefinition completed)
        {
            if (completed == puzzle) MarkSatisfied();
        }

        public override string GetPrompt(PlayerInteractor who) => lockedPrompt;

        public override RequirementResult TryFulfil(PlayerInteractor who, out string feedback)
        {
            feedback = string.Empty;
            if (puzzle == null || manager == null)
            {
                Debug.LogError("PuzzleRequirement: puzzle or manager missing.", this);
                feedback = "Dit slot is nog niet ingesteld.";
                return RequirementResult.NotSatisfied;
            }
            if (manager.IsCompleted(puzzle.PuzzleId))
            {
                MarkSatisfied();
                return RequirementResult.Satisfied;
            }
            feedback = $"Los eerst de opdracht op: {puzzle.Title}.";
            return RequirementResult.NotSatisfied;
        }
    }
}
