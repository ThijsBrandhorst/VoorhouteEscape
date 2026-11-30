namespace SchoolEscape.World
{
    /// <summary>Anything that is opened with a numeric code (keypad station, keypad on a door...).</summary>
    public interface ICodeTarget
    {
        string CodeTitle { get; }
        int CodeLength { get; }
        /// <summary>Returns true when the code is correct.</summary>
        bool TrySubmitCode(string code);
    }
}
