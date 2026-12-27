using System.Runtime.CompilerServices;
using Hopp.Headsets;
using Hopp.Ui;

namespace Hopp.Tests;

internal static class TestLanguage
{
    // Die übrigen Tests prüfen deutsche Texte, unabhängig von der Sprache des Rechners.
    [ModuleInitializer]
    internal static void UseGerman() => Language.IsGerman = true;
}

/// <summary>Die Sprache gilt für das ganze Programm, deshalb läuft währenddessen kein anderer Test.</summary>
[CollectionDefinition("Language", DisableParallelization = true)]
public class LanguageCollection;

[Collection("Language")]
public sealed class LanguageTests : IDisposable
{
    public LanguageTests() => Language.IsGerman = false;

    public void Dispose() => Language.IsGerman = true;

    [Theory]
    [InlineData(0x0407, true)] // Deutschland
    [InlineData(0x0c07, true)] // Österreich
    [InlineData(0x0807, true)] // Schweiz
    [InlineData(0x0409, false)] // Englisch, USA
    [InlineData(0x0809, false)] // Englisch, Großbritannien
    [InlineData(0x040c, false)] // Französisch
    public void German_is_used_for_german_windows_only(int id, bool german) => Assert.Equal(german, Language.Matches(id));

    [Fact]
    public void States_are_described_in_english()
    {
        Assert.Equal("In use (battery 75%)", new HeadsetState.InUse(75).Describe());
        Assert.Equal("Not in use", new HeadsetState.NotInUse().Describe());
        Assert.Equal("Not in use (battery 93%)", new HeadsetState.NotInUse(93).Describe());
    }

    [Fact]
    public async Task Query_gives_an_english_reason_and_the_same_exit_code()
    {
        var state = await OneTimeQuery.RunAsync(new FakeFinder((FakeStation?)null), TimeSpan.FromMilliseconds(200));
        Assert.Equal("Unknown (Base station not found)", state.Describe());
        Assert.Equal(2, OneTimeQuery.ExitCode(state));
    }

    [Fact]
    public void Stored_colour_stays_valid()
    {
        var blue = Assert.Single(BatteryStyle.Colors, c => c.Name == "Blau");
        Assert.Equal("Blue", Language.Text(blue.Name, blue.English));
        Assert.Equal(blue.Color, BatteryStyle.For(50, "Blau", true));
    }
}
