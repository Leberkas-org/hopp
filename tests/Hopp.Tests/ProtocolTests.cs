using Hopp.Headsets;

namespace Hopp.Tests;

public class ProtocolTests
{
    private static HeadsetState? Parse(HeadsetProtocol protocol, string hex)
    {
        var report = new byte[HeadsetProtocol.ReportSize];
        Convert.FromHexString(hex.Replace("-", "")).CopyTo(report, 0);
        return protocol.Parse(report);
    }

    // Recorded from the station on 2026-12-27.
    [Theory]
    [InlineData("06-B0-00-00-01-00-08-08-08-00-02-06-03-01-08-08", 100)] // on
    [InlineData("06-B0-00-00-01-00-08-08-08-00-02-06-03-01-08-04", 100)] // on, wired
    [InlineData("06-B0-00-00-01-00-04-08-08-00-02-06-03-01-08-08", 50)] // adapted: level 4
    [InlineData("06-B0-00-00-01-00-04-08-08-00-02-06-03-01-08-02", 50)] // adapted: charging according to HeadsetControl
    public void Nova_on(string report, int battery) =>
        Assert.Equal(new HeadsetState.InUse(battery), Parse(new NovaProProtocol(), report));

    [Fact]
    public void Nova_off() => Assert.Equal(new HeadsetState.NotInUse(),
        Parse(new NovaProProtocol(), "06-B0-00-00-01-00-00-08-08-00-02-06-03-01-04-01"));

    [Fact]
    public void Nova_unknown_value_names_the_value()
    {
        var state = Parse(new NovaProProtocol(), "06-B0-00-00-01-00-08-08-08-00-02-06-03-01-08-10");
        Assert.Contains("0x10", Assert.IsType<HeadsetState.Unknown>(state).Reason);
    }

    [Fact]
    public void Nova_ignores_reports_meant_for_GG() =>
        Assert.Null(Parse(new NovaProProtocol(), "06-10-30-30-30-30-2E-30-30-33-2E-30-38-32-30-30-30-31"));

    [Fact]
    public void Nova_ignores_short_reports() => Assert.Null(new NovaProProtocol().Parse([0x06, 0xb0, 0]));

    [Fact]
    public void A50_docked_and_out()
    {
        Assert.Equal(new HeadsetState.NotInUse(93), Parse(new A50Protocol(), "02-0C-06-00-06-00-5D-00-01"));
        Assert.Equal(new HeadsetState.InUse(93), Parse(new A50Protocol(), "02-0C-06-00-06-00-5D-00-00"));
    }

    [Fact]
    public void A50_ignores_other_reports() => Assert.Null(Parse(new A50Protocol(), "02-0C-06-00-05-00-5D-00-01"));

    [Fact]
    public void Only_the_answering_nova_collection_matches()
    {
        const string path = @"\\?\hid#vid_1038&pid_12e0&mi_04&col01#b&0&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";
        Assert.True(new NovaProProtocol().Matches(path, 0xffc0));
        Assert.False(new NovaProProtocol().Matches(path, 0xff00));
        Assert.False(new A50Protocol().Matches(path, 0xffc0));
    }

    [Fact]
    public void Requests_are_unchanged()
    {
        Assert.Equal("020C0300060C", Convert.ToHexString(new A50Protocol().Request.AsSpan(0, 6)));
        Assert.Equal("06B000", Convert.ToHexString(new NovaProProtocol().Request.AsSpan(0, 3)));
        Assert.All(HeadsetProtocol.All, p => Assert.Equal(64, p.Request.Length));
    }
}
