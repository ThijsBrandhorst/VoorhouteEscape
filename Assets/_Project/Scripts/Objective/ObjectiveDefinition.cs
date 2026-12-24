using System.Collections.Generic;
using UnityEngine;
using SchoolEscape.Core;

namespace SchoolEscape.Objectives
{
    /// <summary>
    /// One goal of the game ("Vind de sleutel"). Create via Create > School Escape > Objectives > Objective,
    /// then add it to an Objective Chain. Fully data-driven.
    /// </summary>
    [CreateAssetMenu(fileName = "NewObjective", menuName = "School Escape/Objectives/Objective")]
    public sealed class ObjectiveDefinition : ScriptableObject
    {
        [Header("Text (Dutch, keep it short and clear for children)")]
        [Tooltip("Unique ID. Defaults to the asset name.")]
        [SerializeField] private string objectiveId = string.Empty;
        [Tooltip("Shown big in the top right, e.g. 'Vind de sleutel van het klaslokaal'.")]
        [SerializeField] private string title = "Nieuw doel";
        [Tooltip("Optional extra sentence under the title.")]
        [SerializeField, TextArea(1, 3)] private string description = string.Empty;
        [Tooltip("A tip that appears if the player takes a long time.")]
        [SerializeField, TextArea(1, 2)] private string hint = string.Empty;
        [SerializeField, Min(0f)] private float hintDelaySeconds = 90f;
        [Tooltip("Shown in a banner when the objective is completed.")]
        [SerializeField, TextArea(1, 2)] private string completionMessage = "Goed zo! Doel gehaald.";

        [Header("Rules")]
        [Tooltip("A bonus goal: it is shown smaller and is not needed to finish the game.")]
        [SerializeField] private bool optional;
        [Tooltip("Extra: these objectives must be completed first. In a Sequential chain the list order already does this.")]
        [SerializeField] private List<ObjectiveDefinition> prerequisites = new List<ObjectiveDefinition>();

        [Header("How is it completed?")]
        [Tooltip("No steps = you complete it yourself with ObjectiveManager.CompleteObjective (from a UnityEvent).")]
        [SerializeField] private List<ObjectiveRequirement> requirements = new List<ObjectiveRequirement>();
        [Tooltip("All = every step is needed. Any = one step is enough.")]
        [SerializeField] private CompletionMode completeWhen = CompletionMode.All;

        [Header("When completed")]
        [Tooltip("Raised when this objective is completed (open a door, spawn an item...).")]
        [SerializeField] private GameEventChannel[] onCompleteChannels = System.Array.Empty<GameEventChannel>();

        public string ObjectiveId => objectiveId;
        public string Title => title;
        public string Description => description;
        public string Hint => hint;
        public float HintDelaySeconds => hintDelaySeconds;
        public string CompletionMessage => completionMessage;
        public bool Optional => optional;
        public IReadOnlyList<ObjectiveDefinition> Prerequisites => prerequisites;
        public IReadOnlyList<ObjectiveRequirement> Requirements => requirements;
        public CompletionMode CompleteWhen => completeWhen;
        public GameEventChannel[] OnCompleteChannels => onCompleteChannels;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(objectiveId)) objectiveId = name;
        }

#if UNITY_EDITOR
        public void EditorInitialize(string id, string titleText, string descriptionText, string hintText, bool isOptional,
            string completion, params ObjectiveRequirement[] steps)
        {
            objectiveId = id;
            title = titleText;
            description = descriptionText;
            hint = hintText;
            optional = isOptional;
            completionMessage = completion;
            requirements = new List<ObjectiveRequirement>(steps);
        }
#endif
    }
}
