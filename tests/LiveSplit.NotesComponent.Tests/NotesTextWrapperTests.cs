using LiveSplit.UI.Components;
using Xunit;

namespace LiveSplit.NotesComponent.Tests
{
    public class NotesTextWrapperTests
    {
        [Fact]
        public void Short_text_stays_one_line()
        {
            Assert.Equal(new[] { "short text" }, NotesTextWrapper.Wrap("short text", 28));
        }

        [Fact]
        public void Long_text_is_broken_at_spaces()
        {
            var lines = NotesTextWrapper.Wrap("Line 12: 2 splits are named \"Käferboss\". Split names with notes must be unique.", 26);

            Assert.Equal(new[]
            {
                "Line 12: 2 splits are",
                "named \"Käferboss\". Split",
                "names with notes must be",
                "unique."
            }, lines);
            Assert.All(lines, line => Assert.True(line.Length <= 26));
        }

        [Fact]
        public void A_word_longer_than_a_line_is_cut()
        {
            Assert.Equal(new[] { "abcd", "efgh", "ij k" }, NotesTextWrapper.Wrap("abcdefghij k", 4));
        }

        [Fact]
        public void Only_the_first_line_is_used()
        {
            Assert.Equal(new[] { "first" }, NotesTextWrapper.Wrap("first\r\nsecond", 28));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Empty_text_gives_no_lines(string text)
        {
            Assert.Empty(NotesTextWrapper.Wrap(text, 28));
        }
    }
}
