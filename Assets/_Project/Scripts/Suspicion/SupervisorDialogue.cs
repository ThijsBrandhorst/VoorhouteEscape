using UnityEngine;

namespace SchoolEscape.NPC
{
    public enum BarkCategory { Noticed, Investigating, Searching, Spotted, GaveUp }

    /// <summary>The supervisor's lines (Dutch). Edit freely in the Inspector.</summary>
    [CreateAssetMenu(fileName = "SupervisorDialogue", menuName = "School Escape/NPC/Supervisor Dialogue")]
    public sealed class SupervisorDialogue : ScriptableObject
    {
        [SerializeField] private string speakerName = "Toezichthouder";
        [SerializeField] private string[] noticed = { "Hm? Wat was dat?", "Hé, is daar iemand?" };
        [SerializeField] private string[] investigating = { "Ik ga even kijken...", "Dat klonk niet goed." };
        [SerializeField] private string[] searching = { "Ik weet dat er iemand is!", "Kom maar tevoorschijn!" };
        [SerializeField] private string[] spotted = { "Hé! Wat doe jij hier nog?", "Stop! De school is al gesloten!", "Deze gang is niet toegankelijk!" };
        [SerializeField] private string[] gaveUp = { "Ik dacht dat iedereen al naar huis was.", "Vreemd... Ik loop maar weer verder." };

        public string SpeakerName => speakerName;

        public string GetLine(BarkCategory category)
        {
            string[] lines;
            switch (category)
            {
                case BarkCategory.Noticed: lines = noticed; break;
                case BarkCategory.Investigating: lines = investigating; break;
                case BarkCategory.Searching: lines = searching; break;
                case BarkCategory.Spotted: lines = spotted; break;
                default: lines = gaveUp; break;
            }
            return lines == null || lines.Length == 0 ? string.Empty : lines[Random.Range(0, lines.Length)];
        }
    }
}
