namespace Asl3Saytime.Playback;

internal sealed class AnnouncementLock : IDisposable
{
    private readonly FileStream _stream;

    private AnnouncementLock(FileStream stream)
    {
        _stream = stream;
    }

    public static AnnouncementLock Acquire(string runtimeDir)
    {
        Directory.CreateDirectory(runtimeDir);
        var path = Path.Combine(runtimeDir, "announce.lock");
        try
        {
            var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            return new AnnouncementLock(stream);
        }
        catch (IOException ex)
        {
            throw new InvalidOperationException("Another announcement is already running.", ex);
        }
    }

    public void Dispose()
    {
        _stream.Dispose();
    }
}
