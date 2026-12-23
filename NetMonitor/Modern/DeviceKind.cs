using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace NetMonitor
{
	public enum DeviceKind
	{
		Auto,
		Windows,
		Linux,
		Android,
		Apple,
		Router,
		Camara,
		TV,
		Servidor,
		NAS,
		Impresora,
		Internet,
		Desconocido
	}

	internal static class DeviceKinds
	{
		private static readonly Dictionary<DeviceKind, Image> Custom = new Dictionary<DeviceKind, Image>();

		private static readonly HashSet<DeviceKind> Checked = new HashSet<DeviceKind>();

		public static DeviceKind Parse(string value)
		{
			DeviceKind kind;
			if (Enum.TryParse(value, true, out kind) && Enum.IsDefined(typeof(DeviceKind), kind))
			{
				return kind;
			}
			return DeviceKind.Auto;
		}

		public static string Label(DeviceKind kind)
		{
			switch (kind)
			{
			case DeviceKind.Auto: return "Automático";
			case DeviceKind.Linux: return "Linux";
			case DeviceKind.Apple: return "Apple";
			case DeviceKind.Router: return "Router";
			case DeviceKind.Camara: return "Cámara";
			case DeviceKind.TV: return "Televisor";
			case DeviceKind.NAS: return "NAS";
			case DeviceKind.Impresora: return "Impresora";
			case DeviceKind.Internet: return "Internet";
			case DeviceKind.Desconocido: return "Desconocido";
			default: return kind.ToString();
			}
		}

		// Primero el nombre del equipo; si no dice nada, el TTL de la respuesta.
		public static DeviceKind Detect(string name, string ip, int replyTtl, out bool estimated)
		{
			estimated = false;
			string n = " " + (name ?? "").ToLowerInvariant() + " ";
			if (Has(n, "cam_", "cam ", "camara", "cámara", "camera", "security center", "hosafe", "dvr", "nvr")) return DeviceKind.Camara;
			if (Has(n, "webos", " tv ", "smart tv", "smarttv", "chromecast")) return DeviceKind.TV;
			if (Has(n, "mikrotik", "router", "switch", "tl-", "tp-link", "ubiquiti", "unifi", "nanostation", "litebeam", " cpe", "adwifi", "wifi_", "tenda", "openwrt", "gateway")) return DeviceKind.Router;
			if (Has(n, "redmi", "xiaomi", "samsung", "tcl ", "alcatel", "stylo", "android", "galaxy", "fire hd", "motorola", "pixel", "poco ")) return DeviceKind.Android;
			if (Has(n, "iphone", "ipad", "macbook", "imac", "apple")) return DeviceKind.Apple;
			if (Has(n, "internet", "intr@net", "intranet", "google", "cloudflare")) return DeviceKind.Internet;
			if (Has(n, " nas ", "synology", "qnap", "truenas", "diskstation", "readynas", "almacenamiento")) return DeviceKind.NAS;
			if (Has(n, "impresora", "printer", "laserjet", "deskjet", "epson", "brother", "canon ", "xerox")) return DeviceKind.Impresora;
			if (Has(n, "vps", "server", "servidor")) return DeviceKind.Servidor;
			if (Has(n, "linux", "ubuntu", "debian", "raspberry", "kindle", "proxmox")) return DeviceKind.Linux;
			if (Has(n, "windows", "desktop", "laptop", "(lap)", " pc ", "envy")) return DeviceKind.Windows;
			if (replyTtl > 0)
			{
				estimated = true;
				if (replyTtl > 128) return DeviceKind.Router;
				if (replyTtl > 64) return DeviceKind.Windows;
				if (replyTtl > 32) return DeviceKind.Linux;
				estimated = false;
			}
			return DeviceKind.Desconocido;
		}

		private static bool Has(string text, params string[] keys)
		{
			foreach (string k in keys)
			{
				if (text.Contains(k)) return true;
			}
			return false;
		}

		private static Color ColorOf(DeviceKind kind)
		{
			switch (kind)
			{
			case DeviceKind.Windows: return Color.FromArgb(0, 120, 212);
			case DeviceKind.Linux: return Color.FromArgb(214, 137, 16);
			case DeviceKind.Android: return Color.FromArgb(52, 160, 90);
			case DeviceKind.Apple: return Color.FromArgb(120, 125, 135);
			case DeviceKind.Router: return Color.FromArgb(125, 90, 210);
			case DeviceKind.Camara: return Color.FromArgb(200, 70, 120);
			case DeviceKind.TV: return Color.FromArgb(20, 150, 160);
			case DeviceKind.Servidor: return Color.FromArgb(80, 100, 190);
			case DeviceKind.NAS: return Color.FromArgb(60, 130, 170);
			case DeviceKind.Impresora: return Color.FromArgb(130, 110, 95);
			case DeviceKind.Internet: return Color.FromArgb(30, 130, 200);
			default: return Color.FromArgb(90, 100, 115);
			}
		}

		// Permite sustituir una insignia colocando Badges\<Tipo>.png junto al ejecutable.
		private static Image CustomBadge(DeviceKind kind)
		{
			if (Checked.Add(kind))
			{
				string file = Path.Combine(modCommon.CurrentDirectory, "Badges", kind + ".png");
				if (File.Exists(file))
				{
					Image img = modCommon.ImageFromFile(file);
					if (img != null) Custom[kind] = img;
				}
			}
			Image result;
			Custom.TryGetValue(kind, out result);
			return result;
		}

		public static void DrawBadge(Graphics g, Rectangle r, DeviceKind kind, Color ring)
		{
			using (SolidBrush b = new SolidBrush(ring))
			{
				g.FillEllipse(b, Rectangle.Inflate(r, 2, 2));
			}
			Image custom = CustomBadge(kind);
			if (custom != null)
			{
				g.DrawImage(custom, r);
				return;
			}
			using (SolidBrush b = new SolidBrush(ColorOf(kind)))
			{
				g.FillEllipse(b, r);
			}
			GraphicsState state = g.Save();
			g.TranslateTransform(r.X, r.Y);
			g.ScaleTransform(r.Width / 20f, r.Height / 20f);
			using (Pen p = new Pen(Color.White, 1.5f))
			using (SolidBrush w = new SolidBrush(Color.White))
			{
				switch (kind)
				{
				case DeviceKind.Router:
					g.DrawRectangle(p, 4.5f, 11, 11, 4);
					g.DrawLine(p, 7, 11, 6, 5);
					g.DrawLine(p, 13, 11, 14, 5);
					break;
				case DeviceKind.Camara:
					g.FillRectangle(w, 4, 7, 9, 7);
					g.FillPolygon(w, new[] { new PointF(13, 10.5f), new PointF(16.5f, 7), new PointF(16.5f, 14) });
					break;
				case DeviceKind.TV:
					g.DrawRectangle(p, 4, 5.5f, 12, 8);
					g.DrawLine(p, 7, 16, 13, 16);
					break;
				case DeviceKind.Android:
				case DeviceKind.Apple:
					g.DrawRectangle(p, 6.5f, 4, 7, 12);
					g.FillRectangle(w, 8.5f, 13, 3, 1.4f);
					break;
				case DeviceKind.Servidor:
					g.DrawRectangle(p, 5, 4.5f, 10, 4);
					g.DrawRectangle(p, 5, 11.5f, 10, 4);
					break;
				case DeviceKind.NAS:
					g.DrawRectangle(p, 5, 3.5f, 10, 3.6f);
					g.DrawRectangle(p, 5, 8.2f, 10, 3.6f);
					g.DrawRectangle(p, 5, 12.9f, 10, 3.6f);
					break;
				case DeviceKind.Impresora:
					g.DrawRectangle(p, 4, 8, 12, 5.5f);
					g.DrawRectangle(p, 6.5f, 4, 7, 4);
					g.FillRectangle(w, 6.5f, 12.5f, 7, 3.5f);
					break;
				case DeviceKind.Internet:
					g.DrawEllipse(p, 4, 4, 12, 12);
					g.DrawEllipse(p, 7.5f, 4, 5, 12);
					g.DrawLine(p, 4, 10, 16, 10);
					break;
				case DeviceKind.Windows:
					g.DrawRectangle(p, 4, 5, 12, 8);
					g.DrawLine(p, 10, 13, 10, 16);
					g.DrawLine(p, 7, 16, 13, 16);
					break;
				case DeviceKind.Linux:
					g.DrawLines(p, new[] { new PointF(4.5f, 6), new PointF(8.5f, 9.5f), new PointF(4.5f, 13) });
					g.DrawLine(p, 10, 14, 15.5f, 14);
					break;
				default:
					using (Font f = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
					using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
					{
						g.DrawString("?", f, w, new RectangleF(0, 0, 20, 20), sf);
					}
					break;
				}
			}
			g.Restore(state);
		}
	}
}
