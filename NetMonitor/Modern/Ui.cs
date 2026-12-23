using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace NetMonitor
{
	internal enum Glyph
	{
		Columns, Rows, Settings, Minimize, Close, Globe, Login, Logout, External, Radar, Search, Gear, Info, Sort, Grid, Trash, Pencil, Pulse, Copy, Clipboard, Bell, Terminal, Moon, Download, Tag, Dot, Plus, Check, Eye, Palette, Layers, Chat, Pointer
	}

	// Iconos de línea dibujados con vectores: nítidos a cualquier escala.
	internal static class Icons
	{
		// Un icono como imagen (para menús).
		public static Bitmap Image(Glyph glyph, Color color, int size)
		{
			Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
			using (Graphics g = Graphics.FromImage(bmp)) Draw(g, glyph, new RectangleF(0, 0, size, size), color);
			return bmp;
		}

		public static void Draw(Graphics g, Glyph glyph, RectangleF r, Color color)
		{
			GraphicsState state = g.Save();
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.TranslateTransform(r.X, r.Y);
			g.ScaleTransform(r.Width / 20f, r.Height / 20f);
			using (Pen p = new Pen(color, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
			{
				switch (glyph)
				{
				case Glyph.Columns:
					g.DrawRectangle(p, 3, 4, 5.5f, 12);
					g.DrawRectangle(p, 11.5f, 4, 5.5f, 12);
					break;
				case Glyph.Rows:
					g.DrawLine(p, 4, 5.5f, 16, 5.5f);
					g.DrawLine(p, 4, 10, 16, 10);
					g.DrawLine(p, 4, 14.5f, 16, 14.5f);
					break;
				case Glyph.Settings:
					g.DrawLine(p, 3, 6, 17, 6);
					g.DrawLine(p, 3, 14, 17, 14);
					using (SolidBrush b = new SolidBrush(color))
					{
						g.FillEllipse(b, 11, 3.5f, 5, 5);
						g.FillEllipse(b, 4, 11.5f, 5, 5);
					}
					break;
				case Glyph.Minimize:
					g.DrawLine(p, 5, 10, 15, 10);
					break;
				case Glyph.Close:
					g.DrawLine(p, 5.5f, 5.5f, 14.5f, 14.5f);
					g.DrawLine(p, 14.5f, 5.5f, 5.5f, 14.5f);
					break;
				case Glyph.Globe:
					g.DrawEllipse(p, 3, 3, 14, 14);
					g.DrawEllipse(p, 7, 3, 6, 14);
					g.DrawLine(p, 3, 10, 17, 10);
					break;
				case Glyph.Login:
				case Glyph.Logout:
					g.DrawLines(p, new[] { new PointF(9, 3.5f), new PointF(4, 3.5f), new PointF(4, 16.5f), new PointF(9, 16.5f) });
					g.DrawLine(p, 8, 10, 17, 10);
					if (glyph == Glyph.Logout) g.DrawLines(p, new[] { new PointF(13.5f, 6.5f), new PointF(17, 10), new PointF(13.5f, 13.5f) });
					else g.DrawLines(p, new[] { new PointF(11.5f, 6.5f), new PointF(8, 10), new PointF(11.5f, 13.5f) });
					break;
				case Glyph.External:
					g.DrawLines(p, new[] { new PointF(8, 5), new PointF(4, 5), new PointF(4, 16), new PointF(15, 16), new PointF(15, 12) });
					g.DrawLine(p, 9, 11, 16, 4);
					g.DrawLines(p, new[] { new PointF(11, 4), new PointF(16, 4), new PointF(16, 9) });
					break;
				case Glyph.Radar:
					g.DrawEllipse(p, 3, 3, 14, 14);
					g.DrawEllipse(p, 7, 7, 6, 6);
					g.DrawLine(p, 10, 10, 15, 5);
					break;
				case Glyph.Gear:
					for (int i = 0; i < 8; i++)
					{
						double angle = Math.PI * i / 4;
						g.DrawLine(p, 10 + (float)Math.Cos(angle) * 5.5f, 10 + (float)Math.Sin(angle) * 5.5f, 10 + (float)Math.Cos(angle) * 7.5f, 10 + (float)Math.Sin(angle) * 7.5f);
					}
					g.DrawEllipse(p, 4.5f, 4.5f, 11, 11);
					g.DrawEllipse(p, 8, 8, 4, 4);
					break;
				case Glyph.Info:
					g.DrawEllipse(p, 3, 3, 14, 14);
					g.DrawLine(p, 10, 9, 10, 14);
					g.DrawLine(p, 10, 6, 10, 6.2f);
					break;
				case Glyph.Sort:
					g.DrawLine(p, 4, 5.5f, 16, 5.5f);
					g.DrawLine(p, 4, 10, 12, 10);
					g.DrawLine(p, 4, 14.5f, 8, 14.5f);
					break;
				case Glyph.Grid:
					g.DrawRectangle(p, 3.5f, 3.5f, 5.5f, 5.5f);
					g.DrawRectangle(p, 11, 3.5f, 5.5f, 5.5f);
					g.DrawRectangle(p, 3.5f, 11, 5.5f, 5.5f);
					g.DrawRectangle(p, 11, 11, 5.5f, 5.5f);
					break;
				case Glyph.Trash:
					g.DrawLine(p, 4, 6, 16, 6);
					g.DrawLines(p, new[] { new PointF(8, 6), new PointF(8, 4), new PointF(12, 4), new PointF(12, 6) });
					g.DrawLines(p, new[] { new PointF(5.5f, 6), new PointF(6.5f, 16.5f), new PointF(13.5f, 16.5f), new PointF(14.5f, 6) });
					break;
				case Glyph.Pencil:
					g.DrawLines(p, new[] { new PointF(4, 16), new PointF(5, 12), new PointF(13, 4), new PointF(16, 7), new PointF(8, 15), new PointF(4, 16) });
					g.DrawLine(p, 11, 6, 14, 9);
					break;
				case Glyph.Pulse:
					g.DrawLines(p, new[] { new PointF(2, 10), new PointF(6, 10), new PointF(8.5f, 4.5f), new PointF(11.5f, 15.5f), new PointF(14, 10), new PointF(18, 10) });
					break;
				case Glyph.Copy:
					g.DrawRectangle(p, 7, 7, 9, 9);
					g.DrawLines(p, new[] { new PointF(4, 12), new PointF(4, 4), new PointF(12, 4) });
					break;
				case Glyph.Clipboard:
					g.DrawRectangle(p, 5, 5, 10, 12);
					g.DrawRectangle(p, 8, 3, 4, 3);
					g.DrawLine(p, 8, 10, 12, 10);
					g.DrawLine(p, 8, 13, 12, 13);
					break;
				case Glyph.Bell:
					g.DrawArc(p, 5, 3, 10, 10, 180, 180);
					g.DrawLines(p, new[] { new PointF(5, 8), new PointF(4.5f, 14), new PointF(15.5f, 14), new PointF(15, 8) });
					g.DrawArc(p, 8.5f, 14.5f, 3, 3, 0, 180);
					break;
				case Glyph.Terminal:
					g.DrawRectangle(p, 3, 4, 14, 12);
					g.DrawLines(p, new[] { new PointF(6, 8), new PointF(9, 10.5f), new PointF(6, 13) });
					g.DrawLine(p, 10.5f, 13, 14, 13);
					break;
				case Glyph.Moon:
					using (GraphicsPath moon = new GraphicsPath())
					using (GraphicsPath cut = new GraphicsPath())
					{
						moon.AddEllipse(4, 4, 12, 12);
						cut.AddEllipse(8, 2.5f, 11, 11);
						using (Region reg = new Region(moon))
						using (SolidBrush mb = new SolidBrush(color))
						{
							reg.Exclude(cut);
							g.FillRegion(mb, reg);
						}
					}
					break;
				case Glyph.Download:
					g.DrawLine(p, 10, 4, 10, 12);
					g.DrawLines(p, new[] { new PointF(6.5f, 9), new PointF(10, 12.5f), new PointF(13.5f, 9) });
					g.DrawLine(p, 4, 16, 16, 16);
					break;
				case Glyph.Tag:
					g.DrawLines(p, new[] { new PointF(4, 4), new PointF(10, 4), new PointF(16.5f, 10.5f), new PointF(10.5f, 16.5f), new PointF(4, 10), new PointF(4, 4) });
					using (SolidBrush tb = new SolidBrush(color)) g.FillEllipse(tb, 6.2f, 6.2f, 2.4f, 2.4f);
					break;
				case Glyph.Dot:
					g.DrawEllipse(p, 3.5f, 3.5f, 13, 13);
					using (SolidBrush db = new SolidBrush(color)) g.FillEllipse(db, 7, 7, 6, 6);
					break;
				case Glyph.Plus:
					g.DrawLine(p, 10, 4, 10, 16);
					g.DrawLine(p, 4, 10, 16, 10);
					break;
				case Glyph.Check:
					g.DrawLines(p, new[] { new PointF(4, 10.5f), new PointF(8.5f, 15), new PointF(16, 6) });
					break;
				case Glyph.Eye:
					g.DrawBezier(p, 2, 10, 6, 4, 14, 4, 18, 10);
					g.DrawBezier(p, 2, 10, 6, 16, 14, 16, 18, 10);
					g.DrawEllipse(p, 8, 8, 4, 4);
					break;
				case Glyph.Palette:
					g.DrawEllipse(p, 3, 3, 14, 14);
					using (SolidBrush pb = new SolidBrush(color))
					{
						g.FillEllipse(pb, 6.2f, 7.2f, 2.2f, 2.2f);
						g.FillEllipse(pb, 9.4f, 5.2f, 2.2f, 2.2f);
						g.FillEllipse(pb, 12.4f, 8f, 2.2f, 2.2f);
						g.FillEllipse(pb, 11.4f, 12f, 2.2f, 2.2f);
					}
					break;
				case Glyph.Layers:
					g.DrawLines(p, new[] { new PointF(10, 3), new PointF(17, 7), new PointF(10, 11), new PointF(3, 7), new PointF(10, 3) });
					g.DrawLines(p, new[] { new PointF(3, 10.5f), new PointF(10, 14.5f), new PointF(17, 10.5f) });
					g.DrawLines(p, new[] { new PointF(3, 13.5f), new PointF(10, 17.5f), new PointF(17, 13.5f) });
					break;
				case Glyph.Chat:
					g.DrawRectangle(p, 3, 4, 14, 10);
					g.DrawLines(p, new[] { new PointF(7, 14), new PointF(7, 17), new PointF(10.5f, 14) });
					break;
				case Glyph.Pointer:
					g.DrawLines(p, new[] { new PointF(5, 3.5f), new PointF(5, 15), new PointF(8, 12), new PointF(10.5f, 17), new PointF(12.5f, 16), new PointF(10, 11.2f), new PointF(14, 11), new PointF(5, 3.5f) });
					break;
				case Glyph.Search:
					g.DrawEllipse(p, 4, 4, 9, 9);
					g.DrawLine(p, 12, 12, 16, 16);
					break;
				}
			}
			g.Restore(state);
		}
	}

	internal static class Anim
	{
		public static Color Mix(Color a, Color b, float t)
		{
			t = Math.Max(0f, Math.Min(1f, t));
			return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
		}

		public static float EaseOut(float t)
		{
			float u = 1f - Math.Max(0f, Math.Min(1f, t));
			return 1f - u * u * u;
		}
	}

	// Botón plano con icono, texto opcional y transición al pasar el ratón.
	internal class IconButton : Control
	{
		private readonly Timer _fade = new Timer { Interval = 15 };
		private float _level;
		private bool _hover;

		public Glyph Glyph { get; set; }
		private Color _hoverColor;
		public Color HoverColor { get { return _hoverColor.IsEmpty ? Theme.CardHover : _hoverColor; } set { _hoverColor = value; } }
		public bool Filled { get; set; }

		public IconButton()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
			SetStyle(ControlStyles.Selectable, false);
			BackColor = Theme.Bar;
			Cursor = Cursors.Hand;
			_fade.Tick += (s, e) =>
			{
				_level = Math.Max(0f, Math.Min(1f, _level + (_hover ? 0.18f : -0.18f)));
				if (_level <= 0f || _level >= 1f) _fade.Stop();
				Invalidate();
			};
		}

		protected override void OnMouseEnter(EventArgs e) { _hover = true; _fade.Start(); base.OnMouseEnter(e); }

		protected override void OnMouseLeave(EventArgs e) { _hover = false; _fade.Start(); base.OnMouseLeave(e); }

		protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

		protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.Clear(BackColor);
			Color rest = Filled ? Theme.Button : BackColor;
			using (GraphicsPath path = Theme.Rounded(new Rectangle(1, 1, Width - 3, Height - 3), Theme.S(7)))
			using (SolidBrush b = new SolidBrush(Anim.Mix(rest, HoverColor, _level)))
			{
				g.FillPath(b, path);
			}
			Color ink = Enabled ? Theme.Text : Theme.Muted;
			int icon = Theme.S(16);
			if (string.IsNullOrEmpty(Text))
			{
				Icons.Draw(g, Glyph, new RectangleF((Width - icon) / 2f, (Height - icon) / 2f, icon, icon), ink);
				return;
			}
			using (Font f = new Font("Segoe UI", 8.25f))
			{
				Size size = Theme.Measure(g, Text, f);
				int total = icon + Theme.S(5) + size.Width;
				int x = Math.Max(Theme.S(4), (Width - total) / 2);
				Icons.Draw(g, Glyph, new RectangleF(x, (Height - icon) / 2f, icon, icon), ink);
				TextRenderer.DrawText(g, Text, f, new Rectangle(x + icon + Theme.S(5), (Height - size.Height) / 2, Width - x - icon - Theme.S(7), size.Height), ink, Theme.TextFlags | TextFormatFlags.EndEllipsis);
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing) _fade.Dispose();
			base.Dispose(disposing);
		}
	}

	// Reduce las fotos por pasos y las recorta con borde suavizado.
	internal static class AvatarRenderer
	{
		private static readonly ConditionalWeakTable<Image, Dictionary<long, Bitmap>> Cache = new ConditionalWeakTable<Image, Dictionary<long, Bitmap>>();

		public static Bitmap Get(Image source, int size, bool circle)
		{
			Dictionary<long, Bitmap> set = Cache.GetValue(source, k => new Dictionary<long, Bitmap>());
			long key = size * 2 + (circle ? 1 : 0);
			Bitmap result;
			if (set.TryGetValue(key, out result)) return result;

			Bitmap work = Scale(source, Math.Min(source.Width, size * 8), Math.Min(source.Height, size * 8));
			while (work.Width / 2 >= size * 2 && work.Height / 2 >= size * 2)
			{
				Bitmap half = Scale(work, work.Width / 2, work.Height / 2);
				work.Dispose();
				work = half;
			}
			// Se dibuja al doble para suavizar el contorno y luego se reduce.
			int big = size * 2;
			using (Bitmap square = new Bitmap(big, big, PixelFormat.Format32bppPArgb))
			{
				float ratio = Math.Min((float)big / work.Width, (float)big / work.Height);
				float w = work.Width * ratio, h = work.Height * ratio;
				using (Bitmap fitted = new Bitmap(big, big, PixelFormat.Format32bppPArgb))
				{
					using (Graphics g = Quality(fitted)) Paint(g, work, new RectangleF((big - w) / 2, (big - h) / 2, w, h));
					using (Graphics g = Quality(square))
					using (TextureBrush brush = new TextureBrush(fitted, WrapMode.Clamp))
					using (GraphicsPath path = new GraphicsPath())
					{
						if (circle) path.AddEllipse(1, 1, big - 2, big - 2);
						else path.AddPath(Theme.Rounded(new Rectangle(1, 1, big - 2, big - 2), big / 4), false);
						g.FillPath(brush, path);
					}
				}
				result = Scale(square, size, size);
			}
			work.Dispose();
			set[key] = result;
			return result;
		}

		private static Graphics Quality(Bitmap target)
		{
			Graphics g = Graphics.FromImage(target);
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.CompositingQuality = CompositingQuality.HighQuality;
			return g;
		}

		private static void Paint(Graphics g, Image source, RectangleF target)
		{
			using (ImageAttributes a = new ImageAttributes())
			{
				a.SetWrapMode(WrapMode.TileFlipXY);
				g.DrawImage(source, Rectangle.Round(target), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, a);
			}
		}

		private static Bitmap Scale(Image source, int width, int height)
		{
			Bitmap b = new Bitmap(Math.Max(1, width), Math.Max(1, height), PixelFormat.Format32bppPArgb);
			using (Graphics g = Quality(b)) Paint(g, source, new RectangleF(0, 0, b.Width, b.Height));
			return b;
		}
	}
}
