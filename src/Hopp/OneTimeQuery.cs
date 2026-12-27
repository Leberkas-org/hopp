using Hopp.Headsets;
using Hopp.Station;

namespace Hopp;

internal static class OneTimeQuery
{
    public static int ExitCode(HeadsetState state) => state switch
    {
        HeadsetState.NotInUse => 0,
        HeadsetState.InUse => 1,
        _ => 2,
    };

    public static async Task<HeadsetState> RunAsync(IStationFinder finder, TimeSpan timeout)
    {
        try
        {
            using var station = finder.Open();
            if (station is null) return new HeadsetState.Unknown(Language.Text("Ladestation nicht gefunden", "Base station not found"));
            using var limit = new CancellationTokenSource(timeout);
            await station.WriteAsync(station.Protocol.Request).WaitAsync(limit.Token);
            while (true)
            {
                var report = await station.ReadAsync().WaitAsync(limit.Token);
                if (station.Protocol.Parse(report) is { } state) return state;
            }
        }
        catch (OperationCanceledException)
        {
            return new HeadsetState.Unknown(Language.Text("Station antwortet nicht", "Base station does not answer"));
        }
        catch (IOException e)
        {
            return new HeadsetState.Unknown(e.Message);
        }
    }
}
