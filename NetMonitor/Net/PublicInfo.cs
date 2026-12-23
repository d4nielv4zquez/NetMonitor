using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace NetMonitor
{
	// IP pública y país de la conexión actual, con su bandera ya difuminada para usarla de fondo.
	internal static class PublicInfo
	{
		public static string Ip = "", Country = "", Code = "";
		public static Bitmap Flag;
		public static DateTime Updated = DateTime.MinValue;
		public static event Action Changed;
		private static DateTime _attempt = DateTime.MinValue;
		private static bool _busy;

		public static bool Ready { get { return Ip.Length > 0; } }

		// Toca consultar: no hay dato reciente y no se ha intentado en el último minuto.
		public static bool Due { get { return !Fresh && DateTime.UtcNow - _attempt > TimeSpan.FromSeconds(60); } }

		public static bool Fresh { get { return Ready && DateTime.UtcNow - Updated < TimeSpan.FromMinutes(15); } }

		private static bool IsWeb(string url)
		{
			Uri uri;
			return Uri.TryCreate(url, UriKind.Absolute, out uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
		}

		private static async Task<byte[]> Download(string url, int timeout)
		{
			ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
			HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
			request.Timeout = timeout;
			request.ReadWriteTimeout = timeout;
			request.UserAgent = "NetMonitor";
			using (WebResponse response = await request.GetResponseAsync())
			using (Stream stream = response.GetResponseStream())
			using (MemoryStream copy = new MemoryStream())
			{
				await stream.CopyToAsync(copy);
				return copy.ToArray();
			}
		}

		private static string Text(System.Collections.Generic.Dictionary<string, object> d, params string[] keys)
		{
			foreach (string k in keys)
			{
				object v;
				if (d.TryGetValue(k, out v) && v != null && v.ToString().Length > 0) return v.ToString();
			}
			return "";
		}

		// Copia pequeña con desenfoque de caja (tres pasadas); al ampliarla queda un difuminado suave.
		private static Bitmap Blurred(Image full)
		{
			int w = 96, h = Math.Max(24, w * full.Height / Math.Max(1, full.Width));
			Bitmap small = new Bitmap(full, new Size(w, h));
			Color[,] pixels = new Color[w, h];
			for (int x = 0; x < w; x++)
				for (int y = 0; y < h; y++) pixels[x, y] = small.GetPixel(x, y);
			for (int pass = 0; pass < 3; pass++)
			{
				pixels = Box(pixels, w, h, 3, true);
				pixels = Box(pixels, w, h, 3, false);
			}
			for (int x = 0; x < w; x++)
				for (int y = 0; y < h; y++) small.SetPixel(x, y, pixels[x, y]);
			return small;
		}

		private static Color[,] Box(Color[,] source, int w, int h, int radius, bool horizontal)
		{
			Color[,] result = new Color[w, h];
			for (int x = 0; x < w; x++)
				for (int y = 0; y < h; y++)
				{
					int r = 0, g = 0, b = 0, n = 0;
					for (int k = -radius; k <= radius; k++)
					{
						int px = horizontal ? Math.Max(0, Math.Min(w - 1, x + k)) : x;
						int py = horizontal ? y : Math.Max(0, Math.Min(h - 1, y + k));
						Color c = source[px, py];
						r += c.R; g += c.G; b += c.B; n++;
					}
					result[x, y] = Color.FromArgb(r / n, g / n, b / n);
				}
			return result;
		}

		public static async Task Refresh()
		{
			if (_busy) return;
			AppSettings a = AppSettings.Current;
			if (!a.ShowPublicIp || !IsWeb(a.IpApiUrl)) return;
			_busy = true;
			_attempt = DateTime.UtcNow;
			try
			{
				byte[] raw = await Download(a.IpApiUrl, 6000);
				var data = new JavaScriptSerializer().DeserializeObject(System.Text.Encoding.UTF8.GetString(raw)) as System.Collections.Generic.Dictionary<string, object>;
				if (data == null) return;
				string ip = Text(data, "ip", "query"), country = Text(data, "country", "country_name"), code = Text(data, "country_code", "countryCode");
				IPAddress parsed;
				if (!IPAddress.TryParse(ip, out parsed)) return;
				Bitmap flag = null;
				if (code.Length == 2 && IsWeb(a.FlagUrl))
				{
					string file = Path.Combine(modCommon.CurrentDirectory, "Data", "Flags", code.ToLowerInvariant() + ".png");
					try
					{
						if (!File.Exists(file))
						{
							byte[] png = await Download(a.FlagUrl.Replace("{cc}", code.ToLowerInvariant()), 6000);
							Directory.CreateDirectory(Path.GetDirectoryName(file));
							File.WriteAllBytes(file, png);
						}
						using (Image full = modCommon.ImageFromFile(file))
						{
							flag = Blurred(full);
						}
					}
					catch (Exception) { }
				}
				Ip = parsed.ToString();
				Country = country;
				Code = code.ToUpperInvariant();
				Bitmap old = Flag;
				Flag = flag;
				if (old != null) old.Dispose();
				Updated = DateTime.UtcNow;
				if (Changed != null) Changed();
			}
			catch (Exception) { }
			finally { _busy = false; }
		}
	}
}
