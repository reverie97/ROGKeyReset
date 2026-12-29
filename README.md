# ROGKeyReset

Armoury Crate can leave Alt+Tab, Alt+F4, and the fan keys disabled on other keyboards after you unplug your ASUS keyboard. ROGKeyReset runs in the system tray and re-enables those shortcuts without changing your keyboard profiles or key assignments.

Not affiliated with ASUS.

## Setup

ROGKeyReset requires Windows 10 or 11, the .NET 10 Desktop Runtime, and an ASUS keyboard configured in Armoury Crate. Elevated rights are not required.

Download `ROGKeyReset.exe` from the [latest release](../../releases/latest) and place it in a writable folder, as the program saves `settings.json` alongside it.

Connect your keyboard, run the program, select the keyboard to watch, and click OK. If you switch between USB, a wireless dongle, and Bluetooth, select the keyboard again in Settings.

## Usage

Double-click the tray icon to enable or disable automatic reset.

Right-click the icon and select "Reset to default now" to unblock shortcuts while the keyboard is still connected.

By default, the blocks return when you reconnect the keyboard. To keep the shortcuts enabled, open Settings and clear "Restore blocked shortcuts when the keyboard reconnects".

## Compatibility

Testing was limited to a ROG Strix Scope II 96 Wireless connected over USB on Windows 11 with Armoury Crate 6.7.8.0. Armoury Crate updates may affect compatibility.

The tray menu shows the last profile saved by Armoury Crate. Switching profiles with the keyboard's hotkeys may leave the displayed name out of date.

If the keyboard is missing from Settings, run `.\ROGKeyReset.exe --test` in PowerShell and reconnect it. This lists connection events without changing any settings.

If the agent does not respond, reconnect your ASUS keyboard and check that `ArmourySwAgent.exe` is running in Task Manager.

## Building

Use the .NET 10 SDK to build, test, and publish the program.

```powershell
dotnet build ROGKeyReset.slnx -c Release
dotnet run --project tests -c Release
dotnet publish src -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true -p:DebugType=none -o publish
```

To include the runtime in the executable, replace `--no-self-contained` with `--self-contained`.

## Uninstall

Disable "Start with Windows" in the tray menu, select "Exit", and delete `ROGKeyReset.exe` and `settings.json`.
