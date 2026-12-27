using System.Diagnostics;
using System.IO.Pipes;

namespace Hopp;

/// <summary>Makes sure the program runs only once per sign-in, and sends commands to the running one.</summary>
internal sealed class SingleInstance : IDisposable
{
    public const string StopCommand = "stop", SettingsCommand = "settings";

    private readonly Mutex _mutex;
    private readonly string _pipe;
    private readonly CancellationTokenSource _stop = new();

    private SingleInstance(Mutex mutex, string pipe)
    {
        _mutex = mutex;
        _pipe = pipe;
    }

    /// <summary>Returns null if the program is already running.</summary>
    public static SingleInstance? TryAcquire(string name)
    {
        var mutex = new Mutex(false, $@"Local\{name}", out var created);
        if (created) return new SingleInstance(mutex, PipeName(name));
        mutex.Dispose();
        return null;
    }

    public static bool Send(string name, string command)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", PipeName(name), PipeDirection.Out, PipeOptions.CurrentUserOnly);
            pipe.Connect(2000);
            using var writer = new StreamWriter(pipe);
            writer.WriteLine(command);
            return true;
        }
        catch (Exception e) when (e is IOException or TimeoutException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public async Task ListenAsync(Action<string> onCommand)
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await using var pipe = new NamedPipeServerStream(_pipe, PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(_stop.Token);
                using var reader = new StreamReader(pipe);
                // A program that connects and sends nothing must not block the pipe.
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
                limit.CancelAfter(2000);
                if (await reader.ReadLineAsync(limit.Token) is { } command) onCommand(command);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(1000);
            }
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        _mutex.Dispose();
    }

    private static string PipeName(string name)
    {
        using var process = Process.GetCurrentProcess();
        return $"{name}-{process.SessionId}";
    }
}
