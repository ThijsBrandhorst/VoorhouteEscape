using System.Collections.Generic;
using UnityEngine;
using SchoolEscape.Core;

namespace SchoolEscape.Objectives
{
    /// <summary>
    /// The whole quest line: which objectives exist and in what order. Create via
    /// Create > School Escape > Objectives > Objective Chain and drag your objectives into the list.
    /// </summary>
    [CreateAssetMenu(fileName = "ObjectiveChain", menuName = "School Escape/Objectives/Objective Chain")]
    public sealed class ObjectiveChain : ScriptableObject
    {
        [Tooltip("ON: objectives are done one after another in list order (a bonus objective appears together with the next main one). " +
                 "OFF: each objective starts when its own 'Prerequisites' are completed (free order, branches, parallel goals).")]
        [SerializeField] private bool sequential = true;
        [SerializeField] private List<ObjectiveDefinition> objectives = new List<ObjectiveDefinition>();

        [Header("When every main objective is done")]
        [SerializeField, TextArea(1, 2)] private string finishedMessage = "Alle doelen gehaald!";
        [Tooltip("Raised once when all non-optional objectives are completed (for example: show the win screen).")]
        [SerializeField] private GameEventChannel allCompletedChannel;

        public bool Sequential => sequential;
        public IReadOnlyList<ObjectiveDefinition> Objectives => objectives;
        public string FinishedMessage => finishedMessage;
        public GameEventChannel AllCompletedChannel => allCompletedChannel;

#if UNITY_EDITOR
        public void EditorInitialize(List<ObjectiveDefinition> list, bool isSequential, GameEventChannel finished)
        {
            objectives = list;
            sequential = isSequential;
            allCompletedChannel = finished;
        }
#endif
    }
}
