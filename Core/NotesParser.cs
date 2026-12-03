using System;
using System.Collections.Generic;

namespace LiveSplit.UI.Components
{
    /// <summary>
    /// Turns the lines of a notes file into sections.
    /// </summary>
    /// <remarks>
    /// File format:
    /// - A section is the text between two lines that contain at least ten dashes.
    ///   Text outside of sections is ignored.
    /// - "!!!SplitName" binds the section to a split. Sections without it are assigned by position.
    /// - "%%%" starts a comment that is not shown.
    /// - A line may start with a 3-character marker (">>>", "$$$", ...) that sets its color.
    /// - Leading and trailing whitespace of a line is ignored.
    /// - A short line of dashes is shown as a separator.
    /// </remarks>
    internal static class NotesParser
    {
        /// <summary>A line that contains this starts or ends a section.</summary>
        public const string SectionDelimiter = "----------";

        private const string HeaderMarker = "!!!";
        private const string CommentMarker = "%%%";
        private const int MarkerLength = 3;

        private static readonly Dictionary<string, NoteType> MarkerMap = new Dictionary<string, NoteType>
        {
            [">>>"] = NoteType.LevelUp,
            ["$$$"] = NoteType.ItemTracking,
            ["<<<"] = NoteType.Teleport,
            ["---"] = NoteType.Drop,
            ["&&&"] = NoteType.Kill,
            ["///"] = NoteType.Skip,
            ["###"] = NoteType.Trophy,
        };

        public static NotesParseResult Parse(IList<string> lines)
        {
            var result = new NotesParseResult();
            int openIndex = -1;

            for (int i = 0; i < lines.Count; i++)
            {
                if (!lines[i].Contains(SectionDelimiter))
                    continue;

                if (openIndex < 0)
                {
                    openIndex = i;
                }
                else
                {
                    result.Sections.Add(ParseSection(lines, openIndex, i, result.Errors));
                    openIndex = -1;
                }
            }

            if (openIndex >= 0)
            {
                result.Errors.Add(new NotesError(openIndex + 1,
                    "Section is never closed. Every section needs a line of dashes before and after it."));
            }

            FindDuplicateNames(result);
            result.Errors.Sort((a, b) => a.Line.CompareTo(b.Line));
            return result;
        }

        private static NotesSection ParseSection(IList<string> lines, int openIndex, int closeIndex, List<NotesError> errors)
        {
            string name = "";
            int headerLine = 0;
            var notes = new List<NoteLine>();

            for (int i = openIndex + 1; i < closeIndex; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0)
                    continue;

                if (line.StartsWith(CommentMarker, StringComparison.Ordinal))
                    continue;

                if (line.StartsWith(HeaderMarker, StringComparison.Ordinal))
                {
                    string headerName = line.Substring(MarkerLength).Trim();
                    if (headerName.Length == 0)
                        errors.Add(new NotesError(i + 1, "\"!!!\" needs a split name after it."));
                    else if (headerLine > 0)
                        errors.Add(new NotesError(i + 1, $"Second \"!!!\" in one section (first one in line {headerLine})."));
                    else
                    {
                        name = headerName;
                        headerLine = i + 1;
                    }
                    continue;
                }

                // Shorter than a section delimiter, or it would have ended the section.
                if (IsOnlyDashes(line))
                {
                    notes.Add(new NoteLine(NoteType.Comment, line));
                    continue;
                }

                if (line.Length >= MarkerLength &&
                    MarkerMap.TryGetValue(line.Substring(0, MarkerLength), out NoteType type))
                {
                    notes.Add(new NoteLine(type, line.Substring(MarkerLength).Trim()));
                    continue;
                }

                notes.Add(new NoteLine(NoteType.Comment, line));
            }

            return new NotesSection(name, openIndex + 1, headerLine, notes);
        }

        private static bool IsOnlyDashes(string line)
        {
            foreach (char c in line)
            {
                if (c != '-')
                    return false;
            }
            return true;
        }

        private static void FindDuplicateNames(NotesParseResult result)
        {
            var firstUse = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var section in result.Sections)
            {
                if (!section.IsNamed)
                    continue;

                if (firstUse.TryGetValue(section.Key, out int firstLine))
                {
                    result.Errors.Add(new NotesError(section.HeaderLine,
                        $"Split name \"{section.Name}\" is already used in line {firstLine}."));
                }
                else
                {
                    firstUse[section.Key] = section.HeaderLine;
                }
            }
        }
    }
}
