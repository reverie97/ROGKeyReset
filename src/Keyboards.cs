using System.Globalization;
using System.Text.RegularExpressions;

namespace ROGKeyReset;

readonly record struct KeyboardId(ushort Vid, ushort Pid)
{
    public override string ToString() => $"{Vid:X4}:{Pid:X4}";
}

sealed record Keyboard(KeyboardId Id, string Name)
{
    public override string ToString() => $"{Name} ({Id})";
}

static partial class Keyboards
{
    // usb paths have VID_0B05&PID_1AAE, bluetooth ones have VID&020b05_PID&1ab2
    [GeneratedRegex(@"VID[_&](?:[0-9A-F]{2})?([0-9A-F]{4})[_&]PID[_&]([0-9A-F]{4})", RegexOptions.IgnoreCase)]
    private static partial Regex IdPattern();

    public static KeyboardId? ParseId(string path)
    {
        var match = IdPattern().Match(path);
        if (!match.Success)
            return null;

        return new(Hex(match.Groups[1]), Hex(match.Groups[2]));

        static ushort Hex(Group g) => ushort.Parse(g.Value, NumberStyles.HexNumber);
    }

    public static bool IsPresent(KeyboardId id) => Paths().Any(p => ParseId(p) == id);

    // built-in keyboards have no usb id, so they never end up in this list
    public static List<Keyboard> Connected()
    {
        var found = new Dictionary<KeyboardId, Keyboard>();
        foreach (var path in Paths())
        {
            if (ParseId(path) is { } id && !found.ContainsKey(id))
                found[id] = new(id, Native.ProductName(path) ?? "Keyboard");
        }

        return [.. found.Values];
    }

    static string[] Paths()
    {
        var guid = Native.KeyboardInterface;

        // the list can grow between the two calls
        for (var i = 0; i < 3; i++)
        {
            if (Native.CM_Get_Device_Interface_List_Size(out var size, ref guid, null, 0) != 0)
                return [];

            var buffer = new char[size];
            if (Native.CM_Get_Device_Interface_List(ref guid, null, buffer, size, 0) == 0)
                return new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        }

        return [];
    }
}
