using Hopp.Headsets;

namespace Hopp.Station;

/// <summary>Offene Verbindung zu einer Ladestation.</summary>
internal interface IStation : IDisposable
{
    HeadsetProtocol Protocol { get; }
    Task<byte[]> ReadAsync();
    Task WriteAsync(byte[] report);
}

internal interface IStationFinder
{
    /// <summary>Öffnet die erste unterstützte Station oder liefert null.</summary>
    IStation? Open();
}
