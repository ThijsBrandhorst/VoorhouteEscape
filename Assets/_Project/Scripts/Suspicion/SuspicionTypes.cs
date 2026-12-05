using UnityEngine;

namespace SchoolEscape.Stealth
{
    public enum ZoneType { Public, Restricted, HighSupervision, Safe }

    public enum SuspicionLevel { Calm, Alert, Suspicious, Searching, Caught }

    public enum StealthDifficulty { Easy, Normal, Challenging }

    /// <summary>Why suspicion went up. Later phases (noise, vision, hiding) add their own reports with these.</summary>
    public enum SuspicionSource
    {
        EnteredRestrictedArea,
        InRestrictedArea,
        RunningInMonitoredArea,
        SeenBySupervisor,
        Noise,
        SuspiciousObject,
        RestrictedAccessAttempt,
        Other
    }

    /// <summary>A discrete suspicious event. The future supervisor subscribes to these to decide where to investigate.</summary>
    public readonly struct SuspicionReport
    {
        public float Amount { get; }
        public SuspicionSource Source { get; }
        public Vector3 Position { get; }

        public SuspicionReport(float amount, SuspicionSource source, Vector3 position)
        {
            Amount = amount;
            Source = source;
            Position = position;
        }
    }

    public static class SuspicionLevelExtensions
    {
        /// <summary>Dutch label for the UI.</summary>
        public static string ToDutch(this SuspicionLevel level)
        {
            switch (level)
            {
                case SuspicionLevel.Alert: return "Oplettend";
                case SuspicionLevel.Suspicious: return "Verdacht";
                case SuspicionLevel.Searching: return "Zoeken";
                case SuspicionLevel.Caught: return "Betrapt";
                default: return "Rustig";
            }
        }
    }
}
