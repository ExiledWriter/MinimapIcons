namespace MinimapIcons;

/// <summary>Successful icons live on the entity; this tracks skipped/unfinished builds.</summary>
internal sealed class IconBuildAttempt
{
    internal const int RetryIntervalMs = 250;
    private int _version = int.MinValue;
    private long _retryAfter;
    private bool _permanentlySkipped;

    internal bool IsDue(int version, long now)
    {
        if (_version != version)
        {
            _version = version;
            _retryAfter = 0;
            _permanentlySkipped = false;
        }
        return !_permanentlySkipped && now >= _retryAfter;
    }
    internal void Skip() => _permanentlySkipped = true;
    internal void Retry(long now) => _retryAfter = now + RetryIntervalMs;
}
