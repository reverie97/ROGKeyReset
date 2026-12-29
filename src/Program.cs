namespace ROGKeyReset;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Contains("--test"))
        {
            Application.Run(new TestForm());
            return;
        }

        using var mutex = new Mutex(true, "ROGKeyReset", out var first);
        if (!first)
        {
            MessageBox.Show("ROGKeyReset is already running. Its icon is in the system tray.", "ROGKeyReset",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.Run(new TrayApp());
    }
}
