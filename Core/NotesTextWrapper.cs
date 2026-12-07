using System.Collections.Generic;
using System.Text;

namespace LiveSplit.UI.Components
{
    /// <summary>
    /// Breaks a text into short lines. The error display uses it so that a long message does not
    /// make the component wider than the layout.
    /// </summary>
    internal static class NotesTextWrapper
    {
        /// <summary>
        /// Breaks <paramref name="text"/> at spaces into lines of at most <paramref name="width"/>
        /// characters. A word that is longer than a line is cut. Only the first line of
        /// <paramref name="text"/> is used; an empty text gives no lines.
        /// </summary>
        public static List<string> Wrap(string text, int width)
        {
            var lines = new List<string>();
            if (string.IsNullOrWhiteSpace(text) || width < 1)
                return lines;

            int lineEnd = text.IndexOfAny(new[] { '\r', '\n' });
            if (lineEnd >= 0)
                text = text.Substring(0, lineEnd);

            var current = new StringBuilder();

            foreach (string word in text.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                string rest = word;

                while (rest.Length > width)
                {
                    // A word that does not fit in any line starts on a line of its own.
                    FlushLine(lines, current);
                    lines.Add(rest.Substring(0, width));
                    rest = rest.Substring(width);
                }

                if (current.Length > 0 && current.Length + 1 + rest.Length > width)
                    FlushLine(lines, current);

                if (current.Length > 0)
                    current.Append(' ');
                current.Append(rest);
            }

            FlushLine(lines, current);
            return lines;
        }

        private static void FlushLine(List<string> lines, StringBuilder current)
        {
            if (current.Length == 0)
                return;

            lines.Add(current.ToString());
            current.Clear();
        }
    }
}
