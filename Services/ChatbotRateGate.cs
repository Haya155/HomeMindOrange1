namespace HomeMindOrange1.Services;

// Bounded, process-local fixed-window protection. Hash collisions share a limit.
public sealed class ChatbotRateGate
{
    private sealed class Bucket { public long Window; public int Count; }
    private readonly Bucket[] buckets = Enumerable.Range(0, 4096).Select(_ => new Bucket()).ToArray();
    public bool TryAcquire(string key, int limit)
    {
        var bucket = buckets[(int)((uint)StringComparer.Ordinal.GetHashCode(key) % (uint)buckets.Length)];
        var window = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60;
        lock (bucket)
        {
            if (bucket.Window != window) { bucket.Window = window; bucket.Count = 0; }
            if (bucket.Count >= limit) return false;
            bucket.Count++;
            return true;
        }
    }
}
