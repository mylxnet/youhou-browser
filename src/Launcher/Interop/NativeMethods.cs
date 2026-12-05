using System;
using System.Runtime.InteropServices;

namespace YouhouApp.Interop
{
    internal static class NativeMethods
    {
        private const int SwRestore = 9;

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        public static void ActivateWindow(string title)
        {
            var hwnd = FindWindow(null, title);
            if (hwnd == IntPtr.Zero)
            {
                return;
            }
            if (IsIconic(hwnd))
            {
                ShowWindow(hwnd, SwRestore);
            }
            SetForegroundWindow(hwnd);
        }
    }
}
