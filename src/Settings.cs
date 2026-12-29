using System.Text.Json;
using Microsoft.Win32;

namespace ROGKeyReset;

sealed class Settings
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string AppName = "ROGKeyReset";

    static readonly string file = Path.Combine(AppContext.BaseDirectory, "settings.json");
    static readonly JsonSerializerOptions options = new() { WriteIndented = true };

    public Keyboard? Keyboard { get; set; }
    public bool Automatic { get; set; } = true;
    public bool Restore { get; set; } = true;
    public KeyBlocks Saved { get; set; }    // what to put back on reconnect, kept here so it survives a restart

    public static Settings Load()
    {
        try
        {
            return File.Exists(file) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(file)) ?? new() : new();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return new();
        }
    }

    public void Save()
    {
        var temp = file + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, options));
        File.Move(temp, file, true);
    }

    public static bool StartsWithWindows
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(AppName) is string value && value == Command;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value)
                key.SetValue(AppName, Command);
            else
                key.DeleteValue(AppName, false);
        }
    }

    static string Command => $"\"{Environment.ProcessPath}\"";
}
