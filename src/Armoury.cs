using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.Win32;

namespace ROGKeyReset;

static class Armoury
{
    const int GamingMode = 0xA1;    // the only agent command used here
    const string DeviceKey = @"SOFTWARE\WOW6432Node\ASUS\ArmouryDevice";

    static readonly string keyboardDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"ASUS\Framework\keyboard");

    static string? BlocksFile()
    {
        using var key = Registry.LocalMachine.OpenSubKey(DeviceKey);
        return key?.GetValue("Installation location") is string dir
            ? Path.Combine(dir, @"dll\SwAgent\GamingInfomation.xml")    // asus' spelling
            : null;
    }

    public static bool Installed() => File.Exists(BlocksFile());

    public static KeyBlocks ReadBlocks()
    {
        try
        {
            return BlocksFile() is { } path && File.Exists(path) ? KeyBlocks.Parse(File.ReadAllText(path)) : default;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return default;
        }
    }

    public static bool SendBlocks(KeyBlocks blocks)
    {
        var window = Native.FindWindow("ArmourySwAgentClass", "ArmourySwAgentName");
        if (window == 0)
            return false;

        var xml = blocks.ToXml();
        var text = Marshal.StringToHGlobalUni(xml);
        try
        {
            var data = new Native.CopyData { Id = GamingMode, Size = (xml.Length + 1) * 2, Data = text };
            if (Native.SendMessageTimeout(window, Native.WmCopyData, 0, ref data, Native.AbortIfHung, 3000, out _) == 0)
                return false;
        }
        finally
        {
            Marshal.FreeHGlobal(text);
        }

        // the agent saves what it was sent before replying
        return ReadBlocks() == blocks;
    }

    // armoury crate's own record. switching with the keyboard's hotkeys may not update it
    public static string? ProfileName(KeyboardId id)
    {
        if (!Directory.Exists(keyboardDir))
            return null;

        try
        {
            foreach (var file in new DirectoryInfo(keyboardDir)
                .EnumerateFiles("config*.xml", SearchOption.AllDirectories)
                .OrderByDescending(f => f.LastWriteTimeUtc))
            {
                var device = XDocument.Load(file.FullName).Descendants("device").FirstOrDefault();
                if (device?.Attribute("key")?.Value != id.Pid.ToString())
                    continue;

                // url-encoded json inside base64 inside xml
                var raw = Convert.FromBase64String(device.Descendants("file_data").First().Value);
                using var json = JsonDocument.Parse(Uri.UnescapeDataString(Encoding.UTF8.GetString(raw)));
                return json.RootElement.GetProperty("currProfile").GetProperty("name").GetString();
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Xml.XmlException
            or FormatException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
        }

        return null;
    }
}
