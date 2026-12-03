using System.IO;
using System.Linq;
using LiveSplit.UI.Components;
using Xunit;

namespace LiveSplit.NotesComponent.Tests
{
    public class NotesParserTests
    {
        private const string Delim = "---------------";

        private static NotesParseResult Parse(params string[] lines) => NotesParser.Parse(lines);

        /// <summary>Parses the given lines as the content of one section.</summary>
        private static NotesSection Section(params string[] content)
        {
            var lines = new[] { Delim }.Concat(content).Concat(new[] { Delim }).ToArray();
            var result = NotesParser.Parse(lines);
            Assert.Empty(result.Errors);
            return Assert.Single(result.Sections);
        }

        // ---------- sections ----------

        [Fact]
        public void Text_outside_of_sections_is_ignored()
        {
            var result = Parse("just a comment", Delim, "note", Delim, "another comment");

            var section = Assert.Single(result.Sections);
            var line = Assert.Single(section.Lines);
            Assert.Equal("note", line.Text);
        }

        [Fact]
        public void Ten_dashes_are_enough_for_a_delimiter()
        {
            var result = Parse("----------", "note", "----------");

            Assert.Single(result.Sections);
        }

        [Fact]
        public void Several_sections_keep_their_order()
        {
            var result = Parse(Delim, "one", Delim, "", Delim, "two", Delim);

            Assert.Equal(new[] { "one", "two" }, result.Sections.Select(s => s.Lines[0].Text));
        }

        [Fact]
        public void Section_remembers_the_line_number_of_its_opening_delimiter()
        {
            var result = Parse("comment", Delim, "one", Delim, Delim, "two", Delim);

            Assert.Equal(new[] { 2, 5 }, result.Sections.Select(s => s.StartLine));
        }

        [Fact]
        public void Section_without_notes_has_no_lines()
        {
            var section = Section("!!!Split", "%%% only a comment", "   ");

            Assert.Empty(section.Lines);
        }

        // ---------- header and comments ----------

        [Fact]
        public void Header_sets_the_name_and_is_not_a_note()
        {
            var section = Section("!!!  My Split  ", "note");

            Assert.Equal("My Split", section.Name);
            Assert.True(section.IsNamed);
            Assert.Equal("note", Assert.Single(section.Lines).Text);
        }

        [Fact]
        public void Section_without_header_is_unnamed()
        {
            var section = Section("note");

            Assert.Equal("", section.Name);
            Assert.False(section.IsNamed);
        }

        [Fact]
        public void Percent_comments_are_dropped()
        {
            var section = Section("%%% hidden", "%%%", "shown");

            Assert.Equal("shown", Assert.Single(section.Lines).Text);
        }

        [Fact]
        public void A_single_percent_is_a_normal_note()
        {
            var section = Section("%this is a valid Note");

            Assert.Equal("%this is a valid Note", Assert.Single(section.Lines).Text);
        }

        // ---------- markers ----------

        [Theory]
        [InlineData(">>>", NoteType.LevelUp)]
        [InlineData("$$$", NoteType.ItemTracking)]
        [InlineData("<<<", NoteType.Teleport)]
        [InlineData("---", NoteType.Drop)]
        [InlineData("&&&", NoteType.Kill)]
        [InlineData("///", NoteType.Skip)]
        [InlineData("###", NoteType.Trophy)]
        public void Marker_sets_the_note_type_and_is_removed_from_the_text(string marker, NoteType expected)
        {
            var line = Assert.Single(Section(marker + "  some text  ").Lines);

            Assert.Equal(expected, line.Type);
            Assert.Equal("some text", line.Text);
        }

        [Fact]
        public void Line_without_marker_is_a_trimmed_comment()
        {
            var line = Assert.Single(Section("   plain text   ").Lines);

            Assert.Equal(NoteType.Comment, line.Type);
            Assert.Equal("plain text", line.Text);
        }

        [Fact]
        public void Short_lines_are_normal_notes()
        {
            var section = Section("Hi", "a");

            Assert.Equal(new[] { "Hi", "a" }, section.Lines.Select(l => l.Text));
        }

        [Fact]
        public void Blank_lines_are_skipped()
        {
            var section = Section("one", "", "   ", "two");

            Assert.Equal(2, section.Lines.Count);
        }

        // NEW in 1.7 (B6): markers are found after leading whitespace
        [Theory]
        [InlineData("  >>>Level up", NoteType.LevelUp, "Level up")]
        [InlineData("\t&&&Kill it", NoteType.Kill, "Kill it")]
        public void Indented_marker_is_recognized(string raw, NoteType expectedType, string expectedText)
        {
            var line = Assert.Single(Section(raw).Lines);

            Assert.Equal(expectedType, line.Type);
            Assert.Equal(expectedText, line.Text);
        }

        // NEW in 1.7 (B6)
        [Fact]
        public void Indented_header_and_comment_are_recognized()
        {
            var section = Section("  !!!My Split", "  %%% hidden", "note");

            Assert.Equal("My Split", section.Name);
            Assert.Equal("note", Assert.Single(section.Lines).Text);
        }

        // NEW in 1.7 (B6): a marker without text is a colored empty line, not the text ">>>"
        [Fact]
        public void Marker_without_text_is_a_typed_empty_note()
        {
            var line = Assert.Single(Section(">>>").Lines);

            Assert.Equal(NoteType.LevelUp, line.Type);
            Assert.Equal("", line.Text);
        }

        // NEW in 1.7 (B7): short lines of dashes are neutral separators, not Drop notes
        [Theory]
        [InlineData("---")]
        [InlineData("----")]
        [InlineData("-------")]
        [InlineData("  -------  ")]
        public void Short_dash_line_is_a_neutral_separator(string raw)
        {
            var line = Assert.Single(Section(raw).Lines);

            Assert.Equal(NoteType.Comment, line.Type);
            Assert.Equal(raw.Trim(), line.Text);
        }

        [Fact]
        public void Drop_note_that_starts_with_text_is_still_a_drop()
        {
            var line = Assert.Single(Section("---Drop: Straight Sword Hilt").Lines);

            Assert.Equal(NoteType.Drop, line.Type);
            Assert.Equal("Drop: Straight Sword Hilt", line.Text);
        }

        // ---------- errors (all NEW in 1.7) ----------

        [Fact]
        public void Valid_file_has_no_errors()
        {
            var result = Parse(Delim, "!!!A", "note", Delim, Delim, "follow-up", Delim, Delim, "!!!B", Delim);

            Assert.Empty(result.Errors);
            Assert.Equal(3, result.Sections.Count);
        }

        [Fact]
        public void Empty_file_has_no_errors_and_no_sections()
        {
            var result = Parse();

            Assert.Empty(result.Errors);
            Assert.Empty(result.Sections);
        }

        // B8
        [Fact]
        public void Section_that_is_never_closed_is_an_error()
        {
            var result = Parse(Delim, "one", Delim, "", Delim, "two");

            var error = Assert.Single(result.Errors);
            Assert.Equal(5, error.Line);
        }

        // P4
        [Fact]
        public void Two_sections_with_the_same_name_are_an_error()
        {
            var result = Parse(Delim, "!!!Boss", Delim, Delim, "!!!Other", Delim, Delim, "!!!Boss", Delim);

            var error = Assert.Single(result.Errors);
            Assert.Equal(8, error.Line);             // the second "!!!Boss"
            Assert.Contains("Boss", error.Message);
            Assert.Contains("line 2", error.Message); // points to the first "!!!Boss"
        }

        // P4
        [Fact]
        public void Duplicate_names_are_found_regardless_of_case_and_spacing()
        {
            var result = Parse(Delim, "!!!Big Boss", Delim, Delim, "!!!big   boss", Delim);

            Assert.Single(result.Errors);
        }

        [Fact]
        public void Several_unnamed_sections_are_not_duplicates()
        {
            var result = Parse(Delim, "one", Delim, Delim, "two", Delim);

            Assert.Empty(result.Errors);
        }

        [Fact]
        public void Header_without_a_name_is_an_error()
        {
            var result = Parse(Delim, "!!!", "note", Delim);

            var error = Assert.Single(result.Errors);
            Assert.Equal(2, error.Line);
        }

        [Fact]
        public void Second_header_in_one_section_is_an_error()
        {
            var result = Parse(Delim, "!!!A", "note", "!!!B", Delim);

            var error = Assert.Single(result.Errors);
            Assert.Equal(4, error.Line);
        }

        // ---------- the sample file that ships with the plugin ----------

        [Fact]
        public void Sample_file_parses_as_documented()
        {
            var lines = File.ReadAllLines(Path.Combine(System.AppContext.BaseDirectory, "NotesSample.txt"));

            var result = NotesParser.Parse(lines);

            Assert.Empty(result.Errors);
            Assert.Equal(new[] { "", "SplitName", "Split3", "", "LastSplit" }, result.Sections.Select(s => s.Name));

            Assert.Equal(
                new[]
                {
                    NoteType.LevelUp, NoteType.ItemTracking, NoteType.Teleport, NoteType.Drop,
                    NoteType.Kill, NoteType.Skip, NoteType.Trophy,
                    NoteType.Comment, // "Any other Comment"
                    NoteType.Comment, // "-------" separator
                    NoteType.Comment, // "%this is a valid Note..."
                },
                result.Sections[2].Lines.Select(l => l.Type));
        }
    }
}
