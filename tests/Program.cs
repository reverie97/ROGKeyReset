using ROGKeyReset;
using ROGKeyReset.Tests;

var game = new KeyBlocks(true, true, false);
var failed = 0;

Test("disconnect clears the blocks and remembers them", () =>
{
    var agent = new FakeAgent { Blocks = game };
    var resetter = agent.Resetter();
    Equal(Outcome.Cleared, resetter.Update(false));
    Equal(default, agent.Blocks);
    Equal(game, resetter.Saved);
});

Test("disconnect with nothing blocked sends nothing", () =>
{
    var agent = new FakeAgent();
    Equal(Outcome.Nothing, agent.Resetter().Update(false));
    Equal(0, agent.Sent);
});

Test("reconnect restores the blocks once", () =>
{
    var agent = new FakeAgent { Blocks = game };
    var resetter = agent.Resetter();
    resetter.Update(false);
    Equal(Outcome.Restored, resetter.Update(true));
    Equal(game, agent.Blocks);
    Equal(Outcome.Nothing, resetter.Update(true));
    Equal(2, agent.Sent);
});

Test("reconnect with restore off leaves shortcuts enabled", () =>
{
    var agent = new FakeAgent { Blocks = game };
    var resetter = agent.Resetter();
    resetter.Restore = false;
    resetter.Update(false);
    Equal(Outcome.Nothing, resetter.Update(true));
    Equal(default, agent.Blocks);
    Equal(default, resetter.Saved);
});

Test("reconnect keeps blocks armoury crate already set", () =>
{
    var agent = new FakeAgent { Blocks = game };
    var resetter = agent.Resetter();
    resetter.Update(false);
    var newer = new KeyBlocks(false, true, false);
    agent.Blocks = newer;
    Equal(Outcome.Nothing, resetter.Update(true));
    Equal(newer, agent.Blocks);
});

Test("repeated disconnects don't lose the saved blocks", () =>
{
    var agent = new FakeAgent { Blocks = game };
    var resetter = agent.Resetter();
    for (var i = 0; i < 5; i++)
        resetter.Update(false);
    Equal(1, agent.Sent);
    Equal(game, resetter.Saved);
});

Test("connected keyboard is never touched", () =>
{
    var agent = new FakeAgent { Blocks = game };
    Equal(Outcome.Nothing, agent.Resetter().Update(true));
    Equal(0, agent.Sent);
});

Test("agent not running can be retried", () =>
{
    var agent = new FakeAgent { Blocks = game, Running = false };
    var resetter = agent.Resetter();
    Equal(Outcome.Failed, resetter.Update(false));
    Equal(default, resetter.Saved);
    agent.Running = true;
    Equal(Outcome.Cleared, resetter.Update(false));

    agent.Running = false;
    Equal(Outcome.Failed, resetter.Update(true));
    Equal(game, resetter.Saved);
    agent.Running = true;
    Equal(Outcome.Restored, resetter.Update(true));
});

Test("reconnect after a restart still restores", () =>
{
    var agent = new FakeAgent();
    var resetter = agent.Resetter();
    resetter.Saved = game;
    Equal(Outcome.Restored, resetter.Update(true));
    Equal(game, agent.Blocks);
});

Test("a burst of notifications runs once", () =>
{
    var time = new ManualTime();
    var runs = 0;
    using var debounce = new Debounce(time, TimeSpan.FromMilliseconds(1000), () => runs++);
    for (var i = 0; i < 8; i++)
    {
        debounce.Hit();
        time.Advance(100);
    }

    Equal(0, runs);
    time.Advance(900);
    Equal(1, runs);
    time.Advance(5000);
    Equal(1, runs);
    debounce.Hit();
    time.Advance(1000);
    Equal(2, runs);
});

Test("quick unplug and replug changes nothing", () =>
{
    var agent = new FakeAgent { Blocks = game };
    var resetter = agent.Resetter();
    var time = new ManualTime();
    var present = true;
    using var debounce = new Debounce(time, TimeSpan.FromMilliseconds(1000), () => resetter.Update(present));
    present = false;
    debounce.Hit();
    time.Advance(300);
    present = true;
    debounce.Hit();
    time.Advance(1000);
    Equal(0, agent.Sent);
    Equal(game, agent.Blocks);
});

Test("device ids are read from usb and bluetooth paths", () =>
{
    var rog = new KeyboardId(0x0B05, 0x1AAE);
    Equal(rog, Keyboards.ParseId(@"\\?\HID#VID_0B05&PID_1AAE&MI_00#7&3858433e&0&0000#{884b96c3-56ef-11d1-bc8c-00a0c91405dd}"));
    Equal(rog, Keyboards.ParseId(@"\\?\hid#vid_0b05&pid_1aae&mi_03#7&20873975&0&0000#{884b96c3-56ef-11d1-bc8c-00a0c91405dd}"));
    Equal(new KeyboardId(0x0B05, 0x1AB2), Keyboards.ParseId(@"\\?\HID#{00001812-0000-1000-8000-00805f9b34fb}_Dev_VID&020b05_PID&1ab2_REV&0001"));
    Equal(null, Keyboards.ParseId(@"\\?\ACPI#10251749#4&1ce6eab1&0"));
    Equal(null, Keyboards.ParseId(""));
});

Test("blocks survive a trip through xml", () =>
{
    foreach (var blocks in new KeyBlocks[] { default, game, new(false, false, true), new(true, false, true) })
        Equal(blocks, KeyBlocks.Parse(blocks.ToXml()));
    Equal(default, KeyBlocks.Parse("<root />"));
});

Console.WriteLine(failed == 0 ? "all passed" : $"{failed} failed");
return failed;

void Test(string name, Action body)
{
    try
    {
        body();
        Console.WriteLine($"ok    {name}");
    }
    catch (Exception e)
    {
        failed++;
        Console.WriteLine($"FAIL  {name}: {e.Message}");
    }
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"expected {expected}, got {actual}");
}

sealed class FakeAgent
{
    public KeyBlocks Blocks;
    public bool Running = true;
    public int Sent;

    public Resetter Resetter() => new(() => Blocks, blocks =>
    {
        if (!Running)
            return false;

        Sent++;
        Blocks = blocks;
        return true;
    });
}
