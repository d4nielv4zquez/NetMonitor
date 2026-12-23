using System;
using System.Drawing;
using System.Windows.Forms;

namespace NetMonitor
{
	internal class DisplayHelper
	{
		private const int DEFAULT_DPI = 96;

		private const int TWIPS_PER_INCH = 1440;

		private static int? _pixelsPerLogicalInchX;

		public static int? _pixelsPerLogicalInchY;

		public static int PixelsPerLogicalInchX
		{
			get
			{
				if (!_pixelsPerLogicalInchX.HasValue)
				{
					IntPtr desktopWindow = User32.GetDesktopWindow();
					IntPtr dC = User32.GetDC(desktopWindow);
					_pixelsPerLogicalInchX = Gdi32.GetDeviceCaps(dC, 88);
					User32.ReleaseDC(desktopWindow, dC);
				}
				return _pixelsPerLogicalInchX.Value;
			}
		}

		public static float ScalingFactorX => (float)PixelsPerLogicalInchX / 96f;

		public static float ScalingFactorY => (float)PixelsPerLogicalInchY / 96f;

		public static int PixelsPerLogicalInchY
		{
			get
			{
				if (!_pixelsPerLogicalInchY.HasValue)
				{
					IntPtr desktopWindow = User32.GetDesktopWindow();
					IntPtr dC = User32.GetDC(desktopWindow);
					_pixelsPerLogicalInchY = Gdi32.GetDeviceCaps(dC, 90);
					User32.ReleaseDC(desktopWindow, dC);
				}
				return _pixelsPerLogicalInchY.Value;
			}
		}

		public static SizeF ScalingFactor => new SizeF(ScalingFactorX, ScalingFactorY);

		public static float ScaleX(float x)
		{
			return x * ScalingFactorX;
		}

		public static float ScaleY(float y)
		{
			return y * ScalingFactorY;
		}

		public static int ScaleXCeil(float x)
		{
			return (int)Math.Ceiling(x * ScalingFactorX);
		}

		public static int ScaleYCeil(float y)
		{
			return (int)Math.Ceiling(y * ScalingFactorY);
		}

		public static void Scale(Control c)
		{
			c.Scale(ScalingFactor);
		}
	}
}
