using System.Collections.Generic;

namespace LiveSplit.UI.Components
{
    /// <summary>
    /// The lines of one notes section, rendered one <see cref="Note"/> per line.
    /// </summary>
    internal class SplitNotes : ComponentRendererComponent
    {
        /// <summary>
        /// Creates the note components for the given lines.
        /// An empty list gives one empty comment line, so that the component keeps its height.
        /// </summary>
        /// <param name="lines">The lines to show.</param>
        /// <param name="settings">Shared component settings (colors, etc.).</param>
        public SplitNotes(IReadOnlyList<NoteLine> lines, NotesComponentSettings settings)
        {
            var notes = new List<Note>();

            foreach (var line in lines)
                notes.Add(new Note(line.Type, line.Text, settings));

            if (notes.Count == 0)
                notes.Add(new Note(NoteType.Comment, "", settings));

            VisibleComponents = notes;
        }
    }
}
