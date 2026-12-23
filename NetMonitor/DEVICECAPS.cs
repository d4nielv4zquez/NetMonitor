using System.Runtime.InteropServices;

namespace NetMonitor
{
	[StructLayout(LayoutKind.Sequential, Size = 1)]
	public struct DEVICECAPS
	{
		public const int LOGPIXELSX = 88;

		public const int LOGPIXELSY = 90;
	}
}
