namespace Asl3Saytime.Playback;

internal interface IAsteriskPlayer
{
    Task PlayLocalAsync(string node, string fileWithoutExtension, CancellationToken cancellationToken);
    Task<bool> CanQueryCliAsync(CancellationToken cancellationToken);
}
