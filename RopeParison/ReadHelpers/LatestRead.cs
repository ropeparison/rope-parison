namespace RopeParison.ReadHelpers;

// Each request owns its source until it completes. Cancelling an older request
// must not dispose its token while EF is still registering cancellation handlers.
public sealed class LatestRead : IDisposable
{
    private CancellationTokenSource? current;
    private bool disposed;

    public Lease Begin()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        current?.Cancel();
        current = new CancellationTokenSource();
        return new(this, current);
    }

    public void Dispose() { disposed = true; current?.Cancel(); current = null; }

    public sealed class Lease : IDisposable
    {
        private readonly LatestRead owner;
        private readonly CancellationTokenSource source;
        internal Lease(LatestRead owner, CancellationTokenSource source) { this.owner = owner; this.source = source; }
        public CancellationToken Token => source.Token;
        public bool IsCurrent => !owner.disposed && ReferenceEquals(owner.current, source) && !source.IsCancellationRequested;
        public void Dispose() { if (ReferenceEquals(owner.current, source)) owner.current = null; source.Dispose(); }
    }
}
