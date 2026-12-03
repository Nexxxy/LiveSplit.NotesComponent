using System.Collections.Generic;

namespace LiveSplit.UI.Components
{
    /// <summary>One visible line of a notes section.</summary>
    internal sealed class NoteLine
    {
        public NoteType Type { get; }
        public string Text { get; }

        public NoteLine(NoteType type, string text)
        {
            Type = type;
            Text = text ?? string.Empty;
        }
    }

    /// <summary>One block of the notes file, between two delimiter lines.</summary>
    internal sealed class NotesSection
    {
        /// <summary>Split name from the "!!!Name" header; empty for an unnamed section.</summary>
        public string Name { get; }

        /// <summary>Normalized <see cref="Name"/>, used for comparing with split names.</summary>
        public string Key { get; }

        /// <summary>1-based line number of the delimiter line that opens the section.</summary>
        public int StartLine { get; }

        /// <summary>1-based line number of the "!!!Name" header; 0 for an unnamed section.</summary>
        public int HeaderLine { get; }

        public IReadOnlyList<NoteLine> Lines { get; }

        public bool IsNamed => Key.Length > 0;

        public NotesSection(string name, int startLine, int headerLine, IReadOnlyList<NoteLine> lines)
        {
            Name = name ?? string.Empty;
            Key = NotesMatcher.NormalizeKey(Name);
            StartLine = startLine;
            HeaderLine = headerLine;
            Lines = lines;
        }
    }

    /// <summary>A problem found in the notes file or between notes file and splits.</summary>
    internal sealed class NotesError
    {
        /// <summary>1-based line number in the notes file; 0 when the error has no line.</summary>
        public int Line { get; }
        public string Message { get; }

        public NotesError(int line, string message)
        {
            Line = line;
            Message = message;
        }

        public override string ToString() => Line > 0 ? $"Line {Line}: {Message}" : Message;
    }

    internal sealed class NotesParseResult
    {
        public List<NotesSection> Sections { get; } = new List<NotesSection>();
        public List<NotesError> Errors { get; } = new List<NotesError>();
    }
}
