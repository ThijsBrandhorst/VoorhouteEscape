namespace SchoolEscape.Objectives
{
    /// <summary>How a single step of an objective is completed.</summary>
    public enum RequirementType
    {
        SolvePuzzle,      // a puzzle has been solved
        CollectItem,      // an item has been picked up (amount can be more than 1)
        ReachZone,        // the player has entered a SchoolZone (by zone id)
        ProgressionFlag,  // a flag was set (puzzle reward 'Progression Flag' or ObjectiveManager.SetFlag)
        EventRaised       // a Game Event Channel was raised (a door unlocked, a keypad solved, a lever...)
    }

    public enum CompletionMode { All, Any }

    public enum ObjectiveState { Locked, Active, Completed }
}
