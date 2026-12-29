namespace ROGKeyReset.Tests;

// a clock that only moves when told to
sealed class ManualTime : TimeProvider
{
    readonly List<ManualTimer> timers = [];
    TimeSpan now;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan due, TimeSpan period)
    {
        var timer = new ManualTimer(this, () => callback(state));
        timer.Change(due, period);
        timers.Add(timer);
        return timer;
    }

    public void Advance(int ms)
    {
        now += TimeSpan.FromMilliseconds(ms);
        foreach (var timer in timers)
            timer.Check();
    }

    sealed class ManualTimer(ManualTime time, Action fire) : ITimer
    {
        TimeSpan? due;

        public bool Change(TimeSpan delay, TimeSpan period)
        {
            due = delay == Timeout.InfiniteTimeSpan ? null : time.now + delay;
            return true;
        }

        public void Check()
        {
            if (due is not { } at || time.now < at)
                return;

            due = null;
            fire();
        }

        public void Dispose() => due = null;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return default;
        }
    }
}
