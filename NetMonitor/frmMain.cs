using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NetMonitor
{
	public partial class frmMain : GlassWindow
	{
		private const int CardMinWidth = 235;
		private const int WideColumn = 360;
		private const int ExtraColumn = 225;
		private const int HotKeyId = 0x4E4D;

		public static frmMain frm;
		public static bool FirstLaunch;
		public static int BufferSize = 32;
		public static int TTL = 64;
		public static int Timeout = 2000;
		public static bool MinimizeWhenClose { get; set; }
		public static bool LaunchWindowsStart { get; set; }
		public static string CurrentSection { get; set; } = "Device";
		public static string Key { get; set; } = "F8";
		public static bool ShowInLeft { get; set; }
		public static double OpacityForm { get; set; } = 1.0;
		public static bool CustomSound { get; set; }
		public static string CustomSoundPatch { get; set; } = "";
		public static bool ShowTopPanel { get; set; } = true;

		public RegistrySettings settings;
		public Panel TopPanel;
		public Panel PanelBottom;
		public Panel DeviceContainer;
		public Label ProfileSelected;
		public NmContextMenuStrip BoxMenu;
		public NmContextMenuStrip MainMenu;
		public DeviceBox menuBOX { get; set; }

		private InternetMonitor _internet;
		private readonly Timer _eventTimer = new Timer { Interval = 1500 };
		private readonly List<string> _down = new List<string>(), _up = new List<string>();
		private readonly Timer _animation = new Timer { Interval = 15 };
		private readonly Timer _bannerTimer = new Timer { Interval = 15 };
		private readonly Timer _scanTimer = new Timer { Interval = 4000 };
		private readonly Timer _saveTimer = new Timer { Interval = 3000 };
		private readonly Timer _pulse = new Timer { Interval = 60 };
		private string _bannerText = "", _traffic = "";
		private Color _bannerColor;
		private float _bannerHeight;
		private int _bannerTarget, _bannerLife;
		private NotifyIcon _tray;
		private Font _menuBold;
		private NmContextMenuStrip _trayMenu;
		
		private readonly Timer _trafficTimer = new Timer();
		private readonly Timer _publicTimer = new Timer { Interval = 3000 };

		// Velocidades: valores que se interpolan y gráfica de las últimas muestras.
		private const int TrafficPoints = 48;
		private readonly float[] _downHist = new float[TrafficPoints], _upHist = new float[TrafficPoints];
		private float _downPrev, _upPrev, _downNow, _upNow, _trafficT = 1f, _downMax = 16000, _upMax = 16000;
		private readonly Timer _trafficAnim = new Timer { Interval = 16 };
		private long _lastSent = -1;
		private long _lastReceived = -1;
		private int _filter; // 0 todos, 1 en línea, 2 fuera de línea
		private bool _loading;
		private bool _exiting;
		private DateTime _lastScan = DateTime.MinValue;
		private ToolStripMenuItem _exploreItem, _onlineAlertItem, _offlineAlertItem, _portsItem, _messageItem, _titleItem, _newItem, _macItem;

		public frmMain()
		{
			frm = this;
			settings = new RegistrySettings();
			settings.CargarSettings();
			int view = settings.ReadInt("View", settings.ReadBool("Compact", false) ? 1 : 0);
			DeviceBox.Compact = view == 1;
			DeviceBox.Tiles = view >= 2;
			DeviceBox.Mini = view == 3;
			_sort = Math.Max(0, Math.Min(SortNames.Length - 1, settings.ReadInt("Sort", 0)));
			BuildInterface();
			BuildMenus();
			try { Directory.CreateDirectory(Path.Combine(modCommon.CurrentDirectory, "Data", "Images")); }
			catch (Exception ex) { ErrorLog.Write("No se pudo crear Data\\Images", ex); }
		}

		// ---------- Interfaz ----------

		private void BuildInterface()
		{
			Text = Product.Name;
			StartPosition = FormStartPosition.Manual;
			// Sin botón en la barra de tareas: vive en la bandeja del sistema.
			ShowInTaskbar = false;
			Resizable = true;
			BackColor = Theme.Back;
			Font = new Font("Segoe UI", 9f);
			MinimumSize = new Size(Theme.S(WideColumn), Theme.S(320));
			Icon = Product.AppIcon;

			// Estos controles no se muestran: guardan la lista y textos que usan otras ventanas.
			TopPanel = new Panel();
			PanelBottom = new Panel();
			ProfileSelected = new Label();
			ProfileSelected.TextChanged += (s, e) => RequestRender();
			DeviceContainer = new SmoothPanel();

			_internet = new InternetMonitor();
			_internet.Changed += RequestRender;
			_internet.InternetChanged += online =>
			{
				if (online && AppSettings.Current.ShowPublicIp) PublicInfo.Refresh();
				if (online ? AppSettings.Current.NotifyInternetUp : AppSettings.Current.NotifyInternetDown) Alert(online ? "Internet conectado" : _internet.ClosedByUser ? "Sesión de Internet cerrada" : "Se perdió la conexión a Internet", online ? Theme.Online : Theme.Offline);
			};
			_internet.Reminder += text => Alert(text, Theme.Warning);
			PublicInfo.Changed += RequestRender;
			_publicTimer.Tick += (s, e) =>
			{
				if (_internet.Status == InternetMonitor.State.Online && AppSettings.Current.ShowPublicIp && PublicInfo.Due) PublicInfo.Refresh();
			};
			_publicTimer.Start();
			_internet.PortalAvailable += () => Alert(AppSettings.Current.IsAlt ? "Login disponible: ya puede acceder" : "Portal ETECSA disponible: ya puede conectarse", Theme.Accent);
			_internet.AutoMessage += (text, ok) => Alert(text, ok ? Theme.Online : Theme.Offline);

			_trafficTimer.Interval = 1000;
			_trafficTimer.Tick += TrafficTick;
			_trafficAnim.Tick += (s, e) =>
			{
				_trafficT = Math.Min(1f, _trafficT + 0.055f);
				if (_trafficT >= 1f) _trafficAnim.Stop();
				if (Visible) RequestRender();
			};
			_animation.Tick += AnimationTick;
			_bannerTimer.Tick += BannerTick;
			_scanTimer.Tick += async (s, e) => await ScanNetwork(false);
			_eventTimer.Tick += FlushEvents;
			_saveTimer.Tick += (s, e) => { _saveTimer.Stop(); SaveDevices(); };
			// El pulso del icono de Internet solo se redibuja mientras hace falta.
			_pulse.Tick += (s, e) =>
			{
				if (Visible && (_internet.Verifying || _internet.Status == InternetMonitor.State.Online && (DateTime.UtcNow - _internet.ChangedAt).TotalSeconds < 4.2)) RequestRender();
			};
		}

		protected override CreateParams CreateParams
		{
			get
			{
				CreateParams p = base.CreateParams;
				// Ventana de herramientas: tampoco aparece en Alt+Tab.
				p.ExStyle |= 0x80;
				return p;
			}
		}

		private void BuildMenus()
		{
			MainMenu = new NmContextMenuStrip();
			FillGeneralMenu(MainMenu);
			_trayMenu = new NmContextMenuStrip();
			Add(_trayMenu, "Mostrar u ocultar", ToggleVisible);
			FillGeneralMenu(_trayMenu);
			_tray = new NotifyIcon { Text = Product.Name, Icon = Product.AppIcon, ContextMenuStrip = _trayMenu, Visible = true };
			_tray.MouseClick += (s, e) => { if (e.Button != MouseButtons.Left) return; if (Visible) Hide(); else ShowWindowNow(); };

			BoxMenu = new NmContextMenuStrip();
			_titleItem = Add(BoxMenu, "Herramientas", null);
			_titleItem.Enabled = false;
			Add(BoxMenu, "Información de ping", () => new frmDeviceInfo(menuBOX).Show());
			Add(BoxMenu, "Editar dispositivo", () => ShowManager(menuBOX));
			ToolStripMenuItem type = Add(BoxMenu, "Tipo de equipo", null);
			foreach (DeviceKind kind in Enum.GetValues(typeof(DeviceKind)))
			{
				DeviceKind selected = kind;
				ToolStripMenuItem item = new ToolStripMenuItem(DeviceKinds.Label(kind)) { Tag = kind };
				item.Click += (s, e) => { menuBOX.Kind = selected; menuBOX.Invalidate(); SaveDevices(); };
				type.DropDownItems.Add(item);
			}
			type.DropDownOpening += (s, e) =>
			{
				foreach (ToolStripMenuItem item in type.DropDownItems) item.Font = (DeviceKind)item.Tag == menuBOX.Kind ? (_menuBold ?? (_menuBold = new Font(BoxMenu.Font, FontStyle.Bold))) : BoxMenu.Font;
			};
			_portsItem = Add(BoxMenu, "Escanear puertos abiertos", () => new frmPortScan(menuBOX.IpName).Show());
			_exploreItem = Add(BoxMenu, "Abrir", () => menuBOX.Open());
			Add(BoxMenu, "Hacer ping por CMD", () => new frmConsole(menuBOX).Show());
			Add(BoxMenu, "Hacer ping constante por CMD", () => new frmConsole(menuBOX, true).Show());
			Add(BoxMenu, "Copiar IP", () => Clipboard.SetText(menuBOX.IpName));
			_onlineAlertItem = Add(BoxMenu, "Avisar cuando esté Online", () => menuBOX.AlertOnConnect = true);
			_offlineAlertItem = Add(BoxMenu, "Avisar cuando esté Offline", () => menuBOX.AlertOnDisconnect = true);
			Add(BoxMenu, "Clonar equipo", CloneDevice);
			_messageItem = Add(BoxMenu, "Enviar mensaje", () => new frmSendMessage(menuBOX).ShowDialog());
			_newItem = Add(BoxMenu, "Quitar etiqueta «Nuevo»", () => { menuBOX.IsNew = false; SaveDevices(); RequestRender(); });
			_macItem = Add(BoxMenu, "Aceptar la MAC que responde ahora", () => menuBOX.AcceptCurrentMac());
			Add(BoxMenu, "Eliminar dispositivo", DeleteDevice);
		}

		private void FillGeneralMenu(ContextMenuStrip menu)
		{
			Add(menu, "Configuración…", () => frmConfig.Display(0));
			Add(menu, "Añadir nuevo dispositivo", () => ShowManager());
			Add(menu, "Notificaciones…", () => frmConfig.Display(2));
			Add(menu, "Equipos detectados en la red", ShowDetected);
			Add(menu, "Buscar IP nuevas ahora", async () => await ScanNetwork(true));
			Add(menu, "Una columna", () => SetColumns(1));
			Add(menu, "Dos columnas", () => SetColumns(2));
			AddChoices(menu, "Vista de los equipos", ViewNames, () => ViewMode, SetView);
			AddChoices(menu, "Tamaño de la interfaz", ScaleNames, () => NearestScale(), i => SetUiScale(ScaleValues[i]));
			AddChoices(menu, "Ordenar por", SortNames, () => _sort, SetSort);
			AddChoices(menu, "Indicador de estado", AppSettings.StatusStyleNames, () => AppSettings.Current.StatusStyle, i => { AppSettings.Current.StatusStyle = i; AppSettings.Save(); RequestRender(); });
			AddMuteMenu(menu);
			ToolStripMenuItem onTop = Add(menu, "Siempre en primer plano", () => SetAlwaysOnTop(!AppSettings.Current.AlwaysOnTop));
			menu.Opening += (s, e) => onTop.Checked = AppSettings.Current.AlwaysOnTop;
			Add(menu, "Exportar lista a CSV…", ExportCsv);
			Add(menu, "Acerca de…", frmAboutBox.Display);
			Add(menu, "Cerrar", Exit);
		}

		// No molestar: silencia globos y sonidos durante un tiempo.
		private void AddMuteMenu(ContextMenuStrip menu)
		{
			ToolStripMenuItem parent = new ToolStripMenuItem("No molestar");
			Action<DateTime?> mute = until =>
			{
				AppSettings.Current.MuteUntil = until.HasValue ? until.Value.ToUniversalTime().ToString("o") : "";
				AppSettings.Save();
				UpdateTrayText(Boxes.ToList());
				Notify(until.HasValue ? "No molestar hasta las " + until.Value.ToLocalTime().ToString("HH:mm") : "Avisos activados de nuevo", Theme.Accent);
			};
			ToolStripMenuItem half = new ToolStripMenuItem("30 minutos"), hour = new ToolStripMenuItem("1 hora"), tomorrow = new ToolStripMenuItem("Hasta mañana a las 8:00"), off = new ToolStripMenuItem("Activar avisos");
			half.Click += (s, e) => mute(DateTime.Now.AddMinutes(30));
			hour.Click += (s, e) => mute(DateTime.Now.AddHours(1));
			tomorrow.Click += (s, e) => mute(DateTime.Today.AddDays(1).AddHours(8));
			off.Click += (s, e) => mute(null);
			parent.DropDownItems.AddRange(new ToolStripItem[] { half, hour, tomorrow, off });
			parent.DropDownOpening += (s, e) =>
			{
				bool on = AppSettings.Current.Muted;
				off.Enabled = on;
				parent.Text = on ? "No molestar (activo hasta las " + AppSettings.Current.MutedUntilUtc.Value.ToLocalTime().ToString("HH:mm") + ")" : "No molestar";
			};
			menu.Items.Add(parent);
		}

		private static string CsvCell(string value)
		{
			value = value ?? "";
			// Evita que Excel interprete el texto como fórmula.
			if (value.Length > 0 && "=+-@".IndexOf(value[0]) >= 0) value = "'" + value;
			return "\"" + value.Replace("\"", "\"\"") + "\"";
		}

		private void ExportCsv()
		{
			List<DeviceBox> boxes = Boxes.OrderBy(b => b.Orden).ToList();
			if (boxes.Count == 0) { Notify("No hay equipos que exportar", Theme.Warning); return; }
			using (SaveFileDialog dialog = new SaveFileDialog { Filter = "CSV (Excel)|*.csv", FileName = "equipos_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv", Title = "Exportar lista de equipos" })
			{
				if (dialog.ShowDialog(this) != DialogResult.OK) return;
				try
				{
					StringBuilder csv = new StringBuilder("Nombre;IP;Puerto;MAC;Tipo;Estado;Latencia\r\n");
					foreach (DeviceBox b in boxes)
						csv.AppendLine(string.Join(";", new[] { b.BoxName, b.IpName, b.isWeb ? b.Port : "", b.MAC, b.Kind.ToString(), b.Status == ConnectionStatus.Online ? "En línea" : "Sin conexión", b.Status == ConnectionStatus.Online ? b.Ping : "" }.Select(CsvCell)));
					File.WriteAllText(dialog.FileName, csv.ToString(), new UTF8Encoding(true));
					Notify("Lista exportada: " + boxes.Count + " equipos", Theme.Online);
				}
				catch (Exception ex)
				{
					modCommon.Show("No se pudo guardar el archivo: " + ex.Message);
				}
			}
		}

		// Submenú de opciones excluyentes con la actual marcada.
		private static void AddChoices(ContextMenuStrip menu, string text, string[] names, Func<int> current, Action<int> choose)
		{
			ToolStripMenuItem parent = new ToolStripMenuItem(text);
			for (int i = 0; i < names.Length; i++)
			{
				int index = i;
				ToolStripMenuItem item = new ToolStripMenuItem(names[i]);
				item.Click += (s, e) => choose(index);
				parent.DropDownItems.Add(item);
			}
			parent.DropDownOpening += (s, e) =>
			{
				for (int i = 0; i < parent.DropDownItems.Count; i++) ((ToolStripMenuItem)parent.DropDownItems[i]).Checked = i == current();
			};
			menu.Items.Add(parent);
		}

		private static ToolStripMenuItem Add(ContextMenuStrip menu, string text, Action action)
		{
			ToolStripMenuItem item = new ToolStripMenuItem(text);
			if (action != null) item.Click += (s, e) => action();
			menu.Items.Add(item);
			return item;
		}

		public static void ShowMenuInBox(DeviceBox box, int x, int y)
		{
			bool online = box.Status == ConnectionStatus.Online;
			frm.menuBOX = box;
			frm._titleItem.Text = box.BoxName;
			frm._exploreItem.Text = box.OpenLabel();
			frm._exploreItem.Visible = box.CanOpen();
			frm._portsItem.Visible = online;
			frm._onlineAlertItem.Visible = !online;
			frm._offlineAlertItem.Visible = online;
			frm._messageItem.Visible = false;
			if (online && !box.isWeb) frm.VerifySocket(box);
			frm._newItem.Visible = box.IsNew;
			frm._macItem.Visible = box.ForeignMac != null;
			frm.BoxMenu.Show(Cursor.Position);
		}

		private async void VerifySocket(DeviceBox box)
		{
			bool available = await Task.Run(() =>
			{
				try
				{
					HttpWebRequest request = (HttpWebRequest)WebRequest.Create("http://" + box.IpName + ":28082/onPing");
					request.Timeout = 500;
					request.Proxy = null;
					request.Method = "POST";
					request.ContentLength = 0;
					using (request.GetResponse()) return true;
				}
				catch (Exception)
				{
					return false;
				}
			});
			if (menuBOX == box) _messageItem.Visible = available;
		}

		// ---------- Dispositivos ----------

		private IEnumerable<DeviceBox> Boxes
		{
			get { return DeviceContainer.Controls.OfType<DeviceBox>(); }
		}

		public void LoadProfile(string section)
		{
			CurrentSection = section;
			_loading = true;
			bool purged = false;
			try
			{
				CleanBoxControls();
				string file = ProfilePath(section);
				if (!File.Exists(file)) file = ProfilePath("Device");
				string input = File.Exists(file) ? File.ReadAllText(file) : "";
				List<Device> list = null;
				if (input.Trim().Length > 0)
				{
					try
					{
						list = new JavaScriptSerializer().Deserialize<List<Device>>(input);
					}
					catch (Exception ex)
					{
						File.Copy(file, file + ".dañado", true);
						MessageBox.Show("El perfil no se pudo leer. Se guardó una copia en:\n" + file + ".dañado\n\n" + ex.Message, Product.Name);
					}
				}
				if (list != null)
				{
					foreach (Device d in list.Where(IsPlaceholder).ToList())
					{
						DeleteImage(section, d.Orden.ToString());
						purged = true;
					}
					foreach (Device d in list.Where(d => !IsPlaceholder(d)).OrderBy(d => d.Orden)) AddBox(d);
				}
				ProfileSelected.Text = "Perfil actual: " + section;
			}
			finally
			{
				_loading = false;
				DeviceStateChanged();
				LayoutCards();
			}
			if (purged) SaveDevices();
		}

		private static string ProfilePath(string section)
		{
			return Path.Combine(modCommon.CurrentDirectory, "Data", section + ".json");
		}

		public void AddBox(Device device)
		{
			DeviceBox box = new DeviceBox { Device = device, Orden = DeviceManager.GetDeviceCount() + 1 };
			DeviceContainer.Controls.Add(box);
			if (!_loading)
			{
				DeviceStateChanged();
				LayoutCards();
			}
		}

		public void CleanBoxControls()
		{
			// Dispose detiene los temporizadores del perfil anterior.
			foreach (DeviceBox box in Boxes.ToList())
			{
				DeviceContainer.Controls.Remove(box);
				box.Dispose();
			}
			if (!_loading) DeviceStateChanged();
		}

		public void UpdateAndSave()
		{
			SaveDevices();
			DeviceStateChanged();
			LayoutCards();
		}

		public void SaveDevices()
		{
			if (_loading) return;
			List<Device> list = Boxes.Select(DeviceManager.GetDevice).ToList();
			string file = ProfilePath(CurrentSection);
			// No sobrescribe un perfil existente con una lista vacía por error.
			if (list.Count == 0 && !File.Exists(file)) return;
			try
			{
				if (File.Exists(file)) File.Copy(file, file + ".bak", true);
				File.WriteAllText(file, new JavaScriptSerializer().Serialize(list));
			}
			catch (Exception ex)
			{
				MessageBox.Show("No se pudo guardar el perfil: " + ex.Message, Product.Name);
			}
		}

		public int NextOrder()
		{
			return Boxes.Select(b => { int n; return int.TryParse(b.Name, out n) ? n : 0; }).Concat(new[] { Boxes.Count() }).Max() + 1;
		}

		public void DeviceStateChanged()
		{
			if (_loading) return;
			List<DeviceBox> boxes = Boxes.ToList();
			HashSet<string> repeated = new HashSet<string>(boxes.Where(b => modCommon.IsValidIp(b.IpName)).GroupBy(b => b.IpName + "|" + (b.isWeb ? b.Port : "")).Where(g => g.Count() > 1).Select(g => g.Key));
			foreach (DeviceBox b in boxes) b.DuplicateIp = repeated.Contains(b.IpName + "|" + (b.isWeb ? b.Port : ""));
			UpdateTrayText(boxes);
			if (_filter != 0) LayoutCards();
			else RequestRender();
		}

		// El texto de la bandeja resume el estado sin abrir la ventana (máximo 63 caracteres).
		private void UpdateTrayText(List<DeviceBox> boxes)
		{
			if (_tray == null) return;
			int up = boxes.Count(b => b.Status == ConnectionStatus.Online), down = boxes.Count(b => b.Status == ConnectionStatus.Offline);
			string text = boxes.Count == 0 ? Product.Name : Product.Name + " · " + up + " en línea · " + down + " sin conexión";
			if (AppSettings.Current.Muted) text += " · silencio";
			_tray.Text = text.Length > 63 ? text.Substring(0, 63) : text;
		}

		public void RequestSave()
		{
			_saveTimer.Stop();
			_saveTimer.Start();
		}

		public HashSet<string> ListedIps()
		{
			return new HashSet<string>(Boxes.Where(b => b.IpName != null).Select(b => b.IpName));
		}

		// ---------- Avisos y red ----------

		public void Alert(string text, Color color)
		{
			Notify(text, color);
			// En No molestar el aviso queda en la ventana, pero sin globo ni sonido.
			if (AppSettings.Current.Muted) return;
			if (AppSettings.Current.Balloon) _tray.ShowBalloonTip(5000, Product.Name, text, ToolTipIcon.Info);
			if (AppSettings.Current.Sound) AppSettings.PlaySound();
		}

		private void Notify(string text, Color color)
		{
			_bannerText = text;
			_bannerColor = color;
			_bannerTarget = Theme.S(30);
			_bannerLife = 8000 / _bannerTimer.Interval;
			_bannerTimer.Start();
		}

		// Agrupa los cambios cercanos para no mostrar decenas de avisos seguidos.
		public void DeviceEvent(DeviceBox box, bool online)
		{
			// Si un equipo conocido desaparece, quizá cambió de IP: se explora antes.
			if (!online && AppSettings.Current.FollowMac && DeviceTracker.Normalize(box.MAC).Length > 0 && DateTime.UtcNow - _lastScan > TimeSpan.FromSeconds(60))
			{
				_scanTimer.Stop();
				_scanTimer.Interval = 5000;
				_scanTimer.Start();
			}
			if (online ? !AppSettings.Current.NotifyDeviceUp : !AppSettings.Current.NotifyDeviceDown) return;
			(online ? _up : _down).Add(box.BoxName);
			_eventTimer.Start();
		}

		private void FlushEvents(object sender, EventArgs e)
		{
			_eventTimer.Stop();
			List<string> parts = new List<string>();
			if (_down.Count > 0) parts.Add(_down.Count == 1 ? _down[0] + " se desconectó" : _down.Count + " equipos se desconectaron");
			if (_up.Count > 0) parts.Add(_up.Count == 1 ? _up[0] + " volvió" : _up.Count + " equipos volvieron");
			Color color = _down.Count > 0 ? Theme.Offline : Theme.Online;
			_down.Clear();
			_up.Clear();
			if (parts.Count > 0) Alert(string.Join(" · ", parts), color);
		}

		private void BannerTick(object sender, EventArgs e)
		{
			float target = --_bannerLife > 0 ? _bannerTarget : 0;
			if (_bannerHeight != target)
			{
				_bannerHeight += Math.Sign(target - _bannerHeight) * Math.Min(Theme.S(3), Math.Abs(target - _bannerHeight));
				RenderNow();
			}
			if (_bannerLife <= 0 && _bannerHeight <= 0) _bannerTimer.Stop();
		}

		// La ventana de equipos detectados la usa para rescanear sin salir de ella.
		public Task RescanAsync()
		{
			return ScanNetwork(true);
		}

		private async Task ScanNetwork(bool manual)
		{
			_scanTimer.Stop();
			try
			{
				AppSettings a = AppSettings.Current;
				if (!a.WatchNew && !a.FollowMac && !a.AutoAddNew && !manual) return;
				_lastScan = DateTime.UtcNow;
				var result = await NetworkWatcher.Scan(ListedIps());
				List<SeenHost> fresh = result.Item1, found = result.Item3;
				// Primero se recolocan los equipos conocidos: así no se cuentan como nuevos.
				if (a.FollowMac)
				{
					List<string> moves = await DeviceTracker.Follow(Boxes.ToList(), found);
					if (moves.Count > 0)
					{
						UpdateAndSave();
						Alert(moves.Count == 1 ? moves[0] : moves.Count + " equipos cambiaron de IP", Theme.Accent);
					}
				}
				HashSet<string> listed = ListedIps();
				HashSet<string> known = new HashSet<string>(Boxes.Select(b => DeviceTracker.Normalize(b.MAC)).Where(m => m.Length > 0));
				fresh = fresh.Where(h => !listed.Contains(h.Ip) && !known.Contains(DeviceTracker.Normalize(h.Mac))).ToList();
				int added = a.AutoAddNew && !result.Item2 ? await AddNewDevices(fresh, found) : 0;
				if (added > 0) Alert(added == 1 ? "Se agregó un equipo nuevo" : "Se agregaron " + added + " equipos nuevos", Theme.Accent);
				else if (fresh.Count > 0 && a.WatchNew)
				{
					string text = result.Item2 ? fresh.Count + " equipos en la red no están en su lista"
						: fresh.Count == 1 ? "IP nueva: " + fresh[0].Ip + (fresh[0].Mac.Length > 0 ? " (" + fresh[0].Mac + ")" : "")
						: fresh.Count + " IP nuevas detectadas";
					Alert(text, Theme.Warning);
				}
				else if (manual) Notify("No se detectaron IP nuevas", Theme.Accent);
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex);
				if (manual) Notify("No se pudo explorar la red", Theme.Offline);
			}
			finally
			{
				_scanTimer.Interval = Math.Max(30, AppSettings.Current.ScanSeconds) * 1000;
				_scanTimer.Start();
			}
		}

		private async Task<int> AddNewDevices(List<SeenHost> fresh, List<SeenHost> found)
		{
			int added = 0;
			string section = CurrentSection;
			foreach (SeenHost h in fresh)
			{
				string mac = DeviceTracker.Normalize(h.Mac);
				// Sin MAC, o con una MAC que responde por varias IP, no se agrega.
				if (mac.Length == 0 || found.Count(f => DeviceTracker.Normalize(f.Mac) == mac) > 1) continue;
				string name = await DeviceTracker.NameFor(h.Ip);
				if (section != CurrentSection) break;
				if (ListedIps().Contains(h.Ip)) continue;
				AddBox(new Device { Name = name, Ip = h.Ip, Mac = mac, Port = 80, Interval = 3, Orden = NextOrder(), CircularAvatar = true, OpcionalLocation = "", Nuevo = true });
				h.Unread = false;
				if (++added >= 20) break;
			}
			if (added > 0)
			{
				NetworkWatcher.Save();
				UpdateAndSave();
			}
			return added;
		}

		private void ShowDetected()
		{
			Single.Show(() => new frmNewDevices());
		}

		private void CloneDevice()
		{
			new frmManager(new Host { HostName = menuBOX.BoxName, IP = menuBOX.IpName, MAC = menuBOX.MAC, Port = menuBOX.Port, Interval = menuBOX.Interval }).Show();
		}

		private static void DeleteImage(string section, string name)
		{
			try
			{
				string image = Path.Combine(modCommon.CurrentDirectory, "Data", "Images", section + "_" + name + ".png");
				if (File.Exists(image)) File.Delete(image);
			}
			catch (Exception) { }
		}

		// Quedaron así los equipos eliminados en versiones anteriores: ocupaban un hueco en la lista.
		private static bool IsPlaceholder(Device d)
		{
			return d != null && d.Ip == "No configurado" && d.Name == "No configurado";
		}

		private void DeleteDevice()
		{
			DeviceBox box = menuBOX;
			if (box == null) return;
			if (new frmMessage("¿Seguro que deseas eliminar el dispositivo " + box.BoxName + "?", frmMessage.TypeMessage.YesNo).ShowDialog() != DialogResult.OK) return;
			// Cada equipo guarda su foto con su propio número, así que quitarlo no desordena las demás.
			DeleteImage(CurrentSection, box.Name);
			DeviceContainer.Controls.Remove(box);
			box.Dispose();
			menuBOX = null;
			UpdateAndSave();
		}

		// Pide el PIN de la cuenta guardada para la reconexión automática.
		private DateTime _globeClick = DateTime.MinValue;

		// Doble clic en el globo: pasa al siguiente modo (Nauta → alternativa → resto del mundo).
		private void GlobeClick()
		{
			DateTime now = DateTime.UtcNow;
			if ((now - _globeClick).TotalMilliseconds > 450) { _globeClick = now; return; }
			_globeClick = DateTime.MinValue;
			AppSettings a = AppSettings.Current;
			a.Region = (Math.Max(0, a.Region) + 1) % 3;
			RegionChanged();
			Notify("Modo: " + new[] { "Cuba · Nauta Hogar / WiFi ETECSA", "Cuba · vía alternativa", "Resto del mundo" }[a.Region], Theme.Accent);
		}

		public void SetAlwaysOnTop(bool on)
		{
			AppSettings.Current.AlwaysOnTop = on;
			AppSettings.Save();
			TopMost = on;
			// Las ventanas abiertas acompañan a la principal para no quedar detrás.
			foreach (Form f in Application.OpenForms) if (f != this) f.TopMost = on;
			Notify(on ? "Siempre en primer plano" : "Primer plano desactivado", Theme.Accent);
		}

		public void RegionChanged()
		{
			AppSettings.Save();
			_internet.RegionChanged();
			RequestRender();
		}

		public void UnlockAccount(IWin32Window owner)
		{
			_internet.Unlock(owner);
		}

		public void ShowManager(DeviceBox box = null)
		{
			if (box != null) box.IsNew = false;
			new frmManager(box).ShowDialog();
			DeviceStateChanged();
			LayoutCards();
		}

		internal static DeviceBox GetBoxFromName(string device)
		{
			return frm.Boxes.FirstOrDefault(b => b.Name == device);
		}

		public void Write(object obj)
		{
			ProfileSelected.Text = obj.ToString();
		}

		// ---------- Ventana ----------

		protected override void OnLoad(EventArgs e)
		{
			base.OnLoad(e);
			RestoreBounds_();
			ApplyTheme();
			LoadProfile(CurrentSection);
			RegisterKey();
			ApplyStartup();
			_trafficTimer.Start();
			_pulse.Start();
			_internet.Start();
			_scanTimer.Start();
			if (!new MessageProcessor().Start())
			{
				_traffic = "Mensajería no disponible (puerto 28082 ocupado)";
			}
		}

		protected override void OnShown(EventArgs e)
		{
			base.OnShown(e);
			UpdateBackdrop();
			if (AppSettings.Current.StartHidden) BeginInvoke((Action)Hide);
		}

		private void RestoreBounds_()
		{
			int width = settings.ReadInt("Width", Theme.S(WideColumn + ExtraColumn));
			Rectangle area = Screen.PrimaryScreen.WorkingArea;
			width = Math.Max(MinimumSize.Width, Math.Min(width, area.Width));
			Bounds = new Rectangle(ShowInLeft ? area.Left : area.Right - width, area.Top, width, area.Height);
		}

		public void Maximize(bool inLeft)
		{
			ShowInLeft = inLeft;
			Rectangle area = Screen.FromControl(this).WorkingArea;
			Bounds = new Rectangle(inLeft ? area.Left : area.Right - Width, area.Top, Width, area.Height);
		}

		private void SetColumns(int columns)
		{
			Rectangle area = Screen.FromControl(this).WorkingArea;
			int width = Theme.S(WideColumn) + (columns - 1) * Theme.S(ExtraColumn);
			bool rightSide = Left + Width / 2 > area.Left + area.Width / 2;
			Bounds = new Rectangle(rightSide ? Right - width : Left, Top, width, Height);
			settings.Write("Width", Width);
		}

		private void ToggleColumns()
		{
			SetColumns(Width < Theme.S(WideColumn + ExtraColumn - 20) ? 2 : 1);
		}

		private static readonly int[] ScaleValues = { 50, 60, 70, 80, 90, 100, 110, 125, 150 };
		private static readonly string[] ScaleNames = { "50 %", "60 %", "70 %", "80 %", "90 %", "100 %", "110 %", "125 %", "150 %" };

		private int NearestScale()
		{
			int best = 0, current = AppSettings.Current.UiScale;
			for (int i = 0; i < ScaleValues.Length; i++) if (Math.Abs(ScaleValues[i] - current) < Math.Abs(ScaleValues[best] - current)) best = i;
			return best;
		}

		// Cambia el tamaño de toda la interfaz: la ventana se ajusta en la misma proporción.
		public void SetUiScale(int percent)
		{
			percent = Math.Max(50, Math.Min(150, percent));
			float before = Theme.Scale;
			AppSettings.Current.UiScale = percent;
			AppSettings.Save();
			Theme.SetUiScale(percent);
			Gfx.ResetFonts();
			float ratio = Theme.Scale / before;
			MinimumSize = new Size(Theme.S(WideColumn), Theme.S(320));
			Rectangle area = Screen.FromControl(this).WorkingArea;
			int width = Math.Max(MinimumSize.Width, Math.Min((int)Math.Round(Width * ratio), area.Width));
			int height = Math.Max(MinimumSize.Height, Math.Min((int)Math.Round(Height * ratio), area.Height));
			Size = new Size(width, height);
			LayoutCards();
			RequestRender();
		}

		// 0 detallada, 1 compacta, 2 cuadros, 3 cuadros mini.
		public static readonly string[] ViewNames = { "Detallada", "Compacta", "Cuadros", "Cuadros mini" };

		public int ViewMode { get { return DeviceBox.Mini ? 3 : DeviceBox.Tiles ? 2 : DeviceBox.Compact ? 1 : 0; } }

		private string ViewName()
		{
			return ViewNames[ViewMode].ToLower();
		}

		public void SetView(int mode)
		{
			mode = Math.Max(0, Math.Min(3, mode));
			DeviceBox.Compact = mode == 1;
			DeviceBox.Tiles = mode >= 2;
			DeviceBox.Mini = mode == 3;
			foreach (DeviceBox box in Boxes.ToList()) box.Expanded = false;
			settings.Write("View", mode);
			settings.Write("Compact", mode == 1);
			LayoutCards();
		}

		// Detallada → compacta → cuadros → detallada.
		public void ToggleCompact()
		{
			SetView((ViewMode + 1) % 4);
		}

		private void HideWindow()
		{
			Hide();
		}

		private void ToggleVisible()
		{
			if (Visible && ContainsFocus) Hide();
			else ShowWindowNow();
		}

		private void ShowWindowNow()
		{
			Show();
			WindowState = FormWindowState.Normal;
			Activate();
		}

		private void Exit()
		{
			_exiting = true;
			Close();
		}

		protected override void OnFormClosing(FormClosingEventArgs e)
		{
			if (!_exiting && MinimizeWhenClose && e.CloseReason == CloseReason.UserClosing)
			{
				e.Cancel = true;
				Hide();
				return;
			}
			settings.Write("Width", Width);
			settings.SaveSettings();
			SaveDevices();
			UnregisterKey();
			_tray.Visible = false;
			_tray.Dispose();
			base.OnFormClosing(e);
		}

		protected override void OnFormClosed(FormClosedEventArgs e)
		{
			base.OnFormClosed(e);
			// Termina también los hilos del servidor de mensajes y de las ventanas auxiliares.
			Environment.Exit(0);
		}

		public void ShowSettings()
		{
			frmConfig.Display(3);
		}

		public void ApplyStartup()
		{
			try
			{
				using (RegistryKey run = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true))
				{
					if (run == null) return;
					if (LaunchWindowsStart) run.SetValue(Product.Name, "\"" + Application.ExecutablePath + "\"");
					else run.DeleteValue(Product.Name, false);
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show("No se pudo cambiar el inicio con Windows: " + ex.Message, Product.Name);
			}
		}

		public void ChangeKey(string key)
		{
			UnregisterKey();
			Key = key;
			RegisterKey();
		}

		public void SaveGeneral()
		{
			settings.SaveSettings();
			_internet.CheckNow();
		}

		public void RestartScan()
		{
			_scanTimer.Stop();
			_scanTimer.Interval = 4000;
			_scanTimer.Start();
		}

		public void ApplyTheme()
		{
			AppSettings a = AppSettings.Current;
			Theme.Apply(a.Mode, a.Skin);
			BackColor = Theme.Back;
			if (!a.ShowFilterBar) _filter = 0; // sin contadores no quedan filtros invisibles
			foreach (ContextMenuStrip menu in new ContextMenuStrip[] { MainMenu, _trayMenu, BoxMenu })
			{
				menu.BackColor = Theme.Bar;
				menu.Font = new Font("Segoe UI", 9.25f);
				menu.ShowImageMargin = true;
				menu.ImageScalingSize = new Size(Theme.S(16), Theme.S(16));
				menu.Renderer = new ThemeRenderer();
				Tint(menu.Items);
			}
			UpdateBackdrop();
			LayoutCards();
			RequestRender();
		}

		private static readonly KeyValuePair<string, Glyph>[] MenuIcons =
		{
			new KeyValuePair<string, Glyph>("Mostrar u ocultar", Glyph.Eye),
			new KeyValuePair<string, Glyph>("Información de ping", Glyph.Pulse),
			new KeyValuePair<string, Glyph>("Editar dispositivo", Glyph.Pencil),
			new KeyValuePair<string, Glyph>("Tipo de equipo", Glyph.Tag),
			new KeyValuePair<string, Glyph>("Escanear puertos", Glyph.Radar),
			new KeyValuePair<string, Glyph>("Abrir", Glyph.External),
			new KeyValuePair<string, Glyph>("Hacer ping", Glyph.Terminal),
			new KeyValuePair<string, Glyph>("Copiar IP", Glyph.Clipboard),
			new KeyValuePair<string, Glyph>("Avisar cuando", Glyph.Bell),
			new KeyValuePair<string, Glyph>("Clonar", Glyph.Copy),
			new KeyValuePair<string, Glyph>("Enviar mensaje", Glyph.Chat),
			new KeyValuePair<string, Glyph>("Quitar etiqueta", Glyph.Tag),
			new KeyValuePair<string, Glyph>("Aceptar la MAC", Glyph.Check),
			new KeyValuePair<string, Glyph>("Eliminar", Glyph.Trash),
			new KeyValuePair<string, Glyph>("Configuración", Glyph.Gear),
			new KeyValuePair<string, Glyph>("Añadir nuevo", Glyph.Plus),
			new KeyValuePair<string, Glyph>("Notificaciones", Glyph.Bell),
			new KeyValuePair<string, Glyph>("Equipos detectados", Glyph.Radar),
			new KeyValuePair<string, Glyph>("Buscar IP", Glyph.Search),
			new KeyValuePair<string, Glyph>("Una columna", Glyph.Rows),
			new KeyValuePair<string, Glyph>("Dos columnas", Glyph.Columns),
			new KeyValuePair<string, Glyph>("Vista", Glyph.Grid),
			new KeyValuePair<string, Glyph>("Ordenar", Glyph.Sort),
			new KeyValuePair<string, Glyph>("Indicador", Glyph.Dot),
			new KeyValuePair<string, Glyph>("Tamaño de la interfaz", Glyph.Layers),
			new KeyValuePair<string, Glyph>("No molestar", Glyph.Moon),
			new KeyValuePair<string, Glyph>("Siempre en primer plano", Glyph.Layers),
			new KeyValuePair<string, Glyph>("Exportar", Glyph.Download),
			new KeyValuePair<string, Glyph>("Acerca de", Glyph.Info),
			new KeyValuePair<string, Glyph>("Cerrar", Glyph.Close)
		};

		private static void Tint(ToolStripItemCollection items)
		{
			foreach (ToolStripMenuItem item in items.OfType<ToolStripMenuItem>())
			{
				item.ForeColor = Theme.Text;
				item.Padding = new Padding(2, 4, 2, 4);
				Glyph glyph = Glyph.Dot;
				bool found = false;
				foreach (KeyValuePair<string, Glyph> icon in MenuIcons)
					if (item.Text.StartsWith(icon.Key, StringComparison.Ordinal)) { glyph = icon.Value; found = true; break; }
				if (found)
				{
					Image old = item.Image;
					item.Image = Icons.Image(glyph, Theme.Alpha(Theme.Text, 200), Theme.S(16));
					if (old != null) old.Dispose();
				}
				if (item.HasDropDownItems)
				{
					item.DropDown.BackColor = Theme.Bar;
					Tint(item.DropDownItems);
				}
			}
		}

		private void RegisterKey()
		{
			Keys key;
			if (Enum.TryParse(Key, out key))
			{
				try { RegisterHotKey(Handle, HotKeyId, 0x4000, (uint)key); }
				catch (DllNotFoundException) { }
				catch (EntryPointNotFoundException) { }
			}
		}

		private void UnregisterKey()
		{
			try { UnregisterHotKey(Handle, HotKeyId); }
			catch (DllNotFoundException) { }
			catch (EntryPointNotFoundException) { }
		}

		protected override void WndProc(ref Message m)
		{
			if (m.Msg == 0x312 && m.WParam.ToInt32() == HotKeyId)
			{
				ToggleVisible();
				return;
			}
			if (Program.ShowMessage != 0 && m.Msg == Program.ShowMessage)
			{
				ShowWindowNow();
				return;
			}
			base.WndProc(ref m);
		}

		private static float Ease(float t)
		{
			t = Math.Max(0f, Math.Min(1f, t));
			return 1f - (1f - t) * (1f - t) * (1f - t);
		}

		// Nueva muestra por segundo: la cifra pasa suavemente al valor nuevo y la gráfica se desplaza.
		private void PushTraffic(long down, long up)
		{
			float e = Ease(_trafficT);
			_downPrev = _downPrev + (_downNow - _downPrev) * e;
			_upPrev = _upPrev + (_upNow - _upPrev) * e;
			_downNow = down;
			_upNow = up;
			Array.Copy(_downHist, 1, _downHist, 0, TrafficPoints - 1);
			Array.Copy(_upHist, 1, _upHist, 0, TrafficPoints - 1);
			_downHist[TrafficPoints - 1] = down;
			_upHist[TrafficPoints - 1] = up;
			_trafficT = 0f;
			_trafficAnim.Start();
		}

		private void TrafficTick(object sender, EventArgs e)
		{
			try
			{
				long sent = 0, received = 0;
				foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
				{
					if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
					IPv4InterfaceStatistics s = n.GetIPv4Statistics();
					sent += s.BytesSent;
					received += s.BytesReceived;
				}
				if (_lastSent >= 0)
				{
					PushTraffic(Math.Max(0, received - _lastReceived), Math.Max(0, sent - _lastSent));
				}
				_lastSent = sent;
				_lastReceived = received;
			}
			catch (NetworkInformationException) { }
		}

		[DllImport("user32.dll")]
		private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);

		[DllImport("user32.dll")]
		private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
	}

	internal class SmoothPanel : Panel
	{
		public SmoothPanel()
		{
			DoubleBuffered = true;
			ResizeRedraw = true;
		}

		// Al desplazarse se repinta todo para que las tarjetas de fondo no dejen rastro.
		protected override void OnScroll(ScrollEventArgs se)
		{
			base.OnScroll(se);
			Invalidate();
		}

		protected override void OnMouseWheel(MouseEventArgs e)
		{
			base.OnMouseWheel(e);
			Invalidate();
		}
	}

	internal class ThemeRenderer : ToolStripProfessionalRenderer
	{
		protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
		{
			using (SolidBrush b = new SolidBrush(Theme.Bar)) e.Graphics.FillRectangle(b, e.AffectedBounds);
		}

		protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
		{
		}

		// Selección redondeada y con aire a los lados: aspecto minimalista.
		protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
		{
			using (SolidBrush back = new SolidBrush(Theme.Bar)) e.Graphics.FillRectangle(back, new Rectangle(Point.Empty, e.Item.Size));
			if (!e.Item.Selected || !e.Item.Enabled) return;
			e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
			Rectangle r = new Rectangle(Theme.S(4), Theme.S(1), e.Item.Width - Theme.S(8), e.Item.Height - Theme.S(2));
			using (System.Drawing.Drawing2D.GraphicsPath path = Theme.Rounded(r, Theme.S(6))) using (SolidBrush b = new SolidBrush(Theme.CardHover)) e.Graphics.FillPath(b, path);
		}

		protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
		{
			e.ArrowColor = Theme.Muted;
			base.OnRenderArrow(e);
		}

		protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
		{
			using (Pen p = new Pen(Theme.Alpha(Theme.Muted, 60))) e.Graphics.DrawLine(p, Theme.S(10), e.Item.Height / 2, e.Item.Width - Theme.S(10), e.Item.Height / 2);
		}

		protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
		{
			e.TextColor = e.Item.Enabled ? Theme.Text : Theme.Muted;
			base.OnRenderItemText(e);
		}

		protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
		{
			using (Pen p = new Pen(Anim.Mix(Theme.Bar, Theme.Accent, 0.5f))) e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
		}
	}
}
