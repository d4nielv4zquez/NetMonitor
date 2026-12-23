using System.Drawing;
using System.Runtime.InteropServices;

namespace NetMonitor.Common
{
	internal class IconHelper
	{
		public enum IconSize
		{
			Large,
			Small
		}

		public enum FolderType
		{
			Open,
			Closed
		}

		public static Icon GetFileIcon(string name, IconSize size, bool linkOverlay)
		{
			CustomShell32.SHFILEINFO psfi = default(CustomShell32.SHFILEINFO);
			uint num = 272u;
			checked
			{
				if (linkOverlay)
				{
					num += 32768;
				}
				uint uFlags = ((IconSize.Small != size) ? num : (num + 1));
				CustomShell32.SHGetFileInfo(name, 128u, ref psfi, (uint)Marshal.SizeOf(psfi), uFlags);
				Icon result = (Icon)Icon.FromHandle(psfi.hIcon).Clone();
				CustomUser32.DestroyIcon(psfi.hIcon);
				return result;
			}
		}

		public static Icon GetFolderIcon(IconSize size, FolderType folderType__1)
		{
			uint num = 272u;
			checked
			{
				if (folderType__1 == FolderType.Open)
				{
					num += 2;
				}
				num = ((IconSize.Small != size) ? num : (num + 1));
				CustomShell32.SHFILEINFO psfi = default(CustomShell32.SHFILEINFO);
				CustomShell32.SHGetFileInfo(null, 16u, ref psfi, (uint)Marshal.SizeOf(psfi), num);
				Icon.FromHandle(psfi.hIcon);
				Icon result = (Icon)Icon.FromHandle(psfi.hIcon).Clone();
				CustomUser32.DestroyIcon(psfi.hIcon);
				return result;
			}
		}
	}
}
