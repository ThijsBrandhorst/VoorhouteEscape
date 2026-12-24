namespace SchoolEscape.Audio {
    public enum SoundCategory { Sfx, Voice, Ambience, Music }

    /// <summary>
    /// Every sound the game can play. Scripts ask for a SoundId, the AudioLibrary decides which clips belong to it.
    /// (Do not give these explicit numbers: the order is used for lookups.)
    /// </summary>
    public enum SoundId {
        // Player
        FootstepWalk,
        FootstepRun,
        Jump,
        Land,
        FlashlightOn,
        FlashlightOff,

        // Items, doors, keypad
        ItemPickup,
        DoorOpen,
        DoorClose,
        DoorLocked,
        DoorUnlock,
        BarricadeBreak,
        KeypadPress,
        KeypadCorrect,
        KeypadWrong,

        // UI, puzzles, objectives
        UiClick,
        PuzzleOpen,
        PuzzleCorrect,
        PuzzleWrong,
        PuzzleComplete,
        PuzzleFail,
        ObjectiveNew,
        ObjectiveComplete,

        // Stealth
        SuspicionUp,
        ZoneWarning,
        CaughtSting,

        // Supervisor
        SupervisorFootstepWalk,
        SupervisorFootstepRun,
        SupervisorNotice,
        SupervisorSpotted,
        SupervisorSearching,
        SupervisorGaveUp,
        SupervisorCaught,

        // Atmosphere
        AmbienceLoop,
        AmbienceRandom,
        MusicCalm,
        MusicTense,
        MusicChase,

        // Added later: always append new sounds at the END of this list
        PlayerPanting
    }
}