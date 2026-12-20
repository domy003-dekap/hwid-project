using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace HwidChanger;

internal static class Native
{
	public const uint GENERIC_READ = 2147483648u;

	public const uint GENERIC_WRITE = 1073741824u;

	public const uint FILE_SHARE_READ = 1u;

	public const uint FILE_SHARE_WRITE = 2u;

	public const uint OPEN_EXISTING = 3u;

	public const uint FILE_FLAG_NO_BUFFERING = 536870912u;

	public const uint FSCTL_LOCK_VOLUME = 589848u;

	public const uint FSCTL_UNLOCK_VOLUME = 589852u;

	public const uint DRIVE_FIXED = 3u;

	public static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

	public const int WM_NCLBUTTONDOWN = 161;

	public const int HT_CAPTION = 2;

	public const uint FILE_FLAG_WRITE_THROUGH = 2147483648u;

	public const uint IOCTL_DISK_GET_DRIVE_GEOMETRY = 458752u;

	public const uint IOCTL_DISK_UPDATE_PROPERTIES = 459072u;

	public const uint IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS = 5636096u;

	public static void ApplyRoundRegion(Form f, int radius)
	{
		if (f == null)
		{
			return;
		}
		try
		{
			using GraphicsPath path = Theme.RoundedRect(new Rectangle(0, 0, f.Width, f.Height), radius);
			Region region = f.Region;
			f.Region = new Region(path);
			if (region != null)
			{
				try
				{
					region.Dispose();
					return;
				}
				catch
				{
					return;
				}
			}
		}
		catch
		{
		}
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern IntPtr CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool ReadFile(IntPtr hFile, byte[] lpBuffer, uint nNumberOfBytesToRead, out uint lpNumberOfBytesRead, IntPtr lpOverlapped);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool WriteFile(IntPtr hFile, byte[] lpBuffer, uint nNumberOfBytesToWrite, out uint lpNumberOfBytesWritten, IntPtr lpOverlapped);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern uint SetFilePointer(IntPtr hFile, int lDistanceToMove, IntPtr lpDistanceToMoveHigh, uint dwMoveMethod);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool DeviceIoControl(IntPtr hDevice, uint dwIoControlCode, IntPtr lpInBuffer, uint nInBufferSize, IntPtr lpOutBuffer, uint nOutBufferSize, out uint lpBytesReturned, IntPtr lpOverlapped);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool CloseHandle(IntPtr hObject);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern uint GetDriveType(string lpRootPathName);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern bool GetVolumeInformation(string lpRootPathName, StringBuilder lpVolumeNameBuffer, uint nVolumeNameSize, out uint lpVolumeSerialNumber, out uint lpMaximumComponentLength, out uint lpFileSystemFlags, StringBuilder lpFileSystemNameBuffer, uint nFileSystemNameSize);

	[DllImport("user32.dll")]
	public static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool DeviceIoControl(IntPtr hDevice, uint dwIoControlCode, IntPtr lpInBuffer, uint nInBufferSize, byte[] lpOutBuffer, uint nOutBufferSize, out uint lpBytesReturned, IntPtr lpOverlapped);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool SetFilePointerEx(IntPtr hFile, long liDistanceToMove, out long lpNewFilePointer, uint dwMoveMethod);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool FlushFileBuffers(IntPtr hFile);
}
