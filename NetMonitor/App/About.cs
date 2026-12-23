using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace NetMonitor
{
	internal static class Product
	{
		public const string Name = "NetMonitor";
		public const string Version = "6.4";
		public const string Author = "Daniel Alejandro Castillo Vázquez";
		public const string Email = "d4nielv4zquez.pc@gmail.com";
		public const string GitHubUrl = "https://github.com/d4nielv4zquez/";
		// El número no se muestra: solo viaja dentro del enlace y del código QR.
		public const string WhatsAppUrl = "https://wa.me/5353862949";

		private static Icon _icon;
		private static Image _mark;

		public static Icon AppIcon
		{
			get
			{
				if (_icon == null)
				{
					using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("NetMonitor.app.ico")) _icon = new Icon(s, SystemInformation.IconSize);
				}
				return _icon;
			}
		}

		public static Image Mark
		{
			get
			{
				if (_mark == null)
				{
					using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("NetMonitor.mark.png")) _mark = new Bitmap(Image.FromStream(s));
				}
				return _mark;
			}
		}

		public static void DrawMark(Graphics g, RectangleF r)
		{
			g.DrawImage(Mark, r);
		}

		public static void Open(string target)
		{
			try { Process.Start(target); }
			catch (Exception)
			{
				MessageBox.Show("No se pudo abrir: " + target, Name);
			}
		}
	}

	internal class frmAboutBox : GlassWindow
	{
		private static frmAboutBox _open;

		// Cada ficha usa Logos\<archivo>.png si existe; si no, sus siglas.
		private static readonly string[][] Technologies =
		{
			new[] { "C#", "C#", "csharp", "123,63,190" },
			new[] { ".NET", ".NET 4.8", "dotnet", "81,63,212" },
			new[] { "WF", "WinForms", "winforms", "0,120,212" },
			new[] { "VS", "Visual Studio", "visualstudio", "150,90,200" },
			new[] { "GH", "GitHub", "github", "36,41,47" }
		};

		private readonly Dictionary<string, Image> _logos = new Dictionary<string, Image>();
		private string _copied = "";

		public static void Display()
		{
			if (_open == null || _open.IsDisposed) _open = new frmAboutBox();
			_open.Show();
			_open.Activate();
			_open.RequestRender();
		}

		private frmAboutBox()
		{
			Text = "Acerca de " + Product.Name;
			Icon = Product.AppIcon;
			ShowInTaskbar = false;
			StartPosition = FormStartPosition.CenterScreen;
			ClientSize = new Size(Theme.S(380), Theme.S(590));
			TopMost = true;
			KeyPreview = true;
			KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
		}

		protected override void Render(Graphics g)
		{
			float w = ClientSize.Width, h = ClientSize.Height, radius = Theme.S(22);
			RectangleF all = new RectangleF(0.5f, 0.5f, w - 1, h - 1);
			Gfx.Fill(g, all, radius, Theme.Alpha(Theme.Back, 246));
			GraphicsState state = g.Save();
			using (GraphicsPath p = Gfx.Path(all, radius)) g.SetClip(p);
			RectangleF head = new RectangleF(0, 0, w, Theme.S(150));
			using (LinearGradientBrush b = new LinearGradientBrush(head, Theme.Alpha(Theme.Accent, 235), Color.FromArgb(215, 98, 60, 210), 25f)) g.FillRectangle(b, head);
			using (SolidBrush b = new SolidBrush(Color.FromArgb(22, 255, 255, 255)))
			{
				g.FillEllipse(b, w - Theme.S(130), -Theme.S(70), Theme.S(200), Theme.S(200));
				g.FillEllipse(b, -Theme.S(60), Theme.S(70), Theme.S(150), Theme.S(150));
			}
			g.Restore(state);
			Gfx.Stroke(g, all, radius, Color.FromArgb(60, 255, 255, 255), 1f);

			Product.DrawMark(g, new RectangleF(Theme.S(24), Theme.S(40), Theme.S(72), Theme.S(72)));
			Gfx.Text(g, Product.Name, Gfx.Font(20f, FontStyle.Bold), Color.White, new RectangleF(Theme.S(110), Theme.S(48), w - Theme.S(120), Theme.S(36)));
			Gfx.Text(g, "Monitor de red  ·  versión " + Product.Version, Gfx.Font(9f), Color.FromArgb(225, 255, 255, 255), new RectangleF(Theme.S(111), Theme.S(86), w - Theme.S(120), Theme.S(20)));

			RectangleF close = new RectangleF(w - Theme.S(40), Theme.S(10), Theme.S(30), Theme.S(30));
			if (HoverId == "close") Gfx.Fill(g, close, close.Width / 2, Color.FromArgb(80, 255, 255, 255));
			Icons.Draw(g, Glyph.Close, RectangleF.Inflate(close, -Theme.S(7), -Theme.S(7)), Color.White);
			AddHit("close", close, e => Close());

			float pad = Theme.S(16), width = w - pad * 2;
			RectangleF owner = new RectangleF(pad, Theme.S(166), width, Theme.S(76));
			Gfx.Card(g, owner, Theme.S(14), Theme.Card);
			Image avatar;
			if (!_logos.TryGetValue("avatar", out avatar)) _logos["avatar"] = avatar = LoadLogo("avatar");
			RectangleF face = new RectangleF(owner.X + Theme.S(14), owner.Y + Theme.S(12), Theme.S(52), Theme.S(52));
			using (Pen ring = new Pen(Theme.Alpha(Theme.Accent, 200), 2f)) g.DrawEllipse(ring, RectangleF.Inflate(face, Theme.S(2), Theme.S(2)));
			if (avatar != null)
			{
				g.InterpolationMode = InterpolationMode.HighQualityBicubic;
				g.DrawImage(avatar, face);
			}
			else Gfx.Fill(g, face, face.Width / 2, Theme.Alpha(Theme.Accent, 120));
			float tx = owner.X + Theme.S(80);
			Gfx.Text(g, "Propietario y desarrollador", Gfx.Font(8f), Theme.Muted, new RectangleF(tx, owner.Y + Theme.S(14), owner.Right - tx - Theme.S(8), Theme.S(18)));
			Gfx.Text(g, Product.Author, Gfx.Font(10.5f, FontStyle.Bold), Theme.Text, new RectangleF(tx, owner.Y + Theme.S(34), owner.Right - tx - Theme.S(8), Theme.S(24)));

			Contact(g, "mail", new RectangleF(pad, Theme.S(252), width, Theme.S(40)), Glyph.External, Product.Email, "Escribir", () => Product.Open("mailto:" + Product.Email));

			// WhatsApp: código QR para escribir sin mostrar el número.
			RectangleF wa = new RectangleF(pad, Theme.S(300), width, Theme.S(84));
			Gfx.Card(g, wa, Theme.S(12), HoverId == "wa" ? Theme.CardHover : Theme.Card);
			Image qr;
			if (!_logos.TryGetValue("whatsapp_qr", out qr)) _logos["whatsapp_qr"] = qr = LoadLogo("whatsapp_qr");
			RectangleF qrBox = new RectangleF(wa.X + Theme.S(9), wa.Y + Theme.S(7), Theme.S(70), Theme.S(70));
			Gfx.Fill(g, RectangleF.Inflate(qrBox, Theme.S(3), Theme.S(3)), Theme.S(8), Color.White);
			if (qr != null)
			{
				g.InterpolationMode = InterpolationMode.NearestNeighbor;
				g.DrawImage(qr, qrBox);
				g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			}
			Gfx.Text(g, "WhatsApp", Gfx.Font(10f, FontStyle.Bold), Theme.Text, new RectangleF(wa.X + Theme.S(88), wa.Y + Theme.S(14), wa.Width - Theme.S(100), Theme.S(20)));
			Gfx.Text(g, "Escanee el código con su teléfono para escribirme.", Gfx.Font(8f), Theme.Muted, new RectangleF(wa.X + Theme.S(88), wa.Y + Theme.S(36), wa.Width - Theme.S(100), Theme.S(18)));
			Gfx.Text(g, "Abrir en WhatsApp", Gfx.Font(8f, FontStyle.Bold), Theme.Accent, new RectangleF(wa.X + Theme.S(88), wa.Y + Theme.S(56), wa.Width - Theme.S(100), Theme.S(18)));
			AddHit("wa", wa, e => Product.Open(Product.WhatsAppUrl), () => "Abrir WhatsApp");

			Contact(g, "github", new RectangleF(pad, Theme.S(392), width, Theme.S(40)), Glyph.External, GitHubText(), "Abrir", OpenGitHub);

			RectangleF tools = new RectangleF(pad, Theme.S(442), width, Theme.S(132));
			Gfx.Card(g, tools, Theme.S(14), Theme.Card);
			Gfx.Text(g, "Programación y herramientas", Gfx.Font(8f), Theme.Muted, new RectangleF(tools.X, tools.Y + Theme.S(8), width, Theme.S(18)), StringAlignment.Center);
			float slot = (width - Theme.S(8)) / Technologies.Length;
			int tile = Theme.S(42);
			for (int i = 0; i < Technologies.Length; i++)
			{
				string[] t = Technologies[i];
				float x = tools.X + Theme.S(4) + slot * i;
				Rectangle r = new Rectangle((int)(x + (slot - tile) / 2), (int)tools.Y + Theme.S(34), tile, tile);
				Image logo;
				if (!_logos.TryGetValue(t[2], out logo)) _logos[t[2]] = logo = LoadLogo(t[2]);
				if (t[2] == "github")
				{
					if (HoverId == "gh-tile") Gfx.Fill(g, RectangleF.Inflate(r, Theme.S(4), Theme.S(4)), Theme.S(14), Theme.CardHover);
					AddHit("gh-tile", RectangleF.Inflate(r, Theme.S(4), Theme.S(4)), e => OpenGitHub());
				}
				if (logo != null) g.DrawImage(AvatarRenderer.Get(logo, tile, false), r);
				else
				{
					string[] c = t[3].Split(',');
					Gfx.Fill(g, r, Theme.S(12), Color.FromArgb(int.Parse(c[0]), int.Parse(c[1]), int.Parse(c[2])));
					Gfx.Text(g, t[0], Gfx.Font(10f, FontStyle.Bold), Color.White, r, StringAlignment.Center);
				}
				Gfx.Text(g, t[1], Gfx.Font(7.25f), Theme.Muted, new RectangleF(x - Theme.S(3), r.Bottom + Theme.S(6), slot + Theme.S(6), Theme.S(16)), StringAlignment.Center);
			}
			Gfx.Text(g, "Incluye websocket-sharp y controles MetroFramework", Gfx.Font(7f), Theme.Muted, new RectangleF(tools.X, tools.Bottom - Theme.S(24), width, Theme.S(16)), StringAlignment.Center);
		}

		// Logotipos incrustados en el programa; si falta alguno se muestran las siglas.
		private static Image LoadLogo(string name)
		{
			try
			{
				using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("NetMonitor.logo." + name + ".png"))
				{
					if (s == null) return null;
					using (MemoryStream copy = new MemoryStream())
					{
						s.CopyTo(copy);
						return Image.FromStream(new MemoryStream(copy.ToArray()));
					}
				}
			}
			catch (Exception) { return null; }
		}

		private static string GitHubText()
		{
			return Product.GitHubUrl.Replace("https://", "").TrimEnd('/');
		}

		private static void OpenGitHub()
		{
			Product.Open(Product.GitHubUrl);
		}

		private void Contact(Graphics g, string id, RectangleF r, Glyph glyph, string text, string action, Action click)
		{
			Gfx.Card(g, r, Theme.S(12), HoverId == id ? Theme.CardHover : Theme.Card);
			Icons.Draw(g, glyph, new RectangleF(r.X + Theme.S(14), r.Y + Theme.S(12), Theme.S(16), Theme.S(16)), Theme.Accent);
			Gfx.Text(g, text, Gfx.Font(9f), Theme.Text, new RectangleF(r.X + Theme.S(40), r.Y + Theme.S(10), r.Width - Theme.S(110), Theme.S(20)));
			Gfx.Text(g, action, Gfx.Font(8f, FontStyle.Bold), Theme.Accent, new RectangleF(r.Right - Theme.S(84), r.Y + Theme.S(10), Theme.S(72), Theme.S(20)), StringAlignment.Far);
			AddHit(id, r, e => click());
		}
	}
}
