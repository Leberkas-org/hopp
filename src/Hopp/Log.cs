using System.Globalization;

namespace Hopp;

/// <summary>Writes to the console and to a file. A locked log does not end the program.</summary>
internal sealed class Log(string file, long maxBytes = 500_000)
{
    private readonly Lock _lock = new();

    public void Write(string text)
    {
        var line = $"[{DateTime.Now.ToString("dd.MM.yyyy, HH:mm:ss", CultureInfo.InvariantCulture)}] {text}";
        lock (_lock)
        {
            try
            {
                Console.WriteLine(line);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                if (File.Exists(file) && new FileInfo(file).Length > maxBytes) File.Delete(file);
                File.AppendAllText(file, line + Environment.NewLine);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}
