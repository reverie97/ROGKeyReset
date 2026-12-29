using System.Runtime.InteropServices;

namespace ROGKeyReset;

sealed class DeviceWatcher : NativeWindow, IDisposable
{
    const int HeaderSize = 28;    // DEV_BROADCAST_DEVICEINTERFACE up to the name

    readonly nint devices;
    readonly nint display;

    public event Action<bool, string>? KeyboardChanged;
    public event Action? DisplayOn;

    public DeviceWatcher()
    {
        CreateHandle(new CreateParams());

        var filter = new Native.DeviceFilter
        {
            Size = Marshal.SizeOf<Native.DeviceFilter>(),
            Type = Native.InterfaceType,
            Class = Native.KeyboardInterface
        };
        devices = Native.RegisterDeviceNotification(Handle, ref filter, 0);
        if (devices == 0)
            throw new System.ComponentModel.Win32Exception();

        // modern standby laptops don't reliably send the old resume message, the display one covers both
        var guid = Native.DisplayState;
        display = Native.RegisterPowerSettingNotification(Handle, ref guid, 0);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WmDeviceChange && m.WParam is Native.Arrived or Native.Removed && m.LParam != 0
            && Marshal.ReadInt32(m.LParam, 4) == Native.InterfaceType)
        {
            KeyboardChanged?.Invoke(m.WParam == Native.Arrived, Marshal.PtrToStringUni(m.LParam + HeaderSize) ?? "");
        }
        else if (m.Msg == Native.WmPowerBroadcast && m.WParam == Native.PowerSettingChange
            && Marshal.ReadInt32(m.LParam, 20) == 1)
        {
            DisplayOn?.Invoke();
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        Native.UnregisterDeviceNotification(devices);
        if (display != 0)
            Native.UnregisterPowerSettingNotification(display);
        DestroyHandle();
    }
}
