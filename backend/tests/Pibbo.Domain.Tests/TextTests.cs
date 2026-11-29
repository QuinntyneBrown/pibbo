using Pibbo.Domain.Content;

namespace Pibbo.Domain.Tests;

public sealed class TextTests
{
    [Theory]
    [InlineData("Which is bigger?")]
    [InlineData("Skip-count")]
    [InlineData("3+4")]
    [InlineData("♪ 1 2")]
    [InlineData("s u _")]
    [InlineData("Let’s count, then clap!")]
    [InlineData("Élan's café")]
    [InlineData("Up next:")]
    [InlineData("they all end in “at”")]
    [InlineData("Listen to the ends of the words: c-at…")]
    [InlineData("‘Hop’ — then hop; 2–4")]
    [InlineData("/m/")]
    [InlineData("1 · 2")]
    public void Given_text_from_the_allow_list_When_checked_Then_it_passes(string text)
    {
        Assert.True(ContentText.HasAllowedLength(text));
        Assert.True(ContentText.HasOnlyAllowedCharacters(text));
        Assert.True(ContentText.HasNoOuterSpace(text));
    }

    [Theory]
    [InlineData("<b>Count</b>")]
    [InlineData("Count the toys 😀")]
    [InlineData("Count\nthe toys")]
    [InlineData("Tab\there")]
    [InlineData("{{constructor.constructor('alert(1)')()}}")]
    [InlineData("javascript:alert(1)")]
    [InlineData("a & b")]
    [InlineData("50%")]
    [InlineData("back\\slash")]
    [InlineData("\"quoted\"")]
    [InlineData("a = b")]
    [InlineData("#hash")]
    [InlineData("`tick`")]
    [InlineData("no break")]
    [InlineData("zero​width")]
    public void Given_a_character_outside_the_allow_list_When_checked_Then_it_is_refused(string text)
    {
        Assert.False(ContentText.HasOnlyAllowedCharacters(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Given_no_text_When_checked_Then_its_length_is_refused(string? text)
    {
        Assert.False(ContentText.HasAllowedLength(text));
    }

    [Fact]
    public void Given_text_of_80_or_81_characters_When_checked_Then_80_passes_and_81_is_refused()
    {
        Assert.True(ContentText.HasAllowedLength(new string('a', 80)));
        Assert.False(ContentText.HasAllowedLength(new string('a', 81)));
    }

    [Theory]
    [InlineData(" Count")]
    [InlineData("Count ")]
    [InlineData(" ")]
    public void Given_text_that_begins_or_ends_with_a_space_When_checked_Then_it_is_refused(string text)
    {
        Assert.False(ContentText.HasNoOuterSpace(text));
    }

    [Fact]
    public void Given_the_allow_list_When_described_Then_every_mark_is_named()
    {
        foreach (var mark in ContentText.AllowedMarks)
        {
            Assert.Contains(mark, ContentText.Allowed);
        }
    }

    [Fact]
    public void Given_a_template_with_slots_When_read_Then_its_slots_and_literal_text_are_given()
    {
        var reading = ContentTemplate.Read("Yes! {answer} toys, {count} times.");

        Assert.Equal(["answer", "count"], reading.Slots);
        Assert.Equal("Yes!  toys,  times.", reading.Literal);
        Assert.True(reading.SlotsWellFormed);
    }

    [Theory]
    [InlineData("Yes! {Answer} toys.")]
    [InlineData("Yes! {} toys.")]
    [InlineData("Yes! {an swer} toys.")]
    [InlineData("Yes! {1answer} toys.")]
    [InlineData("Yes! {aVeryLongSlotNameThatGoesOnAndOnAndOn} toys.")]
    public void Given_a_template_with_a_malformed_slot_name_When_read_Then_it_is_not_well_formed(string text)
    {
        Assert.False(ContentTemplate.Read(text).SlotsWellFormed);
    }

    [Theory]
    [InlineData("Yes! {answer toys.")]
    [InlineData("Yes! answer} toys.")]
    [InlineData("Yes! {{answer}} toys.")]
    public void Given_a_template_with_a_brace_that_is_no_slot_When_read_Then_the_brace_stays_in_its_literal_text(string text)
    {
        var reading = ContentTemplate.Read(text);

        Assert.False(ContentText.HasOnlyAllowedCharacters(reading.Literal));
    }
    [Theory]
    [InlineData("ㅤ")]
    [InlineData("ᅟ")]
    [InlineData("aᅠb")]
    [InlineData("ﾠ")]
    [InlineData("a͏b")]
    [InlineData("a️b")]
    [InlineData("a\U000E0100b")]
    [InlineData("a᠋b")]
    [InlineData("a឴b")]
    [InlineData("á́́́b")]
    [InlineData("́a")]
    [InlineData("ab̲̲")]
    [InlineData("café")]
    public void Given_text_with_an_invisible_or_combining_character_When_checked_Then_it_is_refused(string text)
    {
        Assert.False(ContentText.HasOnlyAllowedCharacters(text));
    }

    [Fact]
    public void Given_text_of_80_or_81_characters_outside_the_basic_plane_When_checked_Then_80_passes_and_81_is_refused()
    {
        Assert.True(ContentText.HasAllowedLength(string.Concat(Enumerable.Repeat("\U0001D400", 80))));
        Assert.False(ContentText.HasAllowedLength(string.Concat(Enumerable.Repeat("\U0001D400", 81))));
        Assert.Equal(41, ContentText.LengthOf(string.Concat(Enumerable.Repeat("\U0001D400", 41))));
    }
}
