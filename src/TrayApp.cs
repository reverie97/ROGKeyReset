namespace ROGKeyReset;

sealed class TrayApp : ApplicationContext
{
    const int SettleMs = 1000;
    const int RetryMs = 2000;    // the agent can take a few seconds to start after the keyboard connects
    const int MaxRetries = 5;

    readonly Settings settings = Settings.Load();
    readonly Resetter resetter = new(Armoury.ReadBlocks, Armoury.SendBlocks);
    readonly DeviceWatcher watcher = new();
    readonly Debounce settle;
    readonly Debounce retry;
    readonly NotifyIcon tray;
    readonly ToolStripMenuItem status = new() { Enabled = false };
    readonly ToolStripMenuItem profile = new() { Enabled = false };
    readonly ToolStripMenuItem automatic;
    readonly ToolStripMenuItem startup;
    int retries;
    bool settingsOpen;

    public TrayApp()
    {
        var ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        settle = new(TimeProvider.System, TimeSpan.FromMilliseconds(SettleMs), () => ui.Post(_ => Apply(), null));
        retry = new(TimeProvider.System, TimeSpan.FromMilliseconds(RetryMs), () => ui.Post(_ => Apply(), null));

        automatic = new("&Automatic reset", null, (_, _) => ToggleAutomatic());
        automatic.Font = new(automatic.Font, FontStyle.Bold);
        startup = new("Start with &Windows", null, (_, _) => Settings.StartsWithWindows = !Settings.StartsWithWindows);

        var menu = new ContextMenuStrip();
        menu.Items.AddRange([
            status,
            profile,
            new ToolStripSeparator(),
            automatic,
            new ToolStripMenuItem("&Reset to default now", null, (_, _) => ResetNow()),
            new ToolStripSeparator(),
            startup,
            new ToolStripMenuItem("&Settings...", null, (_, _) => ShowSettings()),
            new ToolStripSeparator(),
            new ToolStripMenuItem("E&xit", null, (_, _) => ExitThread())
        ]);
        menu.Opening += (_, _) => RefreshMenu();

        using var icon = new Icon(typeof(TrayApp), "app.ico");
        tray = new() { Icon = new(icon, SystemInformation.SmallIconSize), Text = "ROGKeyReset", ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += (_, _) => ToggleAutomatic();

        resetter.Saved = settings.Saved;
        resetter.Restore = settings.Restore;

        watcher.KeyboardChanged += (_, path) =>
        {
            if (settings.Keyboard is { } keyboard && Keyboards.ParseId(path) == keyboard.Id)
                Recheck();
        };
        watcher.DisplayOn += Recheck;

        RefreshMenu();
        if (settings.Keyboard == null)
            ui.Post(_ => ShowSettings(), null);
        else
            Recheck();
    }

    void Recheck()
    {
        retries = 0;
        settle.Hit();
    }

    void Apply()
    {
        if (!settings.Automatic || settings.Keyboard is not { } keyboard)
            return;

        var before = resetter.Saved;
        var outcome = resetter.Update(Keyboards.IsPresent(keyboard.Id));

        if (outcome == Outcome.Failed && ++retries <= MaxRetries)
            retry.Hit();
        else if (outcome == Outcome.Cleared)
            Notify($"Keyboard disconnected. Unblocked: {resetter.Saved}.");
        else if (outcome == Outcome.Restored)
            Notify($"Keyboard connected. Blocked again: {before}.");

        if (settings.Saved != resetter.Saved)
        {
            settings.Saved = resetter.Saved;
            Save();
        }
    }

    void ResetNow()
    {
        if (!Armoury.Installed())
            Notify("Armoury Crate's keyboard settings were not found.");
        else if (!Armoury.ReadBlocks().Any())
            Notify("No shortcuts are blocked.");
        else if (Armoury.SendBlocks(default))
            Notify("Blocked shortcuts are enabled again.");
        else
            Notify("Armoury Crate's agent did not respond. It only runs after an ASUS device has been connected.");
    }

    void ToggleAutomatic()
    {
        settings.Automatic = !settings.Automatic;
        Save();
        if (settings.Automatic)
            Recheck();
    }

    void ShowSettings()
    {
        if (settingsOpen)
            return;

        settingsOpen = true;
        using var form = new SettingsForm(settings);
        var result = form.ShowDialog();
        settingsOpen = false;
        if (result != DialogResult.OK)
            return;

        // saved blocks belong to the old keyboard
        if (settings.Keyboard?.Id != form.Selected?.Id)
            settings.Saved = resetter.Saved = default;

        settings.Keyboard = form.Selected;
        settings.Restore = resetter.Restore = form.RestoreOnReconnect;
        Save();
        Recheck();
    }

    void RefreshMenu()
    {
        var keyboard = settings.Keyboard;
        status.Text = keyboard == null ? "No keyboard selected"
            : $"{keyboard.Name}: {(Keyboards.IsPresent(keyboard.Id) ? "connected" : "disconnected")}";
        profile.Text = $"Profile: {(keyboard == null ? null : Armoury.ProfileName(keyboard.Id)) ?? "unknown"}";
        automatic.Checked = settings.Automatic;
        startup.Checked = Settings.StartsWithWindows;
    }

    void Save()
    {
        try
        {
            settings.Save();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Notify("Settings could not be saved. Move the program to a folder you can write to.");
        }
    }

    void Notify(string text) => tray.ShowBalloonTip(3000, "ROGKeyReset", text, ToolTipIcon.None);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            tray.Dispose();
            watcher.Dispose();
            settle.Dispose();
            retry.Dispose();
        }

        base.Dispose(disposing);
    }
}
