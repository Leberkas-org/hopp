using Hopp.Headsets;

namespace Hopp.Station;

/// <summary>Open connection to a base station.</summary>
internal interface IStation : IDisposable
{
    HeadsetProtocol Protocol { get; }

    /// <summary>Device path in Windows.</summary>
    string Path { get; }

    Task<byte[]> ReadAsync();
    Task WriteAsync(byte[] report);

    /// <summary>Sends the same report over the control endpoint, which may still work when <see cref="WriteAsync"/> gets no answer.</summary>
    Task WriteControlAsync(byte[] report);
}

internal interface IStationFinder
{
    /// <summary>Opens the first supported station or returns null.</summary>
    IStation? Open();
}
