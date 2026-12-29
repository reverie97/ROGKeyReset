namespace ROGKeyReset;

// one keyboard shows up as several devices, so a single unplug sends a burst of notifications
sealed class Debounce : IDisposable
{
    readonly ITimer timer;
    readonly TimeSpan delay;

    public Debounce(TimeProvider time, TimeSpan delay, Action action)
    {
        this.delay = delay;
        timer = time.CreateTimer(_ => action(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public void Hit() => timer.Change(delay, Timeout.InfiniteTimeSpan);

    public void Dispose() => timer.Dispose();
}
