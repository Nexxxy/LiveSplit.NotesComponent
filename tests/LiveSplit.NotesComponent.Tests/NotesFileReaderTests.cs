using System;
using System.IO;
using System.Text;
using LiveSplit.UI.Components;
using Xunit;

namespace LiveSplit.NotesComponent.Tests
{
    public class NotesFileReaderTests : IDisposable
    {
        private readonly string _path = Path.Combine(Path.GetTempPath(), "notes-test-" + Guid.NewGuid().ToString("N") + ".txt");

        public void Dispose()
        {
            if (File.Exists(_path))
                File.Delete(_path);
        }

        [Fact]
        public void Reads_all_lines()
        {
            File.WriteAllText(_path, "one\r\ntwo\nthree");

            Assert.Equal(new[] { "one", "two", "three" }, NotesFileReader.ReadLines(_path));
        }

        [Fact]
        public void Reads_utf8_with_and_without_bom()
        {
            File.WriteAllText(_path, "Größe ★", new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            Assert.Equal(new[] { "Größe ★" }, NotesFileReader.ReadLines(_path));

            File.WriteAllText(_path, "Größe ★", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            Assert.Equal(new[] { "Größe ★" }, NotesFileReader.ReadLines(_path));
        }

        // NEW in 1.7: files saved as ANSI by old editors keep their umlauts
        [Fact]
        public void Reads_ansi_files_with_umlauts()
        {
            File.WriteAllBytes(_path, Encoding.GetEncoding(1252).GetBytes("Schlüssel für Tür"));

            Assert.Equal(new[] { "Schlüssel für Tür" }, NotesFileReader.ReadLines(_path, Encoding.GetEncoding(1252)));
        }

        // NEW in 1.7: reloading works while an editor still has the file open
        [Fact]
        public void Reads_a_file_that_another_program_has_open_for_writing()
        {
            File.WriteAllText(_path, "note");

            using (new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
            {
                Assert.Equal(new[] { "note" }, NotesFileReader.ReadLines(_path));
            }
        }

        [Fact]
        public void Missing_file_throws_and_shows_no_dialog()
        {
            Assert.Throws<FileNotFoundException>(() => NotesFileReader.ReadLines(_path));
        }
    }
}
