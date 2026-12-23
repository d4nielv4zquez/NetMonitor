using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace NetMonitor
{
	public class SeenHost
	{
		public string Ip { get; set; }
		public string Mac { get; set; }
		public string FirstSeen { get; set; }
		public bool Unread { get; set; }
	}

	// Recorre la red local y recuerda las IP y MAC vistas para avisar de las nuevas.
	internal static class NetworkWatcher
	{
		private static List<SeenHost> _hosts;
		private static bool _hadFile;
		private static bool _running;
		private static bool _quiet;

		private static string FilePath { get { return Path.Combine(modCommon.CurrentDirectory, "Data", "vistos.cfg"); } }

		public static List<SeenHost> Hosts
		{
			get
			{
				if (_hosts == null)
				{
					try
					{
						_hadFile = File.Exists(FilePath);
						if (_hadFile) _hosts = new JavaScriptSerializer().Deserialize<List<SeenHost>>(File.ReadAllText(FilePath));
					}
					catch (Exception) { }
					if (_hosts == null) _hosts = new List<SeenHost>();
				}
				return _hosts;
			}
		}

		// Vacía el registro. La próxima búsqueda lo vuelve a llenar sin avisar de cada equipo como nuevo.
		public static void Reset()
		{
			Hosts.Clear();
			_hadFile = false;
			_quiet = true;
			Save();
		}

		public static void Save()
		{
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
				File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(Hosts));
			}
			catch (IOException) { }
		}

		// Solo las redes /24 propias que contienen equipos de la lista: nunca redes públicas ajenas.
		private static List<IPAddress> Targets(HashSet<string> listed)
		{
			HashSet<string> prefixes = new HashSet<string>(listed.Select(Prefix).Where(p => p != null));
			List<IPAddress> result = new List<IPAddress>();
			HashSet<string> done = new HashSet<string>();
			foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
			{
				if (n.OperationalStatus != OperationalStatus.Up) continue;
				foreach (UnicastIPAddressInformation a in n.GetIPProperties().UnicastAddresses)
				{
					if (a.Address.AddressFamily != AddressFamily.InterNetwork) continue;
					string own = a.Address.ToString();
					string prefix = Prefix(own);
					if (prefix == null || !prefixes.Contains(prefix) || !done.Add(prefix)) continue;
					for (int i = 1; i < 255; i++)
					{
						if (prefix + i != own) result.Add(IPAddress.Parse(prefix + i));
					}
				}
			}
			return result;
		}

		// Este mismo equipo no se explora, pero también puede cambiar de IP.
		private static IEnumerable<SeenHost> Own(HashSet<string> prefixes)
		{
			foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
			{
				if (n.OperationalStatus != OperationalStatus.Up) continue;
				byte[] mac = n.GetPhysicalAddress().GetAddressBytes();
				if (mac.Length != 6) continue;
				foreach (UnicastIPAddressInformation a in n.GetIPProperties().UnicastAddresses)
				{
					string ip = a.Address.ToString();
					if (Prefix(ip) != null && prefixes.Contains(Prefix(ip))) yield return new SeenHost { Ip = ip, Mac = BitConverter.ToString(mac).Replace('-', ':') };
				}
			}
		}

		public static bool IsPrivate(string ip)
		{
			IPAddress a;
			if (!IPAddress.TryParse(ip, out a) || a.AddressFamily != AddressFamily.InterNetwork) return false;
			byte[] b = a.GetAddressBytes();
			return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
		}

		private static uint ToNumber(IPAddress a)
		{
			byte[] b = a.GetAddressBytes();
			return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
		}

		// Subredes de las tarjetas de red activas (sin conexiones PPP, que van hacia Internet).
		private static List<uint[]> _nets;
		private static DateTime _netsAt = DateTime.MinValue;

		private static List<uint[]> LocalSubnets()
		{
			List<uint[]> cached = _nets;
			if (cached != null && DateTime.UtcNow - _netsAt < TimeSpan.FromSeconds(30)) return cached;
			List<uint[]> nets = new List<uint[]>();
			foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
			{
				if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Ppp) continue;
				foreach (UnicastIPAddressInformation a in n.GetIPProperties().UnicastAddresses)
				{
					if (a.Address.AddressFamily != AddressFamily.InterNetwork || a.IPv4Mask == null) continue;
					uint mask = ToNumber(a.IPv4Mask);
					if (mask >= 0xFF000000u) nets.Add(new[] { ToNumber(a.Address) & mask, mask });
				}
			}
			_nets = nets;
			_netsAt = DateTime.UtcNow;
			return nets;
		}

		// En la LAN: rangos privados o locales, o cualquier otro que sea una subred de este equipo.
		public static bool IsLan(string ip, List<uint[]> nets = null)
		{
			IPAddress a;
			if (!IPAddress.TryParse(ip, out a) || a.AddressFamily != AddressFamily.InterNetwork) return false;
			byte[] b = a.GetAddressBytes();
			if (b[0] == 0 || b[0] == 127 || b[0] >= 224) return false;
			if (IsPrivate(ip) || (b[0] == 169 && b[1] == 254) || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)) return true;
			uint value = ToNumber(a);
			foreach (uint[] net in nets ?? LocalSubnets()) if ((value & net[1]) == net[0]) return true;
			return false;
		}

		private static string Prefix(string ip)
		{
			return IsLan(ip) ? ip.Substring(0, ip.LastIndexOf('.') + 1) : null;
		}

		private static SeenHost Probe(IPAddress address)
		{
			string mac = modCommon.GetMacAddress(address);
			if (mac.Length == 0)
			{
				try
				{
					using (Ping ping = new Ping())
					{
						if (ping.Send(address, 700).Status != IPStatus.Success) return null;
					}
				}
				catch (Exception) { return null; }
			}
			return new SeenHost { Ip = address.ToString(), Mac = mac };
		}

		public static bool Running { get { return _running; } }

		public static bool HasTargets(HashSet<string> listed) { return Targets(listed).Count > 0; }

		public static long IpKey(string ip)
		{
			IPAddress a;
			if (!IPAddress.TryParse(ip, out a) || a.AddressFamily != AddressFamily.InterNetwork) return long.MaxValue;
			byte[] b = a.GetAddressBytes();
			return ((long)b[0] << 24) | ((long)b[1] << 16) | ((long)b[2] << 8) | b[3];
		}

		// Rango sugerido: la primera red privada propia (x.x.x.1 - x.x.x.254).
		public static Tuple<string, string> DefaultRange()
		{
			foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
			{
				if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Ppp) continue;
				foreach (UnicastIPAddressInformation a in n.GetIPProperties().UnicastAddresses)
				{
					string prefix = a.Address.AddressFamily == AddressFamily.InterNetwork ? Prefix(a.Address.ToString()) : null;
					if (prefix != null) return Tuple.Create(prefix + "1", prefix + "254");
				}
			}
			return Tuple.Create("192.168.1.1", "192.168.1.254");
		}

		public const int MaxRange = 1024;

		// Busca equipos en un rango (solo redes privadas). Los hallazgos se añaden al registro sin avisar de nuevos.
		// progress(hechos, total) se llama desde otros hilos.
		public static async Task<List<SeenHost>> ScanRange(IPAddress from, IPAddress to, Action<int, int> progress)
		{
			if (_running) return null;
			long a = IpKey(from.ToString()), b = IpKey(to.ToString());
			if (b < a) { long t = a; a = b; b = t; }
			if (b - a + 1 > MaxRange) throw new ArgumentException("El rango es demasiado grande (máximo " + MaxRange + " direcciones).");
			List<IPAddress> targets = new List<IPAddress>();
			List<uint[]> nets = LocalSubnets();
			for (long v = a; v <= b; v++)
			{
				IPAddress ip = new IPAddress(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v });
				if (!IsLan(ip.ToString(), nets)) throw new ArgumentException("Solo se puede explorar su red local (LAN), no direcciones de Internet.");
				targets.Add(ip);
			}
			_running = true;
			try
			{
				int done = 0;
				List<SeenHost> found = await Task.Run(() =>
				{
					List<SeenHost> list = new List<SeenHost>();
					int next = -1;
					Thread[] workers = Enumerable.Range(0, 32).Select(w => new Thread(() =>
					{
						int i;
						while ((i = Interlocked.Increment(ref next)) < targets.Count)
						{
							SeenHost h = Probe(targets[i]);
							if (h != null) lock (list) list.Add(h);
							int d = Interlocked.Increment(ref done);
							if (progress != null) progress(d, targets.Count);
						}
					}) { IsBackground = true }).ToArray();
					foreach (Thread t in workers) t.Start();
					foreach (Thread t in workers) t.Join();
					return list;
				});
				foreach (SeenHost h in found.OrderBy(h => IpKey(h.Ip)))
				{
					SeenHost same = Hosts.FirstOrDefault(k => k.Ip == h.Ip && (k.Mac == h.Mac || h.Mac.Length == 0 || string.IsNullOrEmpty(k.Mac)));
					if (same != null)
					{
						if (h.Mac.Length > 0) same.Mac = h.Mac;
						continue;
					}
					h.FirstSeen = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
					h.Unread = false;
					Hosts.Add(h);
				}
				_hadFile = true;
				Save();
				return found;
			}
			finally { _running = false; }
		}

		// Devuelve las novedades. first indica el primer registro de la red.
		public static async Task<Tuple<List<SeenHost>, bool, List<SeenHost>>> Scan(HashSet<string> listed)
		{
			List<SeenHost> fresh = new List<SeenHost>();
			List<SeenHost> everyone = new List<SeenHost>();
			if (_running) return Tuple.Create(fresh, false, everyone);
			_running = true;
			try
			{
				List<IPAddress> targets = Targets(listed);
				if (targets.Count == 0) return Tuple.Create(fresh, false, everyone);
				List<SeenHost> found = await Task.Run(() =>
				{
					List<SeenHost> list = new List<SeenHost>();
					int next = -1;
					Thread[] workers = Enumerable.Range(0, 32).Select(w => new Thread(() =>
					{
						int i;
						while ((i = Interlocked.Increment(ref next)) < targets.Count)
						{
							SeenHost h = Probe(targets[i]);
							if (h != null) lock (list) list.Add(h);
						}
					}) { IsBackground = true }).ToArray();
					foreach (Thread t in workers) t.Start();
					foreach (Thread t in workers) t.Join();
					return list;
				});
				bool first = Hosts.Count == 0 && !_hadFile;
				bool quiet = first && _quiet;
				foreach (SeenHost h in found.OrderBy(h => IPAddress.Parse(h.Ip).GetAddressBytes()[3]))
				{
					bool ipKnown = Hosts.Any(k => k.Ip == h.Ip);
					bool macKnown = h.Mac.Length > 0 && Hosts.Any(k => k.Mac == h.Mac);
					SeenHost same = Hosts.FirstOrDefault(k => k.Ip == h.Ip && (k.Mac == h.Mac || h.Mac.Length == 0 || string.IsNullOrEmpty(k.Mac)));
					if (same != null)
					{
						if (h.Mac.Length > 0) same.Mac = h.Mac;
						continue;
					}
					h.FirstSeen = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
					// Nuevo: IP o MAC sin registrar y que no esté ya en la lista.
					h.Unread = !quiet && !listed.Contains(h.Ip) && (!ipKnown || !macKnown);
					Hosts.Add(h);
					if (h.Unread) fresh.Add(h);
				}
				_hadFile = true;
				if (quiet) _quiet = false;
				Save();
				everyone.AddRange(found);
				everyone.AddRange(Own(new HashSet<string>(targets.Select(t => Prefix(t.ToString())))));
				return Tuple.Create(fresh, first, everyone);
			}
			finally { _running = false; }
		}
	}

	// Equipos detectados en la red: lista, rescaneo y búsqueda en un rango, todo en una sola ventana.
	internal class frmNewDevices : Form
	{
		private readonly ListView _list;
		private readonly Label _status;
		private readonly Panel _barFill;
		private readonly IconButton _rescan, _range, _add, _clear;
		private readonly TextBox _from, _to;
		private bool _busy;

		private TextBox Box(int x, int y, int w, string text)
		{
			TextBox t = new TextBox { BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Card, ForeColor = Theme.Text, Text = text, Bounds = new Rectangle(Theme.S(x), Theme.S(y), Theme.S(w), Theme.S(24)) };
			return t;
		}

		public frmNewDevices()
		{
			Text = "Equipos detectados en la red";
			StartPosition = FormStartPosition.CenterScreen;
			AutoScaleMode = AutoScaleMode.None;
			BackColor = Theme.Bar;
			ForeColor = Theme.Text;
			Font = new Font("Segoe UI", 9f * Theme.UiScale);
			ClientSize = new Size(Theme.S(560), Theme.S(440));
			MinimumSize = new Size(Theme.S(560), Theme.S(380));
			KeyPreview = true;
			KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape && !_busy) Close(); };

			Panel top = new Panel { Dock = DockStyle.Top, Height = Theme.S(92) };
			_rescan = new IconButton { Glyph = Glyph.Radar, Text = "Rescanear", Filled = true, Bounds = new Rectangle(Theme.S(10), Theme.S(10), Theme.S(130), Theme.S(30)) };
			_status = new Label { ForeColor = Theme.Muted, Bounds = new Rectangle(Theme.S(150), Theme.S(10), Theme.S(400), Theme.S(30)), TextAlign = ContentAlignment.MiddleLeft, Text = "Busca de nuevo en las redes de sus equipos." };
			Tuple<string, string> range = NetworkWatcher.DefaultRange();
			Label l1 = new Label { Text = "Rango", ForeColor = Theme.Text, Bounds = new Rectangle(Theme.S(10), Theme.S(52), Theme.S(48), Theme.S(24)), TextAlign = ContentAlignment.MiddleLeft };
			_from = Box(60, 52, 120, range.Item1);
			Label l2 = new Label { Text = "—", ForeColor = Theme.Muted, Bounds = new Rectangle(Theme.S(184), Theme.S(52), Theme.S(18), Theme.S(24)), TextAlign = ContentAlignment.MiddleCenter };
			_to = Box(206, 52, 120, range.Item2);
			_range = new IconButton { Glyph = Glyph.Search, Text = "Buscar en el rango", Bounds = new Rectangle(Theme.S(338), Theme.S(49), Theme.S(170), Theme.S(30)) };
			Panel track = new Panel { BackColor = Theme.Card, Bounds = new Rectangle(0, Theme.S(86), Theme.S(560), Theme.S(4)), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
			_barFill = new Panel { BackColor = Theme.Accent, Bounds = new Rectangle(0, 0, 0, Theme.S(4)) };
			track.Controls.Add(_barFill);
			top.Controls.AddRange(new Control[] { _rescan, _status, l1, _from, l2, _to, _range, track });

			_list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BackColor = Theme.Back, ForeColor = Theme.Text, BorderStyle = BorderStyle.None };
			_list.Columns.Add("IP", Theme.S(125));
			_list.Columns.Add("MAC", Theme.S(150));
			_list.Columns.Add("Detectado", Theme.S(130));
			_list.Columns.Add("Estado", Theme.S(110));
			Reload(true);

			Action add = () =>
			{
				if (_list.SelectedItems.Count == 0) return;
				SeenHost h = (SeenHost)_list.SelectedItems[0].Tag;
				new frmManager(new Host { HostName = "Nuevo " + h.Ip, IP = h.Ip, MAC = h.Mac, Port = "80", Interval = 3 }).ShowDialog(this);
				frmMain.frm.UpdateAndSave();
				Reload(false);
			};
			_list.DoubleClick += (s, e) => add();
			Panel bottom = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(44) };
			_add = new IconButton { Glyph = Glyph.Radar, Text = "Añadir al monitor", Filled = true, Bounds = new Rectangle(Theme.S(10), Theme.S(7), Theme.S(160), Theme.S(30)) };
			_add.Click += (s, e) => add();
			_clear = new IconButton { Glyph = Glyph.Trash, Text = "Limpiar listado", Bounds = new Rectangle(Theme.S(178), Theme.S(7), Theme.S(150), Theme.S(30)) };
			_clear.Click += (s, e) =>
			{
				if (_busy || _list.Items.Count == 0) return;
				if (new frmMessage("¿Vaciar el listado de equipos detectados?\n\nSus dispositivos monitorizados no se tocan. La próxima búsqueda volverá a registrar lo que haya en la red sin avisar de cada equipo como nuevo.", frmMessage.TypeMessage.YesNo).ShowDialog() != DialogResult.OK) return;
				NetworkWatcher.Reset();
				_list.Items.Clear();
				SetStatus("Listado vaciado.", Theme.Muted);
			};
			bottom.Controls.Add(_add);
			bottom.Controls.Add(_clear);
			_rescan.Click += (s, e) => DoRescan();
			_range.Click += (s, e) => DoRange();
			Controls.Add(_list);
			Controls.Add(bottom);
			Controls.Add(top);
		}

		private void SetStatus(string text, Color color)
		{
			_status.Text = text;
			_status.ForeColor = color;
		}

		private void SetBusy(bool busy)
		{
			_busy = busy;
			_rescan.Enabled = _range.Enabled = _clear.Enabled = !busy;
			if (!busy) _barFill.Width = 0;
		}

		private void SetProgress(int done, int total)
		{
			if (IsDisposed) return;
			try
			{
				BeginInvoke((Action)(() =>
				{
					if (IsDisposed) return;
					_barFill.Width = total == 0 ? 0 : _barFill.Parent.Width * done / total;
					SetStatus("Explorando… " + done + " de " + total, Theme.Muted);
				}));
			}
			catch (Exception) { }
		}

		// Llena la lista: primero lo nuevo y después por IP.
		private void Reload(bool markRead)
		{
			_list.BeginUpdate();
			_list.Items.Clear();
			HashSet<string> listed = frmMain.frm.ListedIps();
			foreach (SeenHost h in NetworkWatcher.Hosts.OrderByDescending(h => h.Unread).ThenBy(h => NetworkWatcher.IpKey(h.Ip)).ToList())
			{
				ListViewItem item = new ListViewItem(new[] { h.Ip, string.IsNullOrEmpty(h.Mac) ? "—" : h.Mac, h.FirstSeen, listed.Contains(h.Ip) ? "En la lista" : h.Unread ? "NUEVO" : "Visto" }) { Tag = h };
				if (h.Unread) item.ForeColor = Theme.Warning;
				_list.Items.Add(item);
				if (markRead) h.Unread = false;
			}
			_list.EndUpdate();
			if (markRead) NetworkWatcher.Save();
		}

		private async void DoRescan()
		{
			if (_busy) return;
			if (NetworkWatcher.Running) { SetStatus("Ya hay una búsqueda en curso.", Theme.Warning); return; }
			if (!NetworkWatcher.HasTargets(frmMain.frm.ListedIps()))
			{
				SetStatus("Aún no hay redes conocidas: use «Buscar en el rango».", Theme.Warning);
				return;
			}
			SetBusy(true);
			SetStatus("Rescaneando la red…", Theme.Muted);
			_barFill.Width = _barFill.Parent.Width / 3;
			try
			{
				await frmMain.frm.RescanAsync();
				if (IsDisposed) return;
				Reload(false);
				SetStatus("Listo · " + _list.Items.Count + " equipos en el registro.", Theme.Online);
			}
			catch (Exception ex) { if (!IsDisposed) SetStatus("No se pudo explorar: " + ex.Message, Theme.Offline); }
			finally { if (!IsDisposed) SetBusy(false); }
		}

		private async void DoRange()
		{
			if (_busy) return;
			IPAddress a, b;
			if (!IPAddress.TryParse(_from.Text.Trim(), out a) || !IPAddress.TryParse(_to.Text.Trim(), out b) || a.AddressFamily != AddressFamily.InterNetwork || b.AddressFamily != AddressFamily.InterNetwork)
			{
				SetStatus("Escriba direcciones IP válidas en el rango.", Theme.Warning);
				return;
			}
			SetBusy(true);
			SetStatus("Explorando…", Theme.Muted);
			try
			{
				List<SeenHost> found = await NetworkWatcher.ScanRange(a, b, SetProgress);
				if (IsDisposed) return;
				if (found == null) { SetStatus("Ya hay una búsqueda en curso.", Theme.Warning); return; }
				Reload(false);
				SetStatus("Rango explorado · respondieron " + found.Count + " equipos.", found.Count > 0 ? Theme.Online : Theme.Muted);
			}
			catch (ArgumentException ex) { if (!IsDisposed) SetStatus(ex.Message, Theme.Warning); }
			catch (Exception ex) { if (!IsDisposed) SetStatus("No se pudo explorar: " + ex.Message, Theme.Offline); }
			finally { if (!IsDisposed) SetBusy(false); }
		}
	}
}
