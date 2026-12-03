using System;
using System.Collections.Generic;
using System.Text;

namespace LiveSplit.UI.Components
{
    /// <summary>
    /// Decides which notes section belongs to which split.
    /// </summary>
    internal static class NotesMatcher
    {
        /// <summary>
        /// Trims and collapses whitespace, so that "My  Split " and "My Split" compare equal.
        /// </summary>
        public static string NormalizeKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            value = value.Trim();

            var sb = new StringBuilder(value.Length);
            bool inWhitespace = false;

            foreach (char c in value)
            {
                if (char.IsWhiteSpace(c))
                {
                    if (!inWhitespace)
                    {
                        sb.Append(' ');
                        inWhitespace = true;
                    }
                    continue;
                }

                sb.Append(c);
                inWhitespace = false;
            }

            return sb.ToString();
        }

        private static bool KeysEqual(string a, string b)
            => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static int FindNamedSection(IReadOnlyList<NotesSection> sections, string key)
        {
            if (key.Length == 0)
                return -1;

            for (int i = 0; i < sections.Count; i++)
            {
                if (sections[i].IsNamed && KeysEqual(sections[i].Key, key))
                    return i;
            }

            return -1;
        }

        /// <summary>
        /// Returns the index of the section for the split at <paramref name="splitIndex"/>, or -1.
        /// </summary>
        /// <remarks>
        /// 1) A section whose "!!!Name" equals the split name wins.
        /// 2) Otherwise the split takes an unnamed section by position: the n-th split after the
        ///    nearest preceding split that has a named section takes the n-th unnamed section after
        ///    that named section. Without such a split, the n-th split of the run takes the n-th
        ///    unnamed section at the start of the file.
        /// </remarks>
        public static int FindSectionIndex(IReadOnlyList<NotesSection> sections, IReadOnlyList<string> splitNames, int splitIndex)
        {
            if (sections == null || splitNames == null || splitIndex < 0 || splitIndex >= splitNames.Count)
                return -1;

            int exact = FindNamedSection(sections, NormalizeKey(splitNames[splitIndex]));
            if (exact >= 0)
                return exact;

            int anchorSplit = -1;
            int anchorSection = -1;
            for (int si = splitIndex - 1; si >= 0; si--)
            {
                int found = FindNamedSection(sections, NormalizeKey(splitNames[si]));
                if (found >= 0)
                {
                    anchorSplit = si;
                    anchorSection = found;
                    break;
                }
            }

            int offset = splitIndex - anchorSplit;
            int unnamedSeen = 0;

            for (int i = anchorSection + 1; i < sections.Count; i++)
            {
                if (sections[i].IsNamed)
                    break;

                unnamedSeen++;
                if (unnamedSeen == offset)
                    return i;
            }

            return -1;
        }

        /// <summary>
        /// Checks that the splits and the notes fit together: a named section must not
        /// belong to several splits with the same name.
        /// </summary>
        public static List<NotesError> ValidateRun(IReadOnlyList<NotesSection> sections, IReadOnlyList<string> splitNames)
        {
            var errors = new List<NotesError>();
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (string splitName in splitNames)
            {
                string key = NormalizeKey(splitName);
                if (key.Length == 0)
                    continue;

                counts.TryGetValue(key, out int count);
                counts[key] = count + 1;
            }

            foreach (var section in sections)
            {
                if (section.IsNamed && counts.TryGetValue(section.Key, out int count) && count > 1)
                {
                    errors.Add(new NotesError(section.HeaderLine,
                        $"{count} splits are named \"{section.Name}\". Split names with notes must be unique."));
                }
            }

            return errors;
        }
    }
}
