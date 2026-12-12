using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Tka.AudioSwitcher;

public enum Flow { Output, Input }
public enum Role { Console, Multimedia, Communications }
public sealed record Endpoint(string Id, string Name, Flow Flow, uint? FormFactor = null);
public sealed record Level(float Volume, bool Muted);
/// <summary>An application audio session that is currently playing/recording on an endpoint.</summary>
public sealed record AppSession(uint ProcessId, string EndpointId, Flow Flow);
public interface IAudioService : IDisposable
{
    IReadOnlyList<Endpoint> Enumerate();
    string? Default(Flow flow, Role role);
    void SetDefault(string id, Role role);
    Level GetLevel(string id);
    void SetVolume(string id, float level);
    void SetMute(string id, bool mute);
    float GetPeak(string id);
    void ReleaseMeters();
    /// <summary>Active (not inactive/expired) non-system sessions on all active endpoints of a flow.</summary>
    IReadOnlyList<AppSession> ActiveSessions(Flow flow);
    /// <summary>Per-app device chosen in Windows (Settings › Volume mixer); null when the app follows the default.</summary>
    string? GetAppEndpoint(uint processId, Flow flow, Role role);
    /// <summary>Sets (endpoint id) or clears (null) the per-app device. Windows migrates the app's streams.</summary>
    void SetAppEndpoint(uint processId, Flow flow, Role role, string? endpointId);
    /// <summary>Bluetooth device address of a classic Bluetooth endpoint; null for other endpoints.</summary>
    string? BluetoothAddress(string endpointId);
    /// <summary>
    /// Raised (on any thread) when endpoints are added, removed, change state or a default changes.
    /// Bluetooth disconnects are reported by Windows only ~15 s later; see <see cref="BluetoothConnectionState"/>.
    /// </summary>
    event Action? DevicesChanged;
    /// <summary>
    /// Cheap snapshot of the connection flags of the Bluetooth headsets seen by the last
    /// <see cref="Enumerate"/>; it changes immediately when a headset connects or disconnects.
    /// </summary>
    string BluetoothConnectionState();
}
public sealed class SwitchFailure : Exception
{
    public bool Restored { get; }
    public SwitchFailure(bool restored, Exception cause) : base(cause.Message, cause) { Restored = restored; }
}
public static class DeviceSwitch
{
    public static void Apply(IAudioService audio, Endpoint endpoint, bool communications)
    {
        if (!audio.Enumerate().Any(e => e.Id == endpoint.Id && e.Flow == endpoint.Flow))
            throw new InvalidOperationException(Loc.T("Das Gerät ist nicht mehr verbunden.", "The device is no longer connected."));
        Role[] roles = communications ? new[] { Role.Console, Role.Multimedia, Role.Communications } : new[] { Role.Console, Role.Multimedia };
        var previous = roles.ToDictionary(role => role, role => audio.Default(endpoint.Flow, role));
        try
        {
            // Rewriting unchanged roles produces needless device-change events
            // in communications apps. Still verify every requested role below.
            foreach (var role in roles)
                if (previous[role] != endpoint.Id) audio.SetDefault(endpoint.Id, role);
            foreach (var role in roles)
                if (audio.Default(endpoint.Flow, role) != endpoint.Id) throw new InvalidOperationException(Loc.T("Windows hat den Wechsel nicht bestätigt.", "Windows did not confirm the switch."));
        }
        catch (Exception error)
        {
            var restored = true;
            foreach (var role in roles)
            {
                try
                {
                    // Avoid overwriting an independent external change made during the operation.
                    var current = audio.Default(endpoint.Flow, role);
                    if (current == previous[role]) continue;
                    if (current != endpoint.Id || previous[role] is not string old) { restored = false; continue; }
                    audio.SetDefault(old, role);
                    restored &= audio.Default(endpoint.Flow, role) == old;
                }
                catch { restored = false; }
            }
            throw new SwitchFailure(restored, error);
        }
    }

    public sealed record MoveResult(int Moved, int KeptOwnChoice, int Failed);

    /// <summary>
    /// Many applications keep an already open stream on the previous device when only the
    /// Windows default changes. Briefly assigning the new device per app makes Windows migrate
    /// the running streams; the assignment is cleared again right away so the app keeps
    /// following the Windows default afterwards. Apps with a deliberate per-app device
    /// selection in Windows are left untouched.
    /// </summary>
    public static MoveResult MoveRunningApps(IAudioService audio, Endpoint target, bool communications)
    {
        Role[] roles = communications ? new[] { Role.Console, Role.Multimedia, Role.Communications } : new[] { Role.Console, Role.Multimedia };
        int self = Environment.ProcessId, moved = 0, kept = 0, failed = 0;
        var processes = audio.ActiveSessions(target.Flow)
            .Where(s => s.EndpointId != target.Id && s.ProcessId != 0 && s.ProcessId != self)
            .Select(s => s.ProcessId).Distinct().ToList();
        foreach (var pid in processes)
        {
            bool ownChoice;
            try { ownChoice = roles.Any(role => audio.GetAppEndpoint(pid, target.Flow, role) is not null); }
            catch { failed++; continue; }
            if (ownChoice) { kept++; continue; }
            var written = new List<Role>();
            bool ok = true;
            try { foreach (var role in roles) { written.Add(role); audio.SetAppEndpoint(pid, target.Flow, role, target.Id); } }
            catch { ok = false; }
            // Never leave a persisted per-app assignment behind: the app keeps following the default.
            foreach (var role in written)
                try { audio.SetAppEndpoint(pid, target.Flow, role, null); } catch { ok = false; }
            if (ok) moved++; else failed++;
        }
        return new(moved, kept, failed);
    }

    /// <summary>Process ids that are still actively streaming on a different endpoint of the flow.</summary>
    public static IReadOnlyList<uint> StillElsewhere(IAudioService audio, Endpoint target) =>
        audio.ActiveSessions(target.Flow).Where(s => s.EndpointId != target.Id && s.ProcessId != 0 && s.ProcessId != Environment.ProcessId)
            .Select(s => s.ProcessId).Distinct().ToList();
}

// Observe only: never fight another application's later choice with background writes.
public sealed class SwitchWatch
{
    private readonly Dictionary<Flow, (string Id, bool Communications, DateTimeOffset Until)> pending = new();
    public void Track(Endpoint endpoint, bool communications, DateTimeOffset now) => pending[endpoint.Flow] = (endpoint.Id, communications, now.AddSeconds(6));
    public bool WasOverridden(IAudioService audio, DateTimeOffset now)
    {
        bool changed = false;
        foreach (var (flow, expected) in pending.ToArray())
        {
            if (now > expected.Until) { pending.Remove(flow); continue; }
            if (Enum.GetValues<Role>().Where(r => expected.Communications || r != Role.Communications).Any(r => audio.Default(flow, r) != expected.Id))
            { pending.Remove(flow); changed = true; }
        }
        return changed;
    }
}

public sealed class CoreAudio : IAudioService
{
    private readonly Dictionary<string, IAudioMeterInformation> meters = new();
    private readonly IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)new DeviceEnumerator();
    private readonly NotificationClient notifications = new();
    private bool notificationsRegistered;
    internal bool NotificationsRegistered => notificationsRegistered;
    public event Action? DevicesChanged;
    public CoreAudio()
    {
        notifications.Changed = () => DevicesChanged?.Invoke();
        // Without notifications the callers fall back to polling, so a failure is not fatal.
        notificationsRegistered = enumerator.RegisterEndpointNotificationCallback(notifications) >= 0;
    }
    private static void Check(int hr) => Marshal.ThrowExceptionForHR(hr);
    private static void Release(object? value) { if (value is not null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value); }
    public IReadOnlyList<Endpoint> Enumerate()
    {
        var endpoints = new List<Endpoint>();
        foreach (var flow in Enum.GetValues<Flow>())
        {
            Check(enumerator.EnumAudioEndpoints((int)flow, 1, out var collection));
            try
            {
                Check(collection.GetCount(out var count));
                for (uint i = 0; i < count; i++)
                {
                    Check(collection.Item(i, out var device));
                    try
                    {
                        Check(device.GetId(out var id));
                        Check(device.OpenPropertyStore(0, out var store));
                        try
                        {
                            var key = new PropertyKey { Format = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), Id = 14 };
                            Check(store.GetValue(ref key, out var value));
                            string name;
                            try { name = value.Type == 31 ? Marshal.PtrToStringUni(value.Pointer) ?? id : id; }
                            finally { PropVariantClear(ref value); }
                            var formKey = new PropertyKey { Format = new Guid("1da5d803-d492-4edd-8c23-e0c0ffee7f0e"), Id = 0 };
                            uint? formFactor = null;
                            if (store.GetValue(ref formKey, out var form) >= 0)
                            {
                                try { if (form.Type == 19) formFactor = form.UInt; }
                                finally { PropVariantClear(ref form); }
                            }
                            if (!BluetoothDisconnected(id)) endpoints.Add(new(id, name, flow, formFactor));
                        }
                        finally { Release(store); }
                    }
                    finally { Release(device); }
                }
            }
            finally { Release(collection); }
        }
        return endpoints;
    }
    public string? Default(Flow flow, Role role)
    {
        var hr = enumerator.GetDefaultAudioEndpoint((int)flow, (int)role, out var device);
        if (hr == unchecked((int)0x80070490)) return null; // No default endpoint.
        Check(hr);
        try { Check(device.GetId(out var id)); return id; }
        finally { Release(device); }
    }
    public void SetDefault(string id, Role role)
    {
        var policy = (IPolicyConfig)new PolicyClient();
        try { Check(policy.SetDefaultEndpoint(id, (int)role)); }
        finally { Release(policy); }
    }
    private T Volume<T>(string id, Func<IAudioEndpointVolume, T> action)
    {
        Check(enumerator.GetDevice(id, out var device));
        object? instance = null;
        try
        {
            Guid iid = typeof(IAudioEndpointVolume).GUID;
            Check(device.Activate(ref iid, 23, IntPtr.Zero, out instance));
            return action((IAudioEndpointVolume)instance);
        }
        finally { Release(instance); Release(device); }
    }
    public Level GetLevel(string id) => Volume(id, v => { Check(v.GetMasterVolumeLevelScalar(out var level)); Check(v.GetMute(out var mute)); return new Level(level, mute); });
    public void SetVolume(string id, float level) => Volume(id, v => { var context = Guid.Empty; Check(v.SetMasterVolumeLevelScalar(Math.Clamp(level, 0, 1), ref context)); return true; });
    public void SetMute(string id, bool mute) => Volume(id, v => { var context = Guid.Empty; Check(v.SetMute(mute, ref context)); return true; });
    public float GetPeak(string id)
    {
        try
        {
            if (!meters.TryGetValue(id, out var meter))
            {
                Check(enumerator.GetDevice(id, out var device)); object? instance = null;
                try
                {
                    Guid iid = typeof(IAudioMeterInformation).GUID;
                    Check(device.Activate(ref iid, 23, IntPtr.Zero, out instance)); meter = (IAudioMeterInformation)instance;
                    meters.Add(id, meter); instance = null;
                }
                finally { Release(instance); Release(device); }
            }
            Check(meter.GetPeakValue(out float peak));
            if (!float.IsFinite(peak)) throw new InvalidOperationException("Invalid endpoint peak value.");
            return Math.Clamp(peak, 0, 1);
        }
        catch { if (meters.Remove(id, out var old)) Release(old); throw; }
    }
    public void ReleaseMeters() { foreach (var meter in meters.Values) Release(meter); meters.Clear(); }
    public void Dispose()
    {
        ReleaseMeters();
        if (notificationsRegistered) { try { enumerator.UnregisterEndpointNotificationCallback(notifications); } catch (COMException) { } notificationsRegistered = false; }
        notifications.Changed = null;
        if (policyFactory != IntPtr.Zero) { Marshal.Release(policyFactory); policyFactory = IntPtr.Zero; } Release(enumerator); }

    // Windows keeps a Bluetooth audio endpoint ACTIVE for roughly 15 s after the headset
    // disconnects (e.g. AirPods put into the case), while the Bluetooth device node reports the
    // disconnect immediately. Endpoint → parent service node (…&<address>_C…) → BTHENUM\DEV_<address>.
    // Any lookup failure keeps the endpoint (previous behaviour).
    private readonly Dictionary<string, string> bluetoothDevices = new(StringComparer.OrdinalIgnoreCase);
    private static readonly System.Text.RegularExpressions.Regex BluetoothAddressPattern = new(@"^BTHENUM\\.*&([0-9A-F]{12})_C[0-9A-F]+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    // An endpoint's parent device never changes, so the address lookup is cached per endpoint
    // (successful lookups only; a failed lookup is retried next time).
    private readonly Dictionary<string, string?> endpointAddresses = new(StringComparer.OrdinalIgnoreCase);
    // Every Bluetooth headset address seen so far: their connection flags are watched cheaply.
    private readonly SortedSet<string> watchedAddresses = new(StringComparer.OrdinalIgnoreCase);
    public string? BluetoothAddress(string endpointId)
    {
        if (endpointAddresses.TryGetValue(endpointId, out var known)) return known;
        try
        {
            var parent = DeviceString("SWD\\MMDEVAPI\\" + endpointId, ParentKey);
            if (parent is null) return null;
            var match = BluetoothAddressPattern.Match(parent);
            var address = match.Success ? match.Groups[1].Value.ToUpperInvariant() : null;
            endpointAddresses[endpointId] = address;
            if (address is not null) watchedAddresses.Add(address);
            return address;
        }
        catch { return null; }
    }
    internal bool BluetoothDisconnected(string endpointId)
    {
        try
        {
            if (BluetoothAddress(endpointId) is not string address) return false; // not a classic Bluetooth endpoint
            var device = BluetoothDevice(address);
            if (device is null) return false;
            return DeviceBoolean(device, ConnectedKey) == false;
        }
        catch { return false; }
    }
    public string BluetoothConnectionState()
    {
        var parts = new List<string>();
        // Watch every paired classic Bluetooth device (a handful, ~0.05 ms each), so that a headset
        // whose endpoints were inactive when the app started is also noticed the moment it connects.
        if (bluetoothDevices.Count == 0) BluetoothDevice("");
        foreach (var address in watchedAddresses.Union(bluetoothDevices.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(a => a, StringComparer.OrdinalIgnoreCase))
        {
            bool? connected = null;
            try { if (BluetoothDevice(address) is string device) connected = DeviceBoolean(device, ConnectedKey); } catch { }
            parts.Add(address + "=" + (connected switch { true => "1", false => "0", _ => "?" }));
        }
        return string.Join(";", parts);
    }
    private string? BluetoothDevice(string address)
    {
        if (bluetoothDevices.TryGetValue(address, out var cached)) return cached;
        if (CM_Get_Device_ID_List_SizeW(out uint length, "BTHENUM", 1) != 0 || length == 0) return null; // 1 = CM_GETIDLIST_FILTER_ENUMERATOR
        var buffer = new char[length];
        if (CM_Get_Device_ID_ListW("BTHENUM", buffer, length, 1) != 0) return null;
        foreach (var id in new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = id.Split('\\');
            if (parts.Length == 3 && parts[1].StartsWith("DEV_", StringComparison.OrdinalIgnoreCase)) bluetoothDevices[parts[1][4..]] = id;
        }
        return bluetoothDevices.GetValueOrDefault(address);
    }
    private static byte[]? DeviceProperty(string instanceId, DevPropKey key, uint expectedType)
    {
        if (CM_Locate_DevNodeW(out uint node, instanceId, 1) != 0) return null; // 1 = CM_LOCATE_DEVNODE_PHANTOM
        uint size = 0;
        CM_Get_DevNode_PropertyW(node, ref key, out _, null, ref size, 0);
        if (size == 0) return null;
        var data = new byte[size];
        if (CM_Get_DevNode_PropertyW(node, ref key, out uint type, data, ref size, 0) != 0 || type != expectedType) return null;
        return data;
    }
    private static string? DeviceString(string instanceId, DevPropKey key) =>
        DeviceProperty(instanceId, key, 0x12) is { } data ? System.Text.Encoding.Unicode.GetString(data).TrimEnd('\0') : null; // DEVPROP_TYPE_STRING
    private static bool? DeviceBoolean(string instanceId, DevPropKey key) =>
        DeviceProperty(instanceId, key, 0x11) is { Length: > 0 } data ? data[0] != 0 : null; // DEVPROP_TYPE_BOOLEAN
    [StructLayout(LayoutKind.Sequential)] private struct DevPropKey { public Guid Format; public uint Id; }
    private static readonly DevPropKey ParentKey = new() { Format = new Guid("4340a6c5-93fa-4706-972c-7b648008a5a7"), Id = 8 };     // DEVPKEY_Device_Parent
    private static readonly DevPropKey ConnectedKey = new() { Format = new Guid("83da6326-97a6-4088-9453-a1923f573b29"), Id = 15 }; // Bluetooth connection state
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern int CM_Locate_DevNodeW(out uint node, string instanceId, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern int CM_Get_DevNode_PropertyW(uint node, ref DevPropKey key, out uint type, byte[]? buffer, ref uint size, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern int CM_Get_Device_ID_List_SizeW(out uint length, string filter, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern int CM_Get_Device_ID_ListW(string filter, [Out] char[] buffer, uint length, uint flags);

    public IReadOnlyList<AppSession> ActiveSessions(Flow flow)
    {
        var result = new List<AppSession>();
        foreach (var endpoint in Enumerate().Where(e => e.Flow == flow))
        {
            object? instance = null; IAudioSessionEnumerator? sessions = null;
            if (enumerator.GetDevice(endpoint.Id, out var device) < 0) continue;
            try
            {
                Guid iid = typeof(IAudioSessionManager2).GUID;
                if (device.Activate(ref iid, 23, IntPtr.Zero, out instance) < 0) continue;
                if (((IAudioSessionManager2)instance).GetSessionEnumerator(out sessions) < 0) continue;
                if (sessions.GetCount(out int count) < 0) continue;
                for (int i = 0; i < count; i++)
                {
                    if (sessions.GetSession(i, out var control) < 0) continue;
                    try
                    {
                        if (control is not IAudioSessionControl2 session) continue;
                        if (session.GetState(out int state) < 0 || state != 1) continue; // 1 = AudioSessionStateActive
                        if (session.IsSystemSoundsSession() == 0) continue;               // S_OK = system sounds
                        if (session.GetProcessId(out uint pid) < 0 || pid == 0) continue;
                        result.Add(new(pid, endpoint.Id, flow));
                    }
                    finally { Release(control); }
                }
            }
            finally { Release(sessions); Release(instance); Release(device); }
        }
        return result;
    }

    // Per-app device routing (the same Windows mechanism as Settings › System › Sound › Volume mixer).
    // Windows.Media.Internal.AudioPolicyConfig is undocumented; its factory IID changed with build 21390.
    private IntPtr policyFactory;
    private const int SetPersistedSlot = 25, GetPersistedSlot = 26;
    private static readonly string RenderInterface = "{e6327cad-dcec-4949-ae8a-991e976a79d2}", CaptureInterface = "{2eef81be-33fa-4800-9670-1cd474972c3f}";
    private static string InterfacePath(string id, Flow flow) => $@"\\?\SWD#MMDEVAPI#{id}#{(flow == Flow.Output ? RenderInterface : CaptureInterface)}";
    private static string? EndpointFromInterface(string? path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        const string prefix = @"\\?\SWD#MMDEVAPI#";
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return path;
        var rest = path[prefix.Length..]; int end = rest.LastIndexOf('#');
        return end > 0 ? rest[..end] : rest;
    }
    private IntPtr PolicyFactory()
    {
        if (policyFactory != IntPtr.Zero) return policyFactory;
        var iid = Environment.OSVersion.Version.Build >= 21390 ? new Guid("ab3d4648-e242-459f-b02f-541c70306324") : new Guid("2a59116d-6c4f-45e0-a74f-707e3fef9258");
        const string name = "Windows.Media.Internal.AudioPolicyConfig";
        Check(WindowsCreateString(name, name.Length, out var className));
        try { Check(RoGetActivationFactory(className, ref iid, out policyFactory)); }
        finally { WindowsDeleteString(className); }
        return policyFactory;
    }
    public unsafe string? GetAppEndpoint(uint processId, Flow flow, Role role)
    {
        var factory = PolicyFactory();
        var get = (delegate* unmanaged[Stdcall]<IntPtr, uint, int, int, IntPtr*, int>)(void*)(*(IntPtr**)factory)[GetPersistedSlot];
        IntPtr value = IntPtr.Zero;
        Check(get(factory, processId, (int)flow, (int)role, &value));
        try
        {
            if (value == IntPtr.Zero) return null;
            char* buffer = WindowsGetStringRawBuffer(value, out uint length);
            return EndpointFromInterface(new string(buffer, 0, (int)length));
        }
        finally { if (value != IntPtr.Zero) WindowsDeleteString(value); }
    }
    public unsafe void SetAppEndpoint(uint processId, Flow flow, Role role, string? endpointId)
    {
        var factory = PolicyFactory();
        var set = (delegate* unmanaged[Stdcall]<IntPtr, uint, int, int, IntPtr, int>)(void*)(*(IntPtr**)factory)[SetPersistedSlot];
        IntPtr value = IntPtr.Zero;
        if (endpointId is not null) { var path = InterfacePath(endpointId, flow); Check(WindowsCreateString(path, path.Length, out value)); }
        try { Check(set(factory, processId, (int)flow, (int)role, value)); }
        finally { if (value != IntPtr.Zero) WindowsDeleteString(value); }
    }
    [DllImport("combase.dll", CharSet = CharSet.Unicode)] private static extern int WindowsCreateString(string source, int length, out IntPtr hstring);
    [DllImport("combase.dll")] private static extern int WindowsDeleteString(IntPtr hstring);
    [DllImport("combase.dll")] private static extern unsafe char* WindowsGetStringRawBuffer(IntPtr hstring, out uint length);
    [DllImport("combase.dll")] private static extern int RoGetActivationFactory(IntPtr activatableClassId, ref Guid iid, out IntPtr factory);

    [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PropVariant value);
    [StructLayout(LayoutKind.Sequential)] internal struct PropertyKey { public Guid Format; public uint Id; }
    [StructLayout(LayoutKind.Explicit, Size = 24)] private struct PropVariant { [FieldOffset(0)] public ushort Type; [FieldOffset(8)] public IntPtr Pointer; [FieldOffset(8)] public uint UInt; }
    [ComImport, Guid("bcde0395-e52f-467c-8e3d-c4579291692e")] private class DeviceEnumerator { }
    [ComImport, Guid("a95664d2-9614-4f35-a746-de8db63617e6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, uint state, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IMMNotificationClient client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IMMNotificationClient client);
    }
    [ComImport, Guid("7991eec9-7e89-4d85-8390-6c703cec60c0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMNotificationClient
    {
        [PreserveSig] int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, uint state);
        [PreserveSig] int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnDefaultDeviceChanged(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string? id);
        [PreserveSig] int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, PropertyKey key);
    }
    /// <summary>
    /// Receives CoreAudio device notifications on a system thread. It only raises an event:
    /// calling back into CoreAudio from inside a notification can deadlock.
    /// </summary>
    [ComVisible(true)]
    internal sealed class NotificationClient : IMMNotificationClient
    {
        public Action? Changed;
        public int OnDeviceStateChanged(string id, uint state) { Changed?.Invoke(); return 0; }
        public int OnDeviceAdded(string id) { Changed?.Invoke(); return 0; }
        public int OnDeviceRemoved(string id) { Changed?.Invoke(); return 0; }
        public int OnDefaultDeviceChanged(int flow, int role, string? id) { Changed?.Invoke(); return 0; }
        public int OnPropertyValueChanged(string id, PropertyKey key) => 0; // frequent and irrelevant here
    }
    [ComImport, Guid("0bd7a1be-7a1a-44db-8397-cc5392387b5e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection { [PreserveSig] int GetCount(out uint count); [PreserveSig] int Item(uint index, out IMMDevice device); }
    [ComImport, Guid("d666063f-1587-4e43-81f1-b948e807363f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object result);
        [PreserveSig] int OpenPropertyStore(uint access, out IPropertyStore properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out uint state);
    }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
    }
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] private class PolicyClient { }
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        void GetMixFormat(); void GetDeviceFormat(); void ResetDeviceFormat(); void SetDeviceFormat();
        void GetProcessingPeriod(); void SetProcessingPeriod(); void GetShareMode(); void SetShareMode();
        void GetPropertyValue(); void SetPropertyValue();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
    }
    [ComImport, Guid("5cdf2c82-841e-4546-9722-0cf74078229a"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify(); void UnregisterControlChangeNotify();
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float level, ref Guid context);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid context);
        [PreserveSig] int GetMasterVolumeLevel(out float level);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        void SetChannelVolumeLevel(); void SetChannelVolumeLevelScalar(); void GetChannelVolumeLevel(); void GetChannelVolumeLevelScalar();
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }
    [ComImport, Guid("c02216f6-8c67-4b5b-9d00-d008e73e0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioMeterInformation { [PreserveSig] int GetPeakValue(out float peak); }
    [ComImport, Guid("77aa99a0-1bd6-484f-8bc7-2c654c9a9b6f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        void GetAudioSessionControl(); void GetSimpleAudioVolume();
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }
    [ComImport, Guid("e2f5bb11-0570-40ca-acdd-3aa01277dee8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        void GetDisplayName(); void SetDisplayName(); void GetIconPath(); void SetIconPath(); void GetGroupingParam(); void SetGroupingParam();
        void RegisterAudioSessionNotification(); void UnregisterAudioSessionNotification();
        void GetSessionIdentifier(); void GetSessionInstanceIdentifier();
        [PreserveSig] int GetProcessId(out uint pid);
        [PreserveSig] int IsSystemSoundsSession();
    }
}
