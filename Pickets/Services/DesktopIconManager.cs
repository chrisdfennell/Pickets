using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing; // Point
using System.Runtime.InteropServices;

namespace Pickets.Services
{
    /// <summary>
    /// Cross-process control of the *real* desktop icons. The desktop icons live in
    /// explorer's "SysListView32" (located by <see cref="DesktopHelper"/>). We read their
    /// names/positions and move them by talking to that list view across the process
    /// boundary.
    ///
    /// Moving (LVM_SETITEMPOSITION) packs the coordinates into lParam, so it works
    /// cross-process with a plain SendMessage. Reading text/position (LVM_GETITEMTEXT /
    /// LVM_GETITEMPOSITION) marshals pointers into the *caller's* address space, so we must
    /// allocate the receiving buffers inside explorer.exe (VirtualAllocEx) and copy the
    /// results back with ReadProcessMemory.
    ///
    /// LIMITS (by design):
    ///  - LVM_SETITEMPOSITION packs x/y as 16-bit values, so coordinates must be 0..32767.
    ///    That's fine for the primary monitor and normal virtual desktops; we clamp.
    ///  - This pokes an undocumented-ish shell control and is Win10/11/explorer specific.
    /// </summary>
    internal static class DesktopIconManager
    {
        // ----- ListView messages -----
        private const int LVM_FIRST = 0x1000;
        private const int LVM_GETITEMCOUNT = LVM_FIRST + 4;    // 0x1004
        private const int LVM_SETITEMPOSITION = LVM_FIRST + 15;   // 0x100F (wParam=index, lParam=MAKELPARAM(x,y))
        private const int LVM_GETITEMPOSITION = LVM_FIRST + 16;   // 0x1010 (lParam = POINT* in target)
        private const int LVM_REDRAWITEMS = LVM_FIRST + 21;   // 0x1015
        private const int LVM_GETITEMTEXTW = LVM_FIRST + 115;  // 0x1073 (lParam = LVITEM* in target)
        private const int LVM_HITTEST = LVM_FIRST + 18;   // 0x1012 (lParam = LVHITTESTINFO* in target)

        private const uint LVIF_TEXT = 0x0001;

        // ----- Desktop list view window style (for auto-arrange) -----
        private const int GWL_STYLE = -16;
        private const int LVS_AUTOARRANGE = 0x0100;

        // DefView "Auto arrange icons" verb. Sending it toggles the state.
        private const int WM_COMMAND = 0x0111;
        private const int FVIDM_AUTOARRANGE = 0x7051;

        private const uint SMTO_ABORTIFHUNG = 0x0002;

        // OpenProcess access rights for VirtualAllocEx + R/W process memory.
        private const uint PROCESS_VM_OPERATION = 0x0008;
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint PROCESS_VM_WRITE = 0x0020;

        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_READWRITE = 0x04;

        private const int MAX_TEXT = 260;

        /// <summary>
        /// The index of the desktop icon at a point in list-view client coordinates, -1 when the
        /// point is over empty space, or null if the hit-test couldn't be done. Like the other
        /// reads here, the LVHITTESTINFO must live inside explorer.exe: passing a pointer into
        /// our own memory makes explorer dereference a bad address and crash.
        /// </summary>
        public static int? HitTest(int clientX, int clientY)
        {
            IntPtr lv = DesktopHelper.GetIconListView();
            if (lv == IntPtr.Zero) return null;

            GetWindowThreadProcessId(lv, out uint pid);
            IntPtr hProc = OpenProcess(PROCESS_VM_OPERATION | PROCESS_VM_READ | PROCESS_VM_WRITE, false, pid);
            if (hProc == IntPtr.Zero) return null;

            IntPtr remote = IntPtr.Zero;
            try
            {
                var info = new LVHITTESTINFO { pt = new POINT { X = clientX, Y = clientY }, iItem = -1 };
                byte[] bytes = StructToBytes(info);
                remote = VirtualAllocEx(hProc, IntPtr.Zero, (uint)bytes.Length, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
                if (remote == IntPtr.Zero) return null;
                if (!WriteProcessMemory(hProc, remote, bytes, (uint)bytes.Length, out _)) return null;

                if (SendMessageTimeout(lv, LVM_HITTEST, IntPtr.Zero, remote, SMTO_ABORTIFHUNG, 100, out _) == IntPtr.Zero)
                {
                    // Explorer may still handle the message later and write its answer there: freeing
                    // it now would make it write into freed memory and crash. 24 bytes stay with it.
                    remote = IntPtr.Zero;
                    return null;
                }

                if (!ReadProcessMemory(hProc, remote, bytes, (uint)bytes.Length, out _)) return null;
                return BitConverter.ToInt32(bytes, 12); // iItem follows pt (8 bytes) and flags (4)
            }
            catch { return null; }
            finally
            {
                if (remote != IntPtr.Zero) VirtualFreeEx(hProc, remote, 0, MEM_RELEASE);
                CloseHandle(hProc);
            }
        }

        // ---------- internals ----------

        private static byte[] StructToBytes<T>(T value) where T : struct
        {
            int size = Marshal.SizeOf<T>();
            byte[] bytes = new byte[size];
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(value, ptr, false);
                Marshal.Copy(ptr, bytes, 0, size);
            }
            finally { Marshal.FreeHGlobal(ptr); }
            return bytes;
        }

        // ---------- P/Invoke ----------

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct LVHITTESTINFO
        {
            public POINT pt;
            public uint flags;
            public int iItem;
            public int iSubItem;
            public int iGroup;
        }

        // 64-bit-accurate LVITEMW layout (explorer is 64-bit on 64-bit Windows; this app
        // ships win-x64/arm64 so IntPtr widths match the target process).
        [StructLayout(LayoutKind.Sequential)]
        private struct LVITEM
        {
            public uint mask;
            public int iItem;
            public int iSubItem;
            public uint state;
            public uint stateMask;
            public IntPtr pszText;
            public int cchTextMax;
            public int iImage;
            public IntPtr lParam;
            public int iIndent;
            public int iGroupId;
            public uint cColumns;
            public IntPtr puColumns;
            public IntPtr piColFmt;
            public int iGroup;
        }

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam,
                                                        uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, bool bErase);

        [DllImport("user32.dll")]
        private static extern bool UpdateWindow(IntPtr hWnd);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize,
                                                    uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer,
                                                      uint nSize, out IntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer,
                                                     uint nSize, out IntPtr lpNumberOfBytesRead);
    }
}
