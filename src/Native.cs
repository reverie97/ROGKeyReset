using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ROGKeyReset;

static class Native
{
    public const int WmCopyData = 0x4A;
    public const int WmDeviceChange = 0x219;
    public const int WmPowerBroadcast = 0x218;
    public const nint Arrived = 0x8000;
    public const nint Removed = 0x8004;
    public const nint PowerSettingChange = 0x8013;
    public const int InterfaceType = 5;
    public const uint AbortIfHung = 2;

    public static readonly Guid KeyboardInterface = new("884b96c3-56ef-11d1-bc8c-00a0c91405dd");
    public static readonly Guid DisplayState = new("6fe69556-704a-47a0-8f24-c28d936fda47");

    [StructLayout(LayoutKind.Sequential)]
    public struct CopyData
    {
        public nint Id;
        public int Size;
        public nint Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DeviceFilter
    {
        public int Size;
        public int Type;
        public int Reserved;
        public Guid Class;
        public short Name;
    }

    // opened without read access, windows doesn't allow more on a keyboard
    public static string? ProductName(string path)
    {
        using var handle = CreateFile(path, 0, 3, 0, 3, 0, 0);
        var buffer = new char[127];
        if (handle.IsInvalid || !HidD_GetProductString(handle, buffer, buffer.Length * 2))
            return null;

        var name = new string(buffer).Split('\0')[0].Trim();
        return name.Length == 0 ? null : name;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern nint FindWindow(string className, string title);

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
    public static extern nint SendMessageTimeout(nint window, int msg, nint wParam, ref CopyData data, uint flags, uint timeout, out nint result);

    [DllImport("user32.dll", EntryPoint = "RegisterDeviceNotificationW", SetLastError = true)]
    public static extern nint RegisterDeviceNotification(nint window, ref DeviceFilter filter, int flags);

    [DllImport("user32.dll")]
    public static extern bool UnregisterDeviceNotification(nint handle);

    [DllImport("user32.dll")]
    public static extern nint RegisterPowerSettingNotification(nint window, ref Guid setting, int flags);

    [DllImport("user32.dll")]
    public static extern bool UnregisterPowerSettingNotification(nint handle);

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_List_SizeW", CharSet = CharSet.Unicode)]
    public static extern int CM_Get_Device_Interface_List_Size(out int size, ref Guid guid, string? device, int flags);

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_ListW", CharSet = CharSet.Unicode)]
    public static extern int CM_Get_Device_Interface_List(ref Guid guid, string? device, [Out] char[] buffer, int size, int flags);

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode)]
    static extern SafeFileHandle CreateFile(string path, uint access, uint share, nint security, uint mode, uint flags, nint template);

    [DllImport("hid.dll", CharSet = CharSet.Unicode)]
    static extern bool HidD_GetProductString(SafeFileHandle handle, [Out] char[] buffer, int size);
}
