using System.Runtime.CompilerServices;
using Hopp.Headsets;
using Hopp.Ui;

namespace Hopp.Tests;

internal static class TestLanguage
{
    // The tests check English texts, whatever the language of the computer.
    [ModuleInitializer]
    internal static void UseEnglish() => Language.IsGerman = false;
}

/// <summary>The language applies to the whole program, so no other test runs in the meantime.</summary>
[CollectionDefinition("Language", DisableParallelization = true)]
public class LanguageCollection;

[Collection("Language")]
public sealed class LanguageTests : IDisposable
{
    public void Dispose() => Language.IsGerman = false;

    [Theory]
    [InlineData(0x0407, true)] // Germany
    [InlineData(0x0c07, true)] // Austria
    [InlineData(0x0807, true)] // Switzerland
    [InlineData(0x0409, false)] // English, US
    [InlineData(0x0809, false)] // English, UK
    [InlineData(0x040c, false)] // French
    public void German_is_used_for_german_windows_only(int id, bool german) => Assert.Equal(german, Language.Matches(id));

    [Fact]
    public void States_are_described_in_english()
    {
        Assert.Equal("In use (battery 75%)", new HeadsetState.InUse(75).Describe());
        Assert.Equal("Not in use", new HeadsetState.NotInUse().Describe());
        Assert.Equal("Not in use (battery 93%)", new HeadsetState.NotInUse(93).Describe());
    }

    [Fact]
    public async Task German_changes_the_texts_but_not_the_exit_code()
    {
        Language.IsGerman = true;
        Assert.Equal("In Benutzung (Akku 75 %)", new HeadsetState.InUse(75).Describe());

        var state = await OneTimeQuery.RunAsync(new FakeFinder((FakeStation?)null), TimeSpan.FromMilliseconds(200));
        Assert.Equal("Unbekannt (Ladestation nicht gefunden)", state.Describe());
        Assert.Equal(2, OneTimeQuery.ExitCode(state));
    }

    [Theory]
    [InlineData("Blue")]
    [InlineData("Blau")] // stored by early versions
    public void Stored_colour_stays_valid(string stored)
    {
        var blue = Assert.Single(BatteryStyle.Colors, c => c.Name == "Blue");
        Assert.Equal(blue.Color, BatteryStyle.For(50, stored, true));
    }
}
