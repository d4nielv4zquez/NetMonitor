using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NetMonitor
{
	// Utilidades de dibujo con suavizado y transparencia.
	internal static class Gfx
	{
		private static readonly Dictionary<string, Font> Fonts = new Dictionary<string, Font>();

		public static Font Font(float size, FontStyle style = FontStyle.Regular, string family = "Segoe UI")
		{
			string key = family + size + style + Theme.UiScale;
			Font f;
			if (!Fonts.TryGetValue(key, out f)) Fonts[key] = f = new Font(family, size * Theme.UiScale, style);
			return f;
		}

		// Al cambiar la escala las fuentes se vuelven a crear (las anteriores se sueltan).
		public static void ResetFonts()
		{
			Fonts.Clear();
		}

		public static void Prepare(Graphics g)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
		}

		public static GraphicsPath Path(RectangleF r, float radius)
		{
			GraphicsPath p = new GraphicsPath();
			float d = Math.Max(0.1f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
			if (radius <= 0f)
			{
				p.AddRectangle(r);
				return p;
			}
			p.AddArc(r.X, r.Y, d, d, 180, 90);
			p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
			p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
			p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
			p.CloseFigure();
			return p;
		}

		public static void Fill(Graphics g, RectangleF r, float radius, Color color)
		{
			if (r.Width <= 0 || r.Height <= 0) return;
			using (GraphicsPath p = Path(r, radius))
			using (SolidBrush b = new SolidBrush(color)) g.FillPath(b, p);
		}

		public static void Stroke(Graphics g, RectangleF r, float radius, Color color, float width)
		{
			if (r.Width <= 0 || r.Height <= 0) return;
			using (GraphicsPath p = Path(r, radius))
			using (Pen pen = new Pen(color, width)) g.DrawPath(pen, p);
		}

		// Recuadro con sombra suave, brillo superior y borde fino.
		public static void Card(Graphics g, RectangleF r, float radius, Color color, float fade = 1f)
		{
			if (r.Width <= 2 || r.Height <= 2) return;
			for (int i = 3; i >= 1; i--)
			{
				RectangleF s = RectangleF.Inflate(r, i * 0.9f, i * 0.9f);
				s.Offset(0, Theme.S(2));
				Fill(g, s, radius + i, Color.FromArgb((int)((Theme.Light ? 7 : 14) * fade), 0, 0, 0));
			}
			Fill(g, r, radius, color);
			using (GraphicsPath p = Path(r, radius))
			using (LinearGradientBrush shine = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb((int)((Theme.Light ? 60 : 16) * fade), 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
			{
				g.FillPath(shine, p);
			}
			RectangleF edge = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
			Stroke(g, edge, radius, Theme.Light ? Color.FromArgb((int)(28 * fade), 20, 30, 50) : Color.FromArgb((int)(30 * fade), 255, 255, 255), 1f);
		}

		private static StringFormat Format(StringAlignment horizontal)
		{
			StringFormat f = new StringFormat(StringFormat.GenericTypographic) { Alignment = horizontal, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
			f.FormatFlags |= StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces;
			return f;
		}

		public static void Text(Graphics g, string text, Font font, Color color, RectangleF r, StringAlignment horizontal = StringAlignment.Near)
		{
			if (r.Width < 3 || string.IsNullOrEmpty(text)) return;
			// Un poco de holgura vertical: algunas fuentes se recortan con la altura justa.
			r.Inflate(0, 2);
			using (StringFormat f = Format(horizontal))
			using (SolidBrush b = new SolidBrush(color)) g.DrawString(text, font, b, r, f);
		}

		public static float Width(Graphics g, string text, Font font)
		{
			using (StringFormat f = Format(StringAlignment.Near)) return (float)Math.Ceiling(g.MeasureString(text ?? "", font, new PointF(0, 0), f).Width) + 1;
		}
	}

	public class Hit
	{
		public string Id;
		public RectangleF Area;
		public Action<MouseEventArgs> Click;
		public Action DoubleClick;
		public Func<string> Tip;
		public bool Hand;
	}

	// Ventana sin controles hijos, dibujada con alfa por píxel: bordes suaves y fondo translúcido real.
	public abstract class GlassWindow : Form
	{
		private readonly List<Hit> _hits = new List<Hit>();
		private readonly Timer _render = new Timer { Interval = 15 };
		private readonly ToolTip _tip = new ToolTip { InitialDelay = 700, ReshowDelay = 300 };
		private Bitmap _surface;
		private bool _layered = Environment.OSVersion.Platform == PlatformID.Win32NT;
		private Hit _down;

		protected string HoverId { get; private set; }

		protected bool Resizable { get; set; }

		// Fondo flotante: no hay bordes visibles, solo la esquina inferior derecha cambia el tamaño.
		protected bool GripOnly { get; set; }

		protected GlassWindow()
		{
			FormBorderStyle = FormBorderStyle.None;
			AutoScaleMode = AutoScaleMode.None;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
			_render.Tick += (s, e) => { _render.Stop(); RenderNow(); };
		}

		protected abstract void Render(Graphics g);

		protected Hit AddHit(string id, RectangleF area, Action<MouseEventArgs> click = null, Func<string> tip = null, bool hand = true)
		{
			Hit h = new Hit { Id = id, Area = area, Click = click, Tip = tip, Hand = hand };
			_hits.Add(h);
			return h;
		}

		public void RequestRender()
		{
			if (!IsDisposed && Visible) _render.Start();
		}

		public void RenderNow()
		{
			if (IsDisposed || !IsHandleCreated || ClientSize.Width < 10 || ClientSize.Height < 10) return;
			if (_surface == null || _surface.Size != ClientSize)
			{
				if (_surface != null) _surface.Dispose();
				_surface = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
				_surface.SetResolution(96f * Theme.Scale, 96f * Theme.Scale);
			}
			_hits.Clear();
			using (Graphics g = Graphics.FromImage(_surface))
			{
				g.Clear(Color.Transparent);
				Gfx.Prepare(g);
				Render(g);
			}
			if (_layered)
			{
				if (!Push(_surface))
				{
					// Si Windows rechaza la ventana translúcida se muestra opaca en vez de invisible.
					int error = Marshal.GetLastWin32Error();
					System.Diagnostics.Debug.WriteLine("UpdateLayeredWindow: " + error);
					_layered = false;
					UpdateStyles();
					Invalidate();
				}
			}
			else Invalidate();
		}

		protected override CreateParams CreateParams
		{
			get
			{
				CreateParams p = base.CreateParams;
				if (_layered) p.ExStyle |= 0x80000;
				return p;
			}
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			if (_layered || _surface == null) return;
			if (Environment.OSVersion.Platform == PlatformID.Win32NT) e.Graphics.Clear(Theme.Back);
			else
			{
				// Fuera de Windows (pruebas) se simula un escritorio detrás.
				Rectangle all = new Rectangle(0, 0, Width, Height);
				using (LinearGradientBrush b = new LinearGradientBrush(all, Color.FromArgb(70, 140, 215), Color.FromArgb(215, 130, 90), 70f)) e.Graphics.FillRectangle(b, all);
				using (SolidBrush b = new SolidBrush(Color.FromArgb(90, 160, 90))) e.Graphics.FillEllipse(b, -Width / 2, Height * 2 / 3, Width * 2, Height);
			}
			e.Graphics.DrawImageUnscaled(_surface, 0, 0);
		}

		protected override void OnShown(EventArgs e)
		{
			base.OnShown(e);
			RenderNow();
		}

		protected override void OnVisibleChanged(EventArgs e)
		{
			base.OnVisibleChanged(e);
			if (Visible && IsHandleCreated) RequestRender();
		}

		protected override void OnSizeChanged(EventArgs e)
		{
			base.OnSizeChanged(e);
			if (Visible) RenderNow();
		}

		private Hit Find(Point p)
		{
			for (int i = _hits.Count - 1; i >= 0; i--)
			{
				if (_hits[i].Area.Contains(p)) return _hits[i];
			}
			return null;
		}

		private void Hover(Hit h)
		{
			string id = h == null ? null : h.Id;
			Cursor = h != null && h.Hand ? Cursors.Hand : Cursors.Default;
			if (id == HoverId) return;
			HoverId = id;
			_tip.SetToolTip(this, h != null && h.Tip != null ? h.Tip() : null);
			RequestRender();
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			base.OnMouseMove(e);
			Hover(Find(e.Location));
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			base.OnMouseLeave(e);
			Hover(null);
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			base.OnMouseDown(e);
			_down = Find(e.Location);
			if (_down == null && e.Button == MouseButtons.Left)
			{
				try
				{
					ReleaseCapture();
					SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
				}
				catch (DllNotFoundException) { }
				catch (EntryPointNotFoundException) { }
			}
		}

		protected override void OnMouseUp(MouseEventArgs e)
		{
			base.OnMouseUp(e);
			Hit h = Find(e.Location);
			if (h != null && _down != null && h.Id == _down.Id && h.Click != null) h.Click(e);
			_down = null;
		}

		protected override void OnMouseDoubleClick(MouseEventArgs e)
		{
			base.OnMouseDoubleClick(e);
			Hit h = Find(e.Location);
			if (h != null && e.Button == MouseButtons.Left && h.DoubleClick != null) h.DoubleClick();
		}

		protected override void WndProc(ref Message m)
		{
			base.WndProc(ref m);
			if (Resizable && m.Msg == 0x84 && (int)m.Result == 1)
			{
				// Bordes arrastrables para cambiar el tamaño.
				long l = m.LParam.ToInt64();
				Point p = PointToClient(new Point((short)(l & 0xFFFF), (short)((l >> 16) & 0xFFFF)));
				if (GripOnly)
				{
					int grip = Theme.S(24);
					if (p.X >= Width - grip && p.Y >= Height - grip) m.Result = (IntPtr)17;
					return;
				}
				int edge = Theme.S(6);
				bool left = p.X < edge, right = p.X >= Width - edge, top = p.Y < edge, bottom = p.Y >= Height - edge;
				int hit = top && left ? 13 : top && right ? 14 : bottom && left ? 16 : bottom && right ? 17 : left ? 10 : right ? 11 : top ? 12 : bottom ? 15 : 1;
				m.Result = (IntPtr)hit;
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				_render.Dispose();
				_tip.Dispose();
				if (_surface != null) _surface.Dispose();
			}
			base.Dispose(disposing);
		}

		// ---------- API de Windows ----------

		private bool Push(Bitmap bitmap)
		{
			IntPtr screen = GetDC(IntPtr.Zero), memory = IntPtr.Zero, section = IntPtr.Zero, previous = IntPtr.Zero;
			try
			{
				memory = CreateCompatibleDC(screen);
				int w = bitmap.Width, h = bitmap.Height;
				BitmapInfoHeader info = new BitmapInfoHeader { Size = Marshal.SizeOf(typeof(BitmapInfoHeader)), Width = w, Height = -h, Planes = 1, BitCount = 32 };
				IntPtr bits;
				section = CreateDIBSection(screen, ref info, 0, out bits, IntPtr.Zero, 0);
				if (section == IntPtr.Zero) return false;
				BitmapData data = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
				try
				{
					byte[] row = new byte[w * 4];
					for (int y = 0; y < h; y++)
					{
						Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
						Marshal.Copy(row, 0, IntPtr.Add(bits, y * w * 4), row.Length);
					}
				}
				finally { bitmap.UnlockBits(data); }
				previous = SelectObject(memory, section);
				NativeSize size = new NativeSize { Width = w, Height = h };
				NativePoint source = new NativePoint(), target = new NativePoint { X = Left, Y = Top };
				Blend blend = new Blend { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
				return UpdateLayeredWindow(Handle, screen, ref target, ref size, memory, ref source, 0, ref blend, 2);
			}
			finally
			{
				if (previous != IntPtr.Zero) SelectObject(memory, previous);
				if (section != IntPtr.Zero) DeleteObject(section);
				if (memory != IntPtr.Zero) DeleteDC(memory);
				ReleaseDC(IntPtr.Zero, screen);
			}
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct NativePoint { public int X, Y; }

		[StructLayout(LayoutKind.Sequential)]
		private struct NativeSize { public int Width, Height; }

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		private struct Blend { public byte Op, Flags, Alpha, Format; }

		[StructLayout(LayoutKind.Sequential)]
		private struct BitmapInfoHeader
		{
			public int Size, Width, Height;
			public short Planes, BitCount;
			public int Compression, SizeImage, XPels, YPels, ClrUsed, ClrImportant;
		}

		[DllImport("user32.dll", SetLastError = true)]
		private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, ref NativePoint target, ref NativeSize size, IntPtr source, ref NativePoint sourcePoint, int key, ref Blend blend, int flags);

		[DllImport("user32.dll")]
		private static extern IntPtr GetDC(IntPtr window);

		[DllImport("user32.dll")]
		private static extern int ReleaseDC(IntPtr window, IntPtr dc);

		[DllImport("gdi32.dll")]
		private static extern IntPtr CreateCompatibleDC(IntPtr dc);

		[DllImport("gdi32.dll")]
		private static extern bool DeleteDC(IntPtr dc);

		[DllImport("gdi32.dll")]
		private static extern IntPtr SelectObject(IntPtr dc, IntPtr handle);

		[DllImport("gdi32.dll")]
		private static extern bool DeleteObject(IntPtr handle);

		[DllImport("gdi32.dll", SetLastError = true)]
		private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfoHeader info, uint usage, out IntPtr bits, IntPtr section, uint offset);

		[DllImport("user32.dll")]
		private static extern bool ReleaseCapture();

		[DllImport("user32.dll")]
		private static extern IntPtr SendMessage(IntPtr window, int msg, IntPtr w, IntPtr l);
	}
}
