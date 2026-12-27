using Hopp.Headsets;

namespace Hopp.Station;

/// <summary>Open connection to a base station.</summary>
internal interface IStation : IDisposable
{
    HeadsetProtocol Protocol { get; }
    Task<byte[]> ReadAsync();
    Task WriteAsync(byte[] report);
}

internal interface IStationFinder
{
    /// <summary>Opens the first supported station or returns null.</summary>
    IStation? Open();
}
