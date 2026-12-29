namespace ROGKeyReset;

// detection only. nothing in here talks to armoury crate
sealed class TestForm : Form
{
    readonly ListBox log = new() { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true, AccessibleName = "Events" };
    readonly DeviceWatcher watcher = new();

    public TestForm()
    {
        Text = "Detection test (changes nothing)";
        Icon = new(typeof(TestForm), "app.ico");
        Font = SystemFonts.MessageBoxFont!;
        ClientSize = new(640, 320);
        Padding = new(8);
        Controls.Add(log);

        foreach (var keyboard in Keyboards.Connected())
            Add($"connected: {keyboard}");
        Add("Unplug or connect a keyboard to see its notifications.");

        watcher.KeyboardChanged += (arrived, path) =>
            Add($"{(arrived ? "arrived" : "removed")}: {Keyboards.ParseId(path)?.ToString() ?? "no id"}  {path}");
        watcher.DisplayOn += () => Add("display on");
    }

    void Add(string line)
    {
        log.Items.Add($"{DateTime.Now:HH:mm:ss.fff}  {line}");
        log.TopIndex = log.Items.Count - 1;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        watcher.Dispose();
        base.OnFormClosed(e);
    }
}
