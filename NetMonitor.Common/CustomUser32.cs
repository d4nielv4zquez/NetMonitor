using System;
using System.Runtime.InteropServices;

namespace NetMonitor.Common
{
	public class CustomUser32
	{
		[DllImport("User32.dll")]
		public static extern int DestroyIcon(IntPtr hIcon);
	}
}
