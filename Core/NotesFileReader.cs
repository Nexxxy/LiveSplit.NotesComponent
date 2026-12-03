using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LiveSplit.UI.Components
{
    /// <summary>
    /// Reads the notes file from disk.
    /// </summary>
    internal static class NotesFileReader
    {
        /// <summary>
        /// Reads all lines of the file. Throws the usual <see cref="IOException"/>s.
        /// </summary>
        /// <param name="path">The notes file.</param>
        /// <param name="fallbackEncoding">
        /// Encoding for files that are not Unicode; defaults to the ANSI code page of Windows.
        /// </param>
        public static List<string> ReadLines(string path, Encoding fallbackEncoding = null)
        {
            byte[] bytes;

            // Share everything: an editor that has the file open must not block us, nor we it.
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                bytes = buffer.ToArray();
            }

            var lines = new List<string>();
            using (var reader = new StringReader(Decode(bytes, fallbackEncoding ?? Encoding.Default)))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                    lines.Add(line);
            }
            return lines;
        }

        private static string Decode(byte[] bytes, Encoding fallbackEncoding)
        {
            try
            {
                // Unicode with a byte order mark, or UTF-8 without one.
                var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
                using (var reader = new StreamReader(new MemoryStream(bytes), strictUtf8, detectEncodingFromByteOrderMarks: true))
                {
                    return reader.ReadToEnd();
                }
            }
            catch (DecoderFallbackException)
            {
                // Not valid UTF-8: an ANSI file from an older editor.
                return fallbackEncoding.GetString(bytes);
            }
        }
    }
}
