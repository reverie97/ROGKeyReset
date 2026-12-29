namespace ROGKeyReset;

sealed class SettingsForm : Form
{
    readonly ComboBox keyboards = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 430, AccessibleName = "Keyboard" };
    readonly CheckBox restore = new() { Text = "&Restore blocked shortcuts when the keyboard reconnects", AutoSize = true };

    public Keyboard? Selected => keyboards.SelectedItem as Keyboard;
    public bool RestoreOnReconnect => restore.Checked;

    public SettingsForm(Settings settings)
    {
        Text = "ROGKeyReset settings";
        Icon = new(typeof(SettingsForm), "app.ico");
        Font = SystemFonts.MessageBoxFont!;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new(96, 96);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new(10);

        var found = Keyboards.Connected();
        if (settings.Keyboard is { } saved && found.All(k => k.Id != saved.Id))
            found.Add(saved);
        keyboards.Items.AddRange([.. found]);
        keyboards.SelectedItem = found.Find(k => k.Id == settings.Keyboard?.Id)
            ?? found.Find(k => k.Id.Vid == 0x0B05)
            ?? found.FirstOrDefault();
        restore.Checked = settings.Restore;

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true, Enabled = Selected != null };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        AcceptButton = ok;
        CancelButton = cancel;

        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, WrapContents = false };
        buttons.Controls.AddRange([ok, cancel]);

        var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
        layout.Controls.Add(new Label { Text = "&Keyboard to watch:", AutoSize = true, Margin = new(3, 3, 3, 0) });
        layout.Controls.Add(keyboards);
        layout.Controls.Add(new Label
        {
            Text = "(connect the keyboard before opening this window if it isn't listed)",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Margin = new(3, 0, 3, 8)
        });
        layout.Controls.Add(restore);
        layout.Controls.Add(buttons);
        Controls.Add(layout);
    }
}
