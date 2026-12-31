using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace NetMonitor
{
	internal class WlanNetwork
	{
		public string Ssid;
		public int Signal;
		public bool Etecsa { get { return Ssid.IndexOf("ETECSA", StringComparison.OrdinalIgnoreCase) >= 0; } }
	}

	internal class WlanState
	{
		public string Error = "", ScanError = "", ScanInterface = "";
		public List<string> Interfaces = new List<string>();
		public bool Loaded, Linked;
		public string Interface = "", Ssid = "", Frequency = "", Tx = "", Rx = "";
		public int Signal;
		public List<WlanNetwork> Networks = new List<WlanNetwork>();
	}

	// Experimental: consulta el enlace inalámbrico de un router MikroTik cada pocos segundos.
	internal static class MikroTikMonitor
	{
		public static WlanState State = new WlanState();
		public static event Action Changed;
		private static MikroTikApi _api;
		private static bool _busy;
		private static DateTime _next = DateTime.MinValue, _scanAt = DateTime.MinValue;
		private static int _generation;
		private static bool _scanNow;

		// Enlazado, la búsqueda solo se hace si se pide: puede cortar el enlace unos segundos.
		public static bool ShowNetworks { get; private set; }

		public static void ToggleNetworks()
		{
			ShowNetworks = !ShowNetworks;
			if (ShowNetworks) { _scanNow = true; _next = DateTime.MinValue; }
			if (Changed != null) Changed();
		}

		public static string Protect(string password)
		{
			if (string.IsNullOrEmpty(password)) return "";
			return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes("NetMonitor.MikroTik"), DataProtectionScope.CurrentUser));
		}

		private static string Unprotect(string secret)
		{
			if (string.IsNullOrEmpty(secret)) return "";
			try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(secret), Encoding.UTF8.GetBytes("NetMonitor.MikroTik"), DataProtectionScope.CurrentUser)); }
			catch (Exception) { return ""; }
		}

		// Cambiaron los ajustes: se cierra la sesión y se empieza de nuevo.
		public static void Reset()
		{
			_generation++;
			State = new WlanState();
			_next = _scanAt = DateTime.MinValue;
			MikroTikApi old = _api;
			_api = null;
			if (old != null && !_busy) old.Dispose();
			if (Changed != null) Changed();
		}

		// Se llama a menudo desde la interfaz; solo actúa cuando toca.
		public static async Task Poll()
		{
			AppSettings a = AppSettings.Current;
			if (!a.MikroTikEnabled || _busy || DateTime.UtcNow < _next) return;
			_busy = true;
			int generation = _generation;
			string host = (a.MikroTikHost ?? "").Trim(), user = a.MikroTikUser ?? "", password = Unprotect(a.MikroTikSecret), wanted = (a.MikroTikInterface ?? "").Trim(), pinned = a.MikroTikCertificate ?? "";
			int port = a.MikroTikPort;
			WlanState previous = State;
			WlanState state = new WlanState { Loaded = true, Networks = previous.Networks, ScanError = previous.ScanError, Interfaces = previous.Interfaces };
			try
			{
				if (!NetworkWatcher.IsLan(host)) throw new InvalidOperationException("Escriba la IP local del router en Configuración.");
				if (user.Length == 0) throw new InvalidOperationException("Falta el usuario del router en Configuración.");
				await Task.Run(() =>
				{
					if (_api == null || !_api.Connected)
					{
						_api = new MikroTikApi();
						_api.Connect(host, port, user, password, ref pinned);
					}
					Query(_api, wanted, state);
				});
				if (pinned.Length > 0 && a.MikroTikCertificate != pinned) { a.MikroTikCertificate = pinned; AppSettings.Save(); }
				_next = DateTime.UtcNow.AddSeconds(5);
			}
			catch (Exception ex)
			{
				Exception cause = ex is AggregateException ? ex.GetBaseException() : ex;
				state.Error = cause.Message;
				if (_api != null) _api.Dispose();
				_api = null;
				_next = DateTime.UtcNow.AddSeconds(20);
			}
			_busy = false;
			if (generation != _generation) { _next = DateTime.MinValue; return; }
			State = state;
			if (Changed != null) Changed();
		}

		private static string Get(Dictionary<string, string> row, params string[] keys)
		{
			foreach (string k in keys)
			{
				string v;
				if (row.TryGetValue(k, out v) && v.Length > 0) return v;
			}
			return "";
		}

		// "-62dBm@6Mbps" o "-62" → -62
		private static int Dbm(string text)
		{
			string digits = new string(text.SkipWhile(c => c != '-' && !char.IsDigit(c)).TakeWhile(c => c == '-' || char.IsDigit(c)).ToArray());
			int value;
			return int.TryParse(digits, out value) ? value : 0;
		}

		// Cada versión de RouterOS nombra de una forma la interfaz sobre la que actuar: se prueban todas.
		private static List<Dictionary<string, string>> RunOn(MikroTikApi api, string command, Dictionary<string, string> iface, params string[] extra)
		{
			string name = Get(iface, "name");
			InvalidOperationException last = null;
			foreach (string target in new[] { "=.id=" + Get(iface, ".id"), "=numbers=" + name, "=number=" + name, "=interface=" + name })
			{
				try
				{
					List<string> words = new List<string> { command, target };
					words.AddRange(extra);
					return api.Talk(words.ToArray());
				}
				catch (InvalidOperationException ex)
				{
					if (ex.Message.IndexOf("unknown parameter", StringComparison.OrdinalIgnoreCase) < 0) throw;
					last = ex;
				}
			}
			throw last;
		}

		private static void Query(MikroTikApi api, string wanted, WlanState state)
		{
			// Paquete «wifi» (RouterOS 7), «wifiwave2» o el clásico «wireless».
			string menu = null;
			List<Dictionary<string, string>> interfaces = new List<Dictionary<string, string>>();
			foreach (string candidate in new[] { "/interface/wifi", "/interface/wifiwave2", "/interface/wireless" })
			{
				try { interfaces = api.Talk(candidate + "/print"); }
				catch (InvalidOperationException) { continue; }
				if (interfaces.Count > 0) { menu = candidate; break; }
			}
			if (menu == null) throw new InvalidOperationException("El router no tiene interfaces inalámbricas.");
			state.Interfaces = interfaces.Select(i => Get(i, "name")).Where(n => n.Length > 0).ToList();
			List<Dictionary<string, string>> links = api.Talk(menu + "/registration-table/print");
			Func<Dictionary<string, string>, bool> station = i => Get(i, "mode", "configuration.mode").StartsWith("station");
			Dictionary<string, string> chosen = interfaces.FirstOrDefault(i => Get(i, "name") == wanted);
			if (chosen == null && wanted.Length > 0) throw new InvalidOperationException("No existe la interfaz «" + wanted + "». Elija otra en Configuración.");
			// Automática: la estación enlazada; si no, la primera estación; si no, la primera.
			if (chosen == null) chosen = interfaces.FirstOrDefault(i => station(i) && links.Any(l => Get(l, "interface") == Get(i, "name")))
				?? interfaces.FirstOrDefault(station) ?? interfaces[0];
			state.Interface = Get(chosen, "name");
			// Las interfaces virtuales no pueden buscar redes: se usa la física de la que dependen.
			string master = Get(chosen, "master-interface");
			Dictionary<string, string> radio = interfaces.FirstOrDefault(i => Get(i, "name") == master) ?? chosen;
			state.ScanInterface = Get(radio, "name");
			Dictionary<string, string> link = station(chosen) ? links.FirstOrDefault(r => Get(r, "interface") == state.Interface) : null;
			if (link != null)
			{
				state.Linked = true;
				state.Signal = Dbm(Get(link, "signal-strength", "signal"));
				state.Ssid = Get(link, "ssid");
				state.Tx = Get(link, "tx-rate");
				state.Rx = Get(link, "rx-rate");
				try
				{
					Dictionary<string, string> monitor = RunOn(api, menu + "/monitor", chosen, "=once=").FirstOrDefault();
					if (monitor != null)
					{
						if (state.Ssid.Length == 0) state.Ssid = Get(monitor, "ssid");
						state.Frequency = Get(monitor, "frequency", "channel");
						if (state.Tx.Length == 0) state.Tx = Get(monitor, "tx-rate");
						if (state.Rx.Length == 0) state.Rx = Get(monitor, "rx-rate");
					}
				}
				catch (InvalidOperationException) { }
				if (state.Ssid.Length == 0) state.Ssid = Get(chosen, "ssid", "configuration.ssid");
				if (!_scanNow) return;
			}
			else if (!_scanNow && DateTime.UtcNow - _scanAt < TimeSpan.FromSeconds(30)) return;
			_scanNow = false;
			_scanAt = DateTime.UtcNow;
			try
			{
				List<Dictionary<string, string>> found;
				try
				{
					// «background» evita cortar el enlace donde el equipo lo admite.
					found = state.Linked ? RunOn(api, menu + "/scan", radio, "=duration=5", "=background=yes") : RunOn(api, menu + "/scan", radio, "=duration=5");
				}
				catch (InvalidOperationException) when (state.Linked)
				{
					found = RunOn(api, menu + "/scan", radio, "=duration=5");
				}
				state.Networks = found
					.Select(r => new WlanNetwork { Ssid = Get(r, "ssid"), Signal = Dbm(Get(r, "signal-strength", "signal", "sig")) })
					.Where(n => !string.IsNullOrEmpty(n.Ssid) && n.Signal < 0)
					.GroupBy(n => n.Ssid).Select(g => g.OrderByDescending(n => n.Signal).First())
					.OrderByDescending(n => n.Etecsa).ThenByDescending(n => n.Signal).ToList();
				state.ScanError = "";
			}
			catch (InvalidOperationException ex)
			{
				state.ScanError = ex.Message;
			}
		}
	}
}
