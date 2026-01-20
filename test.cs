using System;
using System.Management.Automation;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Drawing;

// Delegate defined at namespace level
public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

[StructLayout(LayoutKind.Sequential)]
public struct RECT {
	public int Left;
	public int Top;
	public int Right;
	public int Bottom;
}

public class WindowInfo {
	public IntPtr Handle { get; set;}
	public uint PID { get; set; }
	public string Title { get; set; }
	public int Left { get; set;}
	public int Top {get; set;}
	public int Width { get; set; }
	public int Height { get; set; }
     	
}


public class User32v7 {

	[DllImport("user32.dll")]
	public static extern IntPtr GetWindowDC(IntPtr hWnd);

	[DllImport("user32.dll")]
	public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

	[DllImport("gdi32.dll")]
	public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

	[DllImport("gdi32.dll")]
	public static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

	[DllImport("gdi32.dll")]
	public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

	[DllImport("gdi32.dll")]
	public static extern bool  BitBlt
		(
			IntPtr hdcDest, int xDest, 
			int yDest, int wDest, int hDest, 
			IntPtr hdcSrc, int xSrc, int ySrc, uint rop	
		);

	[DllImport("gdi32.dll")]
	public static extern bool DeleteDC(IntPtr hdc);

	[DllImport("gdi32.dll")]
	public static extern bool DeleteObject(IntPtr hObject);


	[DllImport("user32.dll")]
	public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
	
	[DllImport("user32.dll")]
	public static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("User32.dll")]
	public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

	[DllImport("User32.dll")]
	public static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll", CharSet = CharSet.Auto)]
	public static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder text, int count);

	[DllImport("user32.dll")]
	public static extern bool IsWindowVisible(IntPtr hWnd);

	[DllImport("user32.dll")]
	public static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);

	[DllImport("user32.dll")]
	public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);

	public static string GetActiveWindowTitle() {
		IntPtr hwnd = GetForegroundWindow();
		StringBuilder sb = new StringBuilder(256);
		GetWindowText(hwnd, sb, 256);
		return sb.ToString();
	}

	public static List<WindowInfo> GetAllWindows() {
		var windows = new List<WindowInfo>();
		EnumWindows((hWnd, lParam) => {
			if (IsWindowVisible(hWnd)) {
				var sb = new StringBuilder(256);
				GetWindowText(hWnd, sb, 256);
				uint pid;
				GetWindowThreadProcessId(hWnd, out pid);
				if (sb.Length > 0) {
					RECT rect;
					GetWindowRect(hWnd, out rect);
					windows.Add(new WindowInfo {
						Handle = hWnd,
						PID = pid, 
						Title = sb.ToString(),
						Left = rect.Left,
						Top = rect.Top, 
						Width = rect.Right - rect.Left,
						Height = rect.Bottom - rect.Top	
					});
				}
			}
			return true;
		}, IntPtr.Zero);
		return windows;
	}


	public static void CaptureWindow(IntPtr hWnd, string filename) {
		RECT rect;
		GetWindowRect(hWnd, out rect);
		int width = rect.Right - rect.Left;
		int height = rect.Bottom - rect.Top;

		IntPtr hdcWindow = GetWindowDC(hWnd);
		IntPtr hdcMem = CreateCompatibleDC(hdcWindow);
		IntPtr hBitmap = CreateCompatibleBitmap(hdcWindow, width, height);
		IntPtr hOld = SelectObject(hdcMem, hBitmap);

		// PW_RENDERFULLCONTENT (2) works better with DWM composited windows
		PrintWindow(hWnd, hdcMem, 2);

		SelectObject(hdcMem, hOld);

		var bmp = System.Drawing.Image.FromHbitmap(hBitmap);

		bmp.Save(filename);
		bmp.Dispose();

		DeleteObject(hBitmap);
		DeleteDC(hdcMem);
		ReleaseDC(hWnd, hdcWindow);
	}

}

[Cmdlet(VerbsCommon.Get, "CurrentSessionWindowInfo")]
public class GetCurrentSessionWindowInfoCmdlet : Cmdlet {
	protected override void ProcessRecord() {
		var windows = User32v7.GetAllWindows();
		foreach (var window in windows) {
			WriteObject(window);
		}
	}
}

[Cmdlet(VerbsCommon.Set, "WindowForeground")]
public class SetWindowForegroundCmdlet : Cmdlet {
	[Parameter(Mandatory = true)]
	public IntPtr Hwnd { get; set; }

	protected override void ProcessRecord() {
		bool result = User32v7.SetForegroundWindow(Hwnd);
		WriteObject(result);
	}
}

[Cmdlet(VerbsData.Export, "WindowImage")]
public class ExportWindowImageCmdlet : Cmdlet {
	[Parameter(Mandatory = true)]
	public IntPtr Hwnd { get; set; }

	[Parameter(Mandatory = false)]
	public string OutputPath { get; set; }

	protected override void ProcessRecord() {
		string fullPath = OutputPath;
		if (string.IsNullOrEmpty(fullPath)) {
			string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
			string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
			fullPath = System.IO.Path.Combine(docs, string.Format("screenshot_{0}.png", timestamp));
		}
		User32v7.CaptureWindow(Hwnd, fullPath);
		WriteObject(string.Format("Saved to {0}", fullPath));
	}

}

[Cmdlet(VerbsData.Export, "ActiveWindowImage")]
public class ExportActiveWindowImageCmdlet : Cmdlet {
	[Parameter(Mandatory = false)]
	public string OutputPath { get; set; }

	protected override void ProcessRecord() {
		IntPtr hwnd = User32v7.GetForegroundWindow();
		string fullPath = OutputPath;
		if (string.IsNullOrEmpty(fullPath)) {
			string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
			string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
			fullPath = System.IO.Path.Combine(docs, string.Format("screenshot_{0}.png", timestamp));
		}
		User32v7.CaptureWindow(hwnd, fullPath);
		WriteObject(string.Format("Saved to {0}", fullPath));
	}
}

