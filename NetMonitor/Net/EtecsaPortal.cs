using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace NetMonitor
{
	public class InternetConfig
	{
		public string PortalUrl { get; set; } = "https://secure.etecsa.net:8443/";
		public string DetectUrl { get; set; } = "http://clients3.google.com/generate_204";
		public string CaptiveUrl { get; set; } = "http://www.google.com/";
		public string PingHost { get; set; } = "8.8.8.8";
		public string Username { get; set; } = "";
		public int Seconds { get; set; } = 5;
	}

	public class PortalSession
	{
		public string LogoutUrl { get; set; }
		public string Username { get; set; }
		public Dictionary<string, string> Data { get; set; }
	}

	// Protocolo del portal cautivo: formulario de acceso, token ATTRIBUTE_UUID y LogoutServlet.
	internal static class EtecsaPortal
	{
		private static string FilePath(string name)
		{
			return Path.Combine(modCommon.CurrentDirectory, "Data", name);
		}

		private static T Load<T>(string name) where T : class
		{
			try
			{
				string file = FilePath(name);
				return File.Exists(file) ? new JavaScriptSerializer().Deserialize<T>(File.ReadAllText(file)) : null;
			}
			catch (Exception) { return null; }
		}

		private static void Store(string name, object value)
		{
			Directory.CreateDirectory(FilePath(""));
			File.WriteAllText(FilePath(name), new JavaScriptSerializer().Serialize(value));
		}

		private static InternetConfig _config;

		public static InternetConfig Config
		{
			get
			{
				if (_config == null)
				{
					_config = Load<InternetConfig>("internet.cfg");
					if (_config == null)
					{
						_config = new InternetConfig();
						try { Store("internet.cfg", _config); }
						catch (Exception) { }
					}
				}
				return _config;
			}
		}

		public static void SaveConfig() { Store("internet.cfg", Config); }

		public static PortalSession Session { get { return Load<PortalSession>("sesion.cfg"); } }

		public static void ForgetSession()
		{
			if (File.Exists(FilePath("sesion.cfg"))) File.Delete(FilePath("sesion.cfg"));
		}

		// Acepta un enlace de desconexión pegado por el usuario, solo si es del portal.
		public static bool SaveLogoutLink(string link)
		{
			Uri uri;
			if (!Uri.TryCreate((link ?? "").Trim(), UriKind.Absolute, out uri) || !IsPortal(uri) || uri.AbsolutePath.IndexOf("Logout", StringComparison.OrdinalIgnoreCase) < 0) return false;
			Store("sesion.cfg", new PortalSession { LogoutUrl = uri.AbsoluteUri });
			return true;
		}

		private static bool IsPortal(Uri uri)
		{
			Uri portal = new Uri(Config.PortalUrl);
			return uri.Scheme == portal.Scheme && uri.Port == portal.Port && string.Equals(uri.Host, portal.Host, StringComparison.OrdinalIgnoreCase);
		}

		private sealed class Page
		{
			public Uri Address;
			public string Body;
			public int Status;
			public string Location;
		}

		// Comprobación de Internet real: un portal cautivo no responde con 204.
		public static async Task<bool> Probe(string url, int timeout = 6000)
		{
			try
			{
				HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
				request.AllowAutoRedirect = false;
				request.Proxy = null;
				request.KeepAlive = false;
				Task<WebResponse> response = Task.Run(() => request.GetResponseAsync());
				if (await Task.WhenAny(response, Task.Delay(timeout)) != response)
				{
					request.Abort();
					var ignored = response.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
					return false;
				}
				using (HttpWebResponse r = (HttpWebResponse)await response) return r.StatusCode == HttpStatusCode.NoContent;
			}
			catch (Exception) { return false; }
		}

		private static async Task<Page> Request(CookieContainer cookies, Uri url, Dictionary<string, string> post, bool autoRedirect)
		{
			HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
			request.CookieContainer = cookies;
			request.Proxy = null;
			request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) NetMonitor";
			request.AllowAutoRedirect = autoRedirect && post == null;
			Task<Page> work = Task.Run(async () =>
			{
				if (post != null)
				{
					byte[] data = Encoding.ASCII.GetBytes(Query(post));
					request.Method = "POST";
					request.ContentType = "application/x-www-form-urlencoded";
					using (Stream s = await request.GetRequestStreamAsync()) await s.WriteAsync(data, 0, data.Length);
				}
				WebResponse raw;
				try { raw = await request.GetResponseAsync(); }
				catch (WebException ex)
				{
					HttpWebResponse r = ex.Response as HttpWebResponse;
					if (r == null || (int)r.StatusCode < 300 || (int)r.StatusCode >= 400) throw;
					raw = r;
				}
				using (HttpWebResponse response = (HttpWebResponse)raw)
				using (StreamReader reader = new StreamReader(response.GetResponseStream()))
				{
					return new Page { Address = response.ResponseUri, Status = (int)response.StatusCode, Location = response.Headers["Location"], Body = await reader.ReadToEndAsync() };
				}
			});
			if (await Task.WhenAny(work, Task.Delay(20000)) != work)
			{
				request.Abort();
				var ignored = work.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
				throw new TimeoutException("El portal no respondió a tiempo.");
			}
			return await work;
		}

		// Envía el formulario y sigue las redirecciones, solo dentro del propio portal.
		private static async Task<List<Page>> Submit(CookieContainer cookies, Uri url, Dictionary<string, string> post)
		{
			List<Page> trail = new List<Page>();
			for (int hop = 0; hop < 6; hop++)
			{
				Page page = await Request(cookies, url, post, false);
				trail.Add(page);
				if (page.Status < 300 || page.Status >= 400 || string.IsNullOrEmpty(page.Location)) break;
				Uri next = new Uri(url, page.Location);
				if (!IsPortal(next)) break;
				if (page.Status != 307 && page.Status != 308) post = null;
				url = next;
			}
			return trail;
		}

		private static string Query(IEnumerable<KeyValuePair<string, string>> data)
		{
			return string.Join("&", data.Select(p => Uri.EscapeDataString(p.Key) + "=" + Uri.EscapeDataString(p.Value ?? "")));
		}

		private static string Attribute(string tag, string name)
		{
			Match m = Regex.Match(tag, "\\b" + name + "\\s*=\\s*(?:\"([^\"]*)\"|'([^']*)'|([^\\s>]+))", RegexOptions.IgnoreCase);
			if (!m.Success) return null;
			return WebUtility.HtmlDecode(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value);
		}

		private static bool ReadForm(Page page, string id, out Uri action, out Dictionary<string, string> inputs)
		{
			action = null;
			inputs = new Dictionary<string, string>();
			foreach (Match form in Regex.Matches(page.Body, "(<form\\b[^>]*>)(.*?)</form>", RegexOptions.IgnoreCase | RegexOptions.Singleline))
			{
				if (id != null && Attribute(form.Groups[1].Value, "id") != id) continue;
				string target = Attribute(form.Groups[1].Value, "action");
				if (target == null) continue;
				action = new Uri(page.Address, target);
				foreach (Match input in Regex.Matches(form.Groups[2].Value, "<input\\b[^>]*>", RegexOptions.IgnoreCase))
				{
					string name = Attribute(input.Value, "name");
					if (name != null) inputs[name] = Attribute(input.Value, "value") ?? "";
				}
				return true;
			}
			return false;
		}

		// Busca el identificador de sesión en una página o en una dirección de redirección.
		internal static string FindToken(string text)
		{
			if (string.IsNullOrEmpty(text)) return null;
			List<string> found = Regex.Matches(text, "ATTRIBUTE_UUID(?:=|[\"']?\\s*[:=]\\s*[\"']?|[\"'][^<>]{0,40}?value\\s*=\\s*[\"'])([A-Za-z0-9_\\-]{6,})", RegexOptions.IgnoreCase)
				.Cast<Match>().Select(m => m.Groups[1].Value).ToList();
			return found.FirstOrDefault(v => v.Length >= 16) ?? found.FirstOrDefault();
		}

		private static string DiagnosticPath { get { return FilePath("portal_diagnostico.txt"); } }

		// Guarda la respuesta del portal para poder corregir la aplicación. Nunca incluye la contraseña.
		private static void Diagnose(string reason, List<Page> trail, string password)
		{
			try
			{
				StringBuilder b = new StringBuilder();
				b.AppendLine("NetMonitor " + Product.Version + " - " + DateTime.Now + " - " + reason);
				foreach (Page p in trail)
				{
					b.AppendLine().AppendLine("--- " + p.Status + " " + p.Address);
					if (p.Location != null) b.AppendLine("Location: " + p.Location);
					b.AppendLine(p.Body.Length > 20000 ? p.Body.Substring(0, 20000) : p.Body);
				}
				string text = b.ToString();
				if (!string.IsNullOrEmpty(password))
				{
					foreach (string secret in new[] { password, Uri.EscapeDataString(password), WebUtility.HtmlEncode(password), WebUtility.UrlEncode(password) }.Distinct()) text = text.Replace(secret, "********");
				}
				Directory.CreateDirectory(FilePath(""));
				File.WriteAllText(DiagnosticPath, text);
			}
			catch (Exception) { }
		}

		// Devuelve null si todo fue bien, o un aviso si hay conexión pero faltan datos para desconectar.
		public static async Task<string> Login(string username, string password)
		{
			if (await Probe(Config.DetectUrl, 4000)) throw new InvalidOperationException("Ya hay conexión a Internet. No se envió la contraseña.");
			CookieContainer cookies = new CookieContainer();
			Page page;
			try { page = await Request(cookies, new Uri(Config.CaptiveUrl), null, true); }
			catch (WebException) { page = await Request(cookies, new Uri(Config.PortalUrl), null, true); }

			Uri action;
			Dictionary<string, string> inputs;
			if (!ReadForm(page, "formulario", out action, out inputs))
			{
				if (!ReadForm(page, null, out action, out inputs) || !IsPortal(action))
				{
					page = await Request(cookies, new Uri(Config.PortalUrl), null, true);
				}
				else
				{
					page = await Request(cookies, action, inputs, false);
				}
				if (!ReadForm(page, "formulario", out action, out inputs))
				{
					Diagnose("no apareció el formulario", new List<Page> { page }, password);
					throw new InvalidOperationException("No apareció el formulario de acceso. Use «Portal web».");
				}
			}
			if (!IsPortal(action)) throw new InvalidOperationException("El formulario apunta fuera del portal. No se envió la contraseña.");
			inputs["username"] = username;
			inputs["password"] = password;
			List<Page> trail = await Submit(cookies, action, inputs);
			string all = string.Join("\n", trail.Select(p => p.Address + "\n" + p.Location + "\n" + p.Body));
			string token = FindToken(all);
			if (token == null)
			{
				// La prueba definitiva es si ahora hay Internet.
				bool online = false;
				for (int i = 0; i < 3 && !online; i++)
				{
					if (i > 0) await Task.Delay(1500);
					online = await Probe(Config.DetectUrl, 4000);
				}
				Diagnose(online ? "conectado sin ATTRIBUTE_UUID" : "acceso rechazado", trail, password);
				if (!online)
				{
					Match alert = Regex.Match(trail.Last().Body, "alert\\(\\s*[\"']([^\"']{8,200})[\"']");
					throw new InvalidOperationException(alert.Success ? WebUtility.HtmlDecode(alert.Groups[1].Value) : "El portal no aceptó el acceso. Revise usuario, contraseña y saldo.");
				}
			}
			Func<string, string> get = k => inputs.ContainsKey(k) ? inputs[k] : "";
			Match logger = Regex.Match(all, "loggerId=([^&\"'\\s<>]+@[^&\"'\\s<>]+)");
			string loggerId = logger.Success ? Uri.UnescapeDataString(logger.Groups[1].Value.Replace('+', ' ')) : get("loggerId").Length > 0 ? get("loggerId") + " " + username : "";
			Dictionary<string, string> data = new Dictionary<string, string>
			{
				{ "CSRFHW", get("CSRFHW") }, { "username", username }, { "ATTRIBUTE_UUID", token ?? "" }, { "wlanuserip", get("wlanuserip") }
			};
			if (loggerId.Length > 0) data["loggerId"] = loggerId;
			foreach (string extra in new[] { "ssid", "wlanacname", "wlanmac", "domain" })
			{
				if (get(extra).Length > 0) data[extra] = get(extra);
			}
			Store("sesion.cfg", new PortalSession { Username = username, Data = data, LogoutUrl = new Uri(new Uri(Config.PortalUrl), "LogoutServlet?" + Query(data)).AbsoluteUri });
			Config.Username = username;
			SaveConfig();
			return token != null ? null : "Conectado, pero el portal no entregó el identificador de sesión. Se guardó Data\\portal_diagnostico.txt para revisarlo.";
		}

		private static bool Confirms(Page page)
		{
			return page.Body.IndexOf("SUCCESS", StringComparison.OrdinalIgnoreCase) >= 0;
		}

		public static async Task Logout()
		{
			PortalSession session = Session;
			if (session == null) throw new InvalidOperationException("No hay una sesión guardada.");
			Uri url = new Uri(session.LogoutUrl);
			if (!IsPortal(url)) throw new InvalidOperationException("El enlace guardado no pertenece al portal.");
			List<Page> trail = new List<Page>();
			bool done = false;
			if (session.Data != null)
			{
				Dictionary<string, string> post = new Dictionary<string, string>(session.Data);
				post["remove"] = "1";
				try
				{
					trail.AddRange(await Submit(new CookieContainer(), new Uri(new Uri(Config.PortalUrl), "LogoutServlet"), post));
					done = Confirms(trail.Last());
				}
				catch (WebException) { }
			}
			if (!done)
			{
				Page page = await Request(new CookieContainer(), url, null, true);
				trail.Add(page);
				done = Confirms(page);
			}
			bool hadToken = session.Data == null || !string.IsNullOrEmpty(session.Data.ContainsKey("ATTRIBUTE_UUID") ? session.Data["ATTRIBUTE_UUID"] : "");
			if (!done || !hadToken)
			{
				await Task.Delay(1500);
				done = !await Probe(Config.DetectUrl, 4000);
			}
			if (!done)
			{
				Diagnose("desconexión no confirmada", trail, null);
				throw new InvalidOperationException("El portal no confirmó la desconexión. Compruébelo en «Portal web».");
			}
			ForgetSession();
		}

		public static async Task<string> TimeLeft()
		{
			PortalSession session = Session;
			if (session == null || session.Data == null || !session.Data.ContainsKey("ATTRIBUTE_UUID") || session.Data["ATTRIBUTE_UUID"].Length == 0) return null;
			try
			{
				Dictionary<string, string> post = new Dictionary<string, string>(session.Data);
				post["op"] = "getLeftTime";
				Page page = await Request(new CookieContainer(), new Uri(new Uri(Config.PortalUrl), "EtecsaQueryServlet"), post, false);
				Match m = Regex.Match(page.Body, "^\\s*(\\d+:\\d\\d:\\d\\d)");
				return m.Success ? m.Groups[1].Value : null;
			}
			catch (Exception) { return null; }
		}
	}
}
