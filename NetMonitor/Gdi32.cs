using System;
using System.Runtime.InteropServices;

namespace NetMonitor
{
	public class Gdi32
	{
		[DllImport("gdi32.dll")]
		public static extern int GetDeviceCaps(IntPtr hdc, int nIndex);
	}
}
