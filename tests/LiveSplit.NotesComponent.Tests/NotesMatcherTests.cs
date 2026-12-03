using System.Linq;
using LiveSplit.UI.Components;
using Xunit;

namespace LiveSplit.NotesComponent.Tests
{
    public class NotesMatcherTests
    {
        private const string Delim = "---------------";

        /// <summary>
        /// Builds sections from a short description: "A" is a section named A, "" an unnamed one.
        /// The single note of each section is "note{index}".
        /// </summary>
        private static NotesSection[] Sections(params string[] names)
        {
            var lines = names.SelectMany((name, i) => name.Length > 0
                ? new[] { Delim, "!!!" + name, "note" + i, Delim }
                : new[] { Delim, "note" + i, Delim }).ToArray();
            return NotesParser.Parse(lines).Sections.ToArray();
        }

        private static int Find(NotesSection[] sections, string[] splits, int index)
            => NotesMatcher.FindSectionIndex(sections, splits, index);

        // ---------- NormalizeKey ----------

        [Theory]
        [InlineData("Split", "Split")]
        [InlineData("  Split  ", "Split")]
        [InlineData("My \t  Split", "My Split")]
        [InlineData("", "")]
        [InlineData("   ", "")]
        [InlineData(null, "")]
        public void NormalizeKey_trims_and_collapses_whitespace(string input, string expected)
        {
            Assert.Equal(expected, NotesMatcher.NormalizeKey(input));
        }

        // ---------- named sections ----------

        [Fact]
        public void Named_section_matches_the_split_with_that_name()
        {
            var sections = Sections("A", "B", "C");
            var splits = new[] { "C", "A", "B" };

            Assert.Equal(2, Find(sections, splits, 0));
            Assert.Equal(0, Find(sections, splits, 1));
            Assert.Equal(1, Find(sections, splits, 2));
        }

        [Fact]
        public void Name_comparison_ignores_case_and_extra_spaces()
        {
            var sections = Sections("Big Boss");

            Assert.Equal(0, Find(sections, new[] { " big   BOSS " }, 0));
        }

        [Fact]
        public void Split_without_any_section_has_no_notes()
        {
            var sections = Sections("A");

            Assert.Equal(-1, Find(sections, new[] { "A", "B" }, 1));
        }

        // ---------- unnamed sections ----------

        [Fact]
        public void Leading_unnamed_sections_belong_to_the_first_splits()
        {
            var sections = Sections("", "", "C");
            var splits = new[] { "A", "B", "C" };

            Assert.Equal(0, Find(sections, splits, 0));
            Assert.Equal(1, Find(sections, splits, 1));
            Assert.Equal(2, Find(sections, splits, 2));
        }

        [Fact]
        public void Unnamed_sections_follow_the_named_section_before_them()
        {
            var sections = Sections("A", "", "");
            var splits = new[] { "A", "B", "C", "D" };

            Assert.Equal(1, Find(sections, splits, 1));
            Assert.Equal(2, Find(sections, splits, 2));
            Assert.Equal(-1, Find(sections, splits, 3));
        }

        [Fact]
        public void Unnamed_sections_follow_the_split_order_not_the_file_order()
        {
            // File: B first, then A. Run: A, x, B, y.
            var sections = Sections("B", "", "A", "");
            var splits = new[] { "A", "x", "B", "y" };

            Assert.Equal(3, Find(sections, splits, 1)); // x follows A
            Assert.Equal(1, Find(sections, splits, 3)); // y follows B
        }

        [Fact]
        public void A_named_section_ends_the_unnamed_sections_before_it()
        {
            var sections = Sections("A", "", "Z", "");
            var splits = new[] { "A", "B", "C" };

            Assert.Equal(1, Find(sections, splits, 1));
            Assert.Equal(-1, Find(sections, splits, 2)); // the section after Z is not for C
        }

        [Fact]
        public void First_split_gets_nothing_when_the_file_starts_with_a_named_section()
        {
            var sections = Sections("B", "");

            Assert.Equal(-1, Find(sections, new[] { "A", "B" }, 0));
        }

        [Fact]
        public void Named_section_wins_over_position()
        {
            var sections = Sections("", "B");
            var splits = new[] { "B", "A" };

            Assert.Equal(1, Find(sections, splits, 0));
        }

        // ---------- edge cases ----------

        [Theory]
        [InlineData(-1)]
        [InlineData(2)]
        public void Index_outside_of_the_run_has_no_notes(int index)
        {
            var sections = Sections("A", "");

            Assert.Equal(-1, Find(sections, new[] { "A", "B" }, index));
        }

        [Fact]
        public void No_sections_means_no_notes()
        {
            Assert.Equal(-1, Find(new NotesSection[0], new[] { "A" }, 0));
        }

        // ---------- ValidateRun (NEW in 1.7, P4) ----------

        [Fact]
        public void Run_with_unique_split_names_is_valid()
        {
            var errors = NotesMatcher.ValidateRun(Sections("A", ""), new[] { "A", "B" });

            Assert.Empty(errors);
        }

        [Fact]
        public void Duplicate_split_name_with_a_named_section_is_an_error()
        {
            var errors = NotesMatcher.ValidateRun(Sections("Boss"), new[] { "Boss", "Other", " boss " });

            var error = Assert.Single(errors);
            Assert.Contains("Boss", error.Message);
        }

        [Fact]
        public void Duplicate_split_name_without_a_named_section_is_fine()
        {
            var errors = NotesMatcher.ValidateRun(Sections("A"), new[] { "A", "Travel", "Travel" });

            Assert.Empty(errors);
        }

        [Fact]
        public void Each_duplicated_name_is_reported_once()
        {
            var errors = NotesMatcher.ValidateRun(Sections("A", "B"), new[] { "A", "A", "A", "B", "B" });

            Assert.Equal(2, errors.Count);
        }
    }
}
