<#
  Adds a second icon group (variant B "quiet") to the intermediate apphost after .NET copied the
  ApplicationIcon (variant A "classic") into it and before the single-file bundle is appended.
  The new group gets a numeric ID above every existing group, so Explorer keeps A as the default
  (index 0) and B is selectable as index 1 (shortcut properties -> "Anderes Symbol").
  Idempotent: an apphost that already has two or more icon groups is left unchanged.
  Runs in Windows PowerShell 5.1 and PowerShell 7.
#>
param(
    [Parameter(Mandatory)] [string] $Exe,
    [Parameter(Mandatory)] [string] $Icon
)
$ErrorActionPreference = 'Stop'

if (-not ('Tka.IconResources' -as [type])) {
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Tka
{
    public static class IconResources
    {
        const uint LOAD_LIBRARY_AS_DATAFILE = 0x2, LOAD_LIBRARY_AS_IMAGE_RESOURCE = 0x20;
        const int RT_ICON = 3, RT_GROUP_ICON = 14;
        delegate bool EnumNameProc(IntPtr module, IntPtr type, IntPtr name, IntPtr param);
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryEx(string file, IntPtr reserved, uint flags);
        [DllImport("kernel32", SetLastError = true)] static extern bool FreeLibrary(IntPtr module);
        [DllImport("kernel32", SetLastError = true)] static extern bool EnumResourceNames(IntPtr module, IntPtr type, EnumNameProc callback, IntPtr param);
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr BeginUpdateResource(string file, bool deleteExisting);
        [DllImport("kernel32", SetLastError = true)] static extern bool UpdateResource(IntPtr update, IntPtr type, IntPtr name, ushort language, byte[] data, uint size);
        [DllImport("kernel32", SetLastError = true)] static extern bool EndUpdateResource(IntPtr update, bool discard);

        static List<int> Ids(IntPtr module, int type)
        {
            var ids = new List<int>();
            EnumResourceNames(module, (IntPtr)type, (m, t, name, p) => { long v = name.ToInt64(); if ((v >> 16) == 0) ids.Add((int)v); return true; }, IntPtr.Zero);
            return ids;
        }

        public static int[] GroupIds(string exe)
        {
            IntPtr module = LoadLibraryEx(exe, IntPtr.Zero, LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_AS_IMAGE_RESOURCE);
            if (module == IntPtr.Zero) throw new Win32Exception();
            try { return Ids(module, RT_GROUP_ICON).ToArray(); } finally { FreeLibrary(module); }
        }

        public static string Add(string exe, string ico)
        {
            int iconId, groupId, groups;
            IntPtr module = LoadLibraryEx(exe, IntPtr.Zero, LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_AS_IMAGE_RESOURCE);
            if (module == IntPtr.Zero) throw new Win32Exception();
            try
            {
                var icons = Ids(module, RT_ICON); var groupIds = Ids(module, RT_GROUP_ICON); groups = groupIds.Count;
                if (groups == 0) throw new InvalidOperationException("Apphost has no icon group; ApplicationIcon missing?");
                iconId = (icons.Count == 0 ? 0 : icons.Max()) + 1; groupId = groupIds.Max() + 1;
            }
            finally { FreeLibrary(module); }
            if (groups >= 2) return "unchanged (already " + groups + " icon groups)";

            byte[] file = File.ReadAllBytes(ico);
            if (BitConverter.ToUInt16(file, 0) != 0 || BitConverter.ToUInt16(file, 2) != 1) throw new InvalidDataException("Not an .ico file: " + ico);
            int count = BitConverter.ToUInt16(file, 4);
            var group = new MemoryStream(); var writer = new BinaryWriter(group);
            writer.Write((ushort)0); writer.Write((ushort)1); writer.Write((ushort)count);
            IntPtr update = BeginUpdateResource(exe, false);
            if (update == IntPtr.Zero) throw new Win32Exception();
            bool ok = false;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    int entry = 6 + 16 * i;
                    int size = BitConverter.ToInt32(file, entry + 8), offset = BitConverter.ToInt32(file, entry + 12);
                    var image = new byte[size]; Array.Copy(file, offset, image, 0, size);
                    if (!UpdateResource(update, (IntPtr)RT_ICON, (IntPtr)(iconId + i), 0, image, (uint)size)) throw new Win32Exception();
                    writer.Write(file, entry, 12);              // width, height, colors, reserved, planes, bit count, bytes in resource
                    writer.Write((ushort)(iconId + i));         // GRPICONDIRENTRY: resource ID instead of file offset
                }
                byte[] data = group.ToArray();
                if (!UpdateResource(update, (IntPtr)RT_GROUP_ICON, (IntPtr)groupId, 0, data, (uint)data.Length)) throw new Win32Exception();
                ok = true;
            }
            finally { if (!EndUpdateResource(update, !ok) && ok) throw new Win32Exception(); }
            return "added icon group " + groupId + " with " + count + " images (IDs " + iconId + "-" + (iconId + count - 1) + ")";
        }
    }
}
'@ -Language CSharp
}

if (-not (Test-Path -LiteralPath $Exe)) { throw "Apphost not found: $Exe" }
if (-not (Test-Path -LiteralPath $Icon)) { throw "Icon not found: $Icon" }
$result = [Tka.IconResources]::Add((Resolve-Path -LiteralPath $Exe).Path, (Resolve-Path -LiteralPath $Icon).Path)
Write-Host "Add-IconGroup: $result"
