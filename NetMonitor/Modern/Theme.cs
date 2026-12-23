using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NetMonitor
{
	internal static class Theme
	{
		public static Color Back, Bar, Card, CardHover, Button, Text, Muted, Online, Warning, Offline, Accent;

		public static bool Light { get; private set; }

		// Los recuadros son casi opacos aunque el fondo sea translúcido.
		public static int CardAlpha { get { return 242; } }

		public static Color Alpha(Color color, int alpha)
		{
			return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), color.R, color.G, color.B);
		}

		public static Color Second = Color.FromArgb(125, 80, 220), Edge = Color.FromArgb(230, 80, 190);

		public static readonly string[] SkinNames = { "Grafito", "Océano", "Esmeralda", "Violeta", "Ámbar", "Neón" };

		static Theme()
		{
			Apply("Oscuro", "Grafito");
		}

		public static void Apply(string mode, string skin)
		{
			Second = skin == "Neón" ? Color.FromArgb(104, 108, 116) : Color.FromArgb(125, 80, 220);
			Edge = skin == "Neón" ? Color.FromArgb(236, 239, 245) : Color.FromArgb(230, 80, 190);
			Light = mode == "Claro" || mode == "Según Windows" && WindowsUsesLight();
			Color tint;
			float amount = 0.22f;
			switch (skin)
			{
			case "Océano": tint = Color.FromArgb(8, 95, 140); Accent = Color.FromArgb(0, 176, 214); amount = 0.34f; break;
			case "Esmeralda": tint = Color.FromArgb(10, 105, 70); Accent = Color.FromArgb(38, 188, 122); amount = 0.32f; break;
			case "Violeta": tint = Color.FromArgb(95, 50, 165); Accent = Color.FromArgb(150, 112, 255); amount = 0.32f; break;
			case "Ámbar": tint = Color.FromArgb(125, 78, 8); Accent = Color.FromArgb(230, 150, 20); amount = 0.28f; break;
			case "Neón": tint = Color.FromArgb(0, 0, 0); Accent = Color.FromArgb(178, 185, 198); amount = 0.5f; break;
			default: tint = Color.FromArgb(40, 46, 56); Accent = Color.FromArgb(56, 142, 255); amount = 0.05f; break;
			}
			if (Light)
			{
				Color wash = skin == "Neón" ? Accent : tint;
				float soft = skin == "Grafito" ? 0f : 0.09f;
				Back = Anim.Mix(Color.FromArgb(228, 232, 239), wash, soft);
				Bar = Anim.Mix(Color.FromArgb(247, 249, 252), wash, soft * 0.5f);
				Card = Color.FromArgb(255, 255, 255);
				CardHover = Anim.Mix(Color.FromArgb(236, 242, 250), Accent, 0.08f);
				Button = Anim.Mix(Color.FromArgb(229, 234, 242), wash, soft);
				Text = Color.FromArgb(22, 30, 42);
				Muted = Color.FromArgb(92, 104, 122);
				Online = Color.FromArgb(18, 140, 85);
				Warning = Color.FromArgb(170, 108, 0);
				Offline = Color.FromArgb(206, 44, 62);
			}
			else
			{
				if (skin == "Neón")
				{
					// Negro puro con grises: sin tonos rojizos.
					Back = Color.FromArgb(6, 7, 9);
					Bar = Color.FromArgb(13, 14, 17);
					Card = Color.FromArgb(24, 26, 30);
					CardHover = Color.FromArgb(37, 40, 46);
					Button = Card;
					Text = Color.FromArgb(238, 240, 244);
					Muted = Color.FromArgb(152, 157, 166);
					Online = Color.FromArgb(46, 204, 133);
					Warning = Color.FromArgb(245, 180, 50);
					Offline = Color.FromArgb(240, 84, 96);
					return;
				}
				Back = Anim.Mix(Color.FromArgb(18, 22, 30), tint, amount * 0.8f);
				Bar = Anim.Mix(Color.FromArgb(26, 32, 43), tint, amount);
				Card = Anim.Mix(Color.FromArgb(33, 41, 54), tint, amount);
				CardHover = Anim.Mix(Color.FromArgb(46, 56, 73), tint, amount);
				Button = Card;
				Text = Color.FromArgb(236, 240, 245);
				Muted = Color.FromArgb(148, 160, 178);
				Online = Color.FromArgb(46, 204, 133);
				Warning = Color.FromArgb(245, 180, 50);
				Offline = Color.FromArgb(240, 84, 96);
			}
		}

		private static bool WindowsUsesLight()
		{
			try
			{
				object value = Microsoft.Win32.Registry.GetValue("HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "AppsUseLightTheme", 0);
				return value is int && (int)value == 1;
			}
			catch (Exception) { return false; }
		}

		public const TextFormatFlags TextFlags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

		// Medir sin EndEllipsis: con un tamaño vacío devolvería el ancho del texto ya recortado.
		public static Size Measure(Graphics g, string text, Font font)
		{
			return TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, int.MaxValue), TextFlags);
		}

		private static float _scale;

		// Escala elegida por la persona (50 % a 150 %): se suma a la del sistema.
		public static float UiScale { get; private set; } = 1f;

		public static void SetUiScale(int percent)
		{
			UiScale = Math.Max(50, Math.Min(150, percent)) / 100f;
		}

		private static float DpiScale
		{
			get
			{
				if (_scale <= 0f)
				{
					using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
					{
						_scale = Math.Max(1f, g.DpiX / 96f);
					}
				}
				return _scale;
			}
		}

		public static float Scale { get { return DpiScale * UiScale; } }

		public static int S(int value)
		{
			return (int)Math.Round(value * Scale);
		}

		public static GraphicsPath Rounded(Rectangle r, int radius)
		{
			int d = radius * 2;
			GraphicsPath p = new GraphicsPath();
			p.AddArc(r.X, r.Y, d, d, 180, 90);
			p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
			p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
			p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
			p.CloseFigure();
			return p;
		}

		[DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
		private static extern int SetWindowTheme(IntPtr hWnd, string app, string idList);

		[DllImport("dwmapi.dll")]
		private static extern int DwmSetWindowAttribute(IntPtr hWnd, int attr, ref int value, int size);

		// Barras de desplazamiento oscuras (Windows 10 1809 o posterior).
		public static void DarkScrollBars(Control c)
		{
			try { SetWindowTheme(c.Handle, Light ? "Explorer" : "DarkMode_Explorer", null); }
			catch (DllNotFoundException) { }
			catch (EntryPointNotFoundException) { }
		}

		// Esquinas redondeadas de Windows 11; en Windows 10 la llamada se ignora.
		public static void RoundCorners(Form f, bool rounded = true)
		{
			try
			{
				int round = rounded ? 2 : 1;
				DwmSetWindowAttribute(f.Handle, 33, ref round, 4);
			}
			catch (DllNotFoundException) { }
			catch (EntryPointNotFoundException) { }
		}
	}
}
