using System;
using System.Runtime.InteropServices;

namespace BongoCat;

public static class CursorExtensions
{
	private struct PointStruct
	{
		public int x;

		public int y;
	}

	private struct CursorInfoStruct
	{
		public int cbSize;

		public int flags;

		public IntPtr hCursor;

		public PointStruct pt;
	}

	[DllImport("user32.dll")]
	private static extern bool GetCursorInfo(ref CursorInfoStruct pci);

	public static bool IsVisible()
	{
		CursorInfoStruct cursorInfoStruct = default(CursorInfoStruct);
		cursorInfoStruct.cbSize = Marshal.SizeOf(typeof(CursorInfoStruct));
		CursorInfoStruct pci = cursorInfoStruct;
		GetCursorInfo(ref pci);
		return (pci.flags & 1) != 0;
	}
}
