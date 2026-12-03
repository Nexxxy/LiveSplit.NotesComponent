namespace LiveSplit.UI.Components
{
    /// <summary>
    /// Note categories used to pick colors.
    /// </summary>
    public enum NoteType
    {
        LevelUp,
        ItemTracking,
        Teleport,
        Drop,
        Kill,
        Skip,
        Trophy,
        Comment,

        /// <summary>A problem with the notes file, shown instead of the notes.</summary>
        Error
    }
}
