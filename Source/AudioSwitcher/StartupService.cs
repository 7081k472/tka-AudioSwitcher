using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using Microsoft.Win32;

namespace Tka.AudioSwitcher;

public sealed record StartupState(bool Exists, bool Current, bool Owned, bool WindowsDisabled);
public sealed class StartupService
{
    private const string Marker = "tka-AudioSwitcher managed Windows startup";
    private readonly string target;
    private readonly bool systemFolder;
    public string LinkPath { get; }
    public StartupService(string? folder = null, string? executable = null)
    {
        systemFolder = folder is null;
        target = Path.GetFullPath(executable ?? Environment.ProcessPath!);
        LinkPath = Path.Combine(folder ?? Environment.GetFolderPath(Environment.SpecialFolder.Startup), "tka-AudioSwitcher.lnk");
    }
    public StartupState Inspect()
    {
        if (!File.Exists(LinkPath)) return new(false, false, true, false);
        var instance = (IShellLink)new ShellLink();
        try
        {
            ((IPersistFile)instance).Load(LinkPath, 0);
            var path = new StringBuilder(32768); instance.GetPath(path, path.Capacity, IntPtr.Zero, 4);
            var args = new StringBuilder(1024); instance.GetArguments(args, args.Capacity);
            var description = new StringBuilder(1024); instance.GetDescription(description, description.Capacity);
            bool owned = description.ToString() == Marker;
            bool current = owned && string.Equals(Path.GetFullPath(path.ToString()), target, StringComparison.OrdinalIgnoreCase) && args.ToString() == "--autostart";
            bool disabled = false;
            if (systemFolder)
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder");
                disabled = key?.GetValue(Path.GetFileName(LinkPath)) is byte[] bytes && bytes.Length > 0 && bytes[0] == 3;
            }
            return new(true, current, owned, disabled);
        }
        finally { Marshal.ReleaseComObject(instance); }
    }
    public void SetEnabled(bool enabled)
    {
        var state = Inspect();
        if (state.Exists && !state.Owned) throw new IOException(Loc.T("Die vorhandene Autostart-Verknüpfung wurde nicht von dieser App angelegt und bleibt unverändert.", "The existing startup shortcut was not created by this app and remains unchanged."));
        if (!enabled) { if (state.Exists) File.Delete(LinkPath); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(LinkPath)!);
        var temporary = Path.Combine(Path.GetDirectoryName(LinkPath)!, ".tka-" + Guid.NewGuid().ToString("N") + ".lnk");
        var instance = (IShellLink)new ShellLink();
        try
        {
            instance.SetPath(target); instance.SetArguments("--autostart"); instance.SetWorkingDirectory(Path.GetDirectoryName(target)!);
            instance.SetDescription(Marker); instance.SetIconLocation(target, 0); instance.SetShowCmd(1);
            ((IPersistFile)instance).Save(temporary, true);
            File.Move(temporary, LinkPath, true);
        }
        finally { Marshal.ReleaseComObject(instance); if (File.Exists(temporary)) File.Delete(temporary); }
    }
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] private class ShellLink { }
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLink
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count, IntPtr data, uint flags);
        void GetIDList(out IntPtr id); void SetIDList(IntPtr id);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int count);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string path);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int count);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
        void GetHotkey(out short key); void SetHotkey(short key); void GetShowCmd(out int command); void SetShowCmd(int command);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved); void Resolve(IntPtr window, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
    }
}
