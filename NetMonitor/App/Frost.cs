using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NetMonitor
{
	// Desenfoque "Aero" propio: la ventana se excluye de la captura, se fotografía lo que hay detrás,
	// se desenfoca y se dibuja como fondo. Así respeta las esquinas y no tapa el contenido.
	internal sealed class Frost : IDisposable
	{
		public Bitmap Image { get; private set; }

		public static bool Supported
		{
			get { return Environment.OSVersion.Platform == PlatformID.Win32NT || Environment.GetEnvironmentVariable("NM_FROST_TEST") == "1"; }
		}

		// Excluye la ventana de las capturas de pantalla (Windows 10 2004 o posterior).
		public static bool Exclude(IntPtr window, bool on)
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT) return Supported;
			try { return SetWindowDisplayAffinity(window, on ? 0x11u : 0u); }
			catch (DllNotFoundException) { return false; }
			catch (EntryPointNotFoundException) { return false; }
		}

		public bool Capture(Rectangle area)
		{
			if (area.Width < 20 || area.Height < 20) return false;
			try
			{
				int sw = Math.Max(8, area.Width / 8), sh = Math.Max(8, area.Height / 8);
				Bitmap small = new Bitmap(sw, sh, PixelFormat.Format32bppRgb);
				using (Bitmap full = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb))
				{
					using (Graphics g = Graphics.FromImage(full)) Grab(g, area);
					using (Graphics g = Graphics.FromImage(small))
					{
						g.InterpolationMode = InterpolationMode.HighQualityBilinear;
						g.PixelOffsetMode = PixelOffsetMode.HighQuality;
						g.DrawImage(full, new Rectangle(0, 0, sw, sh));
					}
				}
				Blur(small, 2, 3);
				Bitmap old = Image;
				Image = small;
				if (old != null) old.Dispose();
				return true;
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine(ex);
				return false;
			}
		}

		private static void Grab(Graphics g, Rectangle area)
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
			{
				g.CopyFromScreen(area.Location, Point.Empty, area.Size);
				return;
			}
			IntPtr screen = GetDC(IntPtr.Zero), target = g.GetHdc();
			try
			{
				// 0x40000000: incluye también las ventanas translúcidas de otros programas.
				if (!BitBlt(target, 0, 0, area.Width, area.Height, screen, area.X, area.Y, 0x00CC0020 | 0x40000000)) throw new InvalidOperationException("BitBlt");
			}
			finally
			{
				g.ReleaseHdc(target);
				ReleaseDC(IntPtr.Zero, screen);
			}
		}

		private static void Blur(Bitmap bmp, int radius, int passes)
		{
			BitmapData d = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppRgb);
			try
			{
				int w = bmp.Width, h = bmp.Height, n = w * h;
				int[] px = new int[n], tmp = new int[n];
				Marshal.Copy(d.Scan0, px, 0, n);
				for (int p = 0; p < passes; p++)
				{
					Pass(px, tmp, w, h, radius, true);
					Pass(tmp, px, w, h, radius, false);
				}
				Marshal.Copy(px, 0, d.Scan0, n);
			}
			finally { bmp.UnlockBits(d); }
		}

		private static void Pass(int[] src, int[] dst, int w, int h, int r, bool horizontal)
		{
			int lines = horizontal ? h : w, length = horizontal ? w : h;
			for (int l = 0; l < lines; l++)
			{
				for (int i = 0; i < length; i++)
				{
					int sr = 0, sg = 0, sb = 0, c = 0;
					for (int k = -r; k <= r; k++)
					{
						int j = i + k;
						if (j < 0 || j >= length) continue;
						int v = horizontal ? src[l * w + j] : src[j * w + l];
						sr += (v >> 16) & 255; sg += (v >> 8) & 255; sb += v & 255; c++;
					}
					int o = (255 << 24) | (sr / c << 16) | (sg / c << 8) | (sb / c);
					if (horizontal) dst[l * w + i] = o; else dst[i * w + l] = o;
				}
			}
		}

		public void Dispose()
		{
			if (Image != null) Image.Dispose();
			Image = null;
		}

		[DllImport("user32.dll")]
		private static extern IntPtr GetDC(IntPtr window);

		[DllImport("user32.dll")]
		private static extern int ReleaseDC(IntPtr window, IntPtr dc);

		[DllImport("gdi32.dll")]
		private static extern bool BitBlt(IntPtr dest, int x, int y, int w, int h, IntPtr src, int sx, int sy, int rop);

		[DllImport("user32.dll", SetLastError = true)]
		private static extern bool SetWindowDisplayAffinity(IntPtr window, uint affinity);
	}

	// Garantiza una sola ventana abierta por tipo.
	internal static class Single
	{
		private static readonly System.Collections.Generic.Dictionary<Type, Form> Open = new System.Collections.Generic.Dictionary<Type, Form>();

		public static void Show<T>(Func<T> create) where T : Form
		{
			Form f;
			if (Open.TryGetValue(typeof(T), out f) && !f.IsDisposed)
			{
				if (f.WindowState == FormWindowState.Minimized) f.WindowState = FormWindowState.Normal;
				f.Show();
				f.Activate();
				f.BringToFront();
				return;
			}
			f = create();
			Open[typeof(T)] = f;
			f.Show();
		}
	}
}
