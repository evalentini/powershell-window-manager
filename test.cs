using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

// Delegate defined at namespace level
public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

public class User32 {
	[DllImport("User32.dll")]
	public static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll", CharSet = CharSet.Auto)]
	public static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder text, int count);

	[DllImport("user32.dll")]
	public static extern bool IsWindowVisible(IntPtr hWnd);

	[DllImport("user32.dll")]
	public static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);

	public static string GetActiveWindowTitle() {
		IntPtr hwnd = GetForegroundWindow();
		StringBuilder sb = new StringBuilder(256);
		GetWindowText(hwnd, sb, 256);
		return sb.ToString();
	}

	public static List<string> GetAllWindows() {
		var windows = new List<string>();
		EnumWindows((hWnd, lParam) => {
			if (IsWindowVisible(hWnd)) {
				var sb = new StringBuilder(256);
				GetWindowText(hWnd, sb, 256);
				if (sb.Length > 0) {
					windows.Add(sb.ToString());
				}
			}
			return true;
		}, IntPtr.Zero);
		return windows;
	}

}
