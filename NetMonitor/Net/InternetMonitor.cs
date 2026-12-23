using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NetMonitor
{
	// Estado de Internet, cronómetro, pings y saldo. El dibujo lo hace la ventana principal.
	internal class InternetMonitor : IDisposable
	{
		public enum State { Checking, Online, Offline }

		private readonly Timer _clock = new Timer { Interval = 1000 };
		private DateTime _since;
		private DateTime? _doubt;
		private bool _busy, _dropNow, _lowWarned;
		private int _wait, _fails, _leftWait, _reminders;
		private string _left;

		public State Status { get; private set; }
		public long Google { get; private set; } = -1;
		public long Portal { get; private set; } = -1;
		public bool Verifying { get { return _doubt.HasValue; } }
		public bool Closing { get; private set; }
		// La última caída la pidió el usuario con Desconectar.
		public bool ClosedByUser { get; private set; }
		public DateTime ChangedAt { get; private set; } = DateTime.UtcNow;

		public event Action Changed;
		public event Action<bool> InternetChanged;
		public event Action<string> Reminder;
		// El portal volvió a responder y aún no hay Internet: es el momento de conectarse.
		public event Action PortalAvailable;
		// Resultado de la reconexión automática (texto, éxito).
		public event Action<string, bool> AutoMessage;

		private bool? _portalUp;
		private bool _autoBusy, _askedPin;
		private int _autoTries;
		private DateTime _nextAuto = DateTime.MinValue, _lastPortalNotice = DateTime.MinValue;
		private const int AutoMaxTries = 3;

		public InternetMonitor()
		{
			_clock.Tick += async (s, e) =>
			{
				Raise();
				Reminders();
				if (--_wait <= 0) await Check();
			};
		}

		public void Start()
		{
			_clock.Start();
			_wait = 0;
		}

		public void Dispose() { _clock.Dispose(); }

		public void CheckNow() { _wait = 0; }

		// Cambió la región o la dirección del login: se empieza de cero.
		public void RegionChanged()
		{
			_portalUp = null;
			Portal = -1;
			_autoTries = 0;
			_askedPin = false;
			_wait = 0;
			Raise();
		}

		private void Raise() { if (Changed != null) Changed(); }

		public string Clock
		{
			get
			{
				if (Status != State.Online) return "";
				TimeSpan t = DateTime.UtcNow - _since;
				return string.Format("{0:00}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);
			}
		}

		public string Title
		{
			get { return Status == State.Offline ? "Sin Internet" : Status == State.Checking ? "Comprobando…" : Verifying ? "Verificando conexión…" : "Internet conectado"; }
		}

		public string Detail
		{
			get
			{
				if (Status == State.Online) return Verifying ? "Corte breve: el cronómetro continúa" : _left != null ? "Saldo: " + _left : "Tiempo conectado";
				if (_autoBusy) return "Reconectando automáticamente…";
				AppSettings a = AppSettings.Current;
				if (a.IsWorld) return "Sin conexión";
				if (a.IsAlt)
				{
					string host;
					int port;
					if (!a.TryAltTarget(out host, out port)) return "Configure la dirección del login";
					return Portal >= 0 ? "Login disponible · " + host + ":" + port : "Login no alcanzable · " + host + ":" + port;
				}
				return Portal >= 0 ? "Portal ETECSA disponible" : "Portal no alcanzable";
			}
		}

		private async Task Check()
		{
			if (_busy) return;
			_busy = true;
			try
			{
				AppSettings a = AppSettings.Current;
				InternetConfig config = EtecsaPortal.Config;
				Task<bool> web = EtecsaPortal.Probe(config.DetectUrl, Status == State.Online ? 4000 : 6000);
				Task<long> ping = PingTime(config.PingHost);
				Task<long> portal = PortalTime(a, config);
				bool connected = await web;
				// Con el portal de ETECSA solo cuenta la prueba web (un portal cautivo deja pasar el ping);
				// en las demás regiones basta con que responda el servidor de ping.
				if (!connected && !a.IsNauta) connected = await ping >= 0;
				// El estado no espera al ping del portal.
				Apply(connected);
				await Task.WhenAll(ping, portal);
				Google = ping.Result;
				Portal = portal.Result;
				TrackPortal(Portal >= 0);
				if (a.IsNauta && Status == State.Online && !Verifying && --_leftWait <= 0)
				{
					_leftWait = 12;
					_left = await EtecsaPortal.TimeLeft();
				}
			}
			catch (Exception ex) { Debug.WriteLine(ex); }
			finally
			{
				_busy = false;
				_wait = Verifying ? 1 : Math.Max(3, EtecsaPortal.Config.Seconds);
				Raise();
			}
		}

		// Avisa cuando el portal aparece estando sin Internet y, si está activado, reconecta.
		private void TrackPortal(bool up)
		{
			AppSettings a = AppSettings.Current;
			bool was = _portalUp == true;
			_portalUp = up;
			if (a.IsWorld) return;
			if (!up)
			{
				// Sin portal la conexión se cortó del todo: el próximo regreso empieza de cero.
				_autoTries = 0;
				_askedPin = false;
				return;
			}
			if (Status != State.Offline) return;
			if (!was)
			{
				_nextAuto = DateTime.UtcNow.AddSeconds(3);
				if (a.NotifyPortal && PortalAvailable != null && DateTime.UtcNow - _lastPortalNotice > TimeSpan.FromSeconds(30))
				{
					_lastPortalNotice = DateTime.UtcNow;
					PortalAvailable();
				}
			}
			// Solo el portal de ETECSA tiene un protocolo conocido para iniciar sesión sola.
			if (a.IsNauta && a.AutoReconnect) AutoReconnect();
		}

		private void Say(string text, bool ok)
		{
			if (AutoMessage != null) AutoMessage(text, ok);
		}

		// Pide el PIN una vez por corte para poder usar la cuenta guardada.
		public bool Unlock(IWin32Window owner)
		{
			string user = CredentialVault.User;
			if (user == null) return false;
			if (CredentialVault.Cached != null) return true;
			string pin = frmPinPrompt.Ask(user, owner);
			if (pin == null) return false;
			try
			{
				CredentialVault.Remember(CredentialVault.Open(pin));
				return true;
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message, Product.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return false;
			}
		}

		private async void AutoReconnect()
		{
			if (_autoBusy || Closing || ClosedByUser || Status != State.Offline) return;
			if (_autoTries >= AutoMaxTries || DateTime.UtcNow < _nextAuto) return;
			if (CredentialVault.User == null) return;
			_autoBusy = true;
			try
			{
				// Cede el turno para no abrir ventanas dentro de la comprobación en curso.
				await Task.Delay(100);
				if (Status != State.Offline || ClosedByUser || Closing) return;
				if (CredentialVault.Cached == null)
				{
					if (_askedPin) return;
					_askedPin = true;
					if (!Unlock(null)) { Say("Reconexión automática en espera: falta el PIN de la cuenta guardada.", false); return; }
				}
				string password = CredentialVault.Cached;
				if (password == null) return;
				_autoTries++;
				Raise();
				try
				{
					string notice = await EtecsaPortal.Login(CredentialVault.User, password);
					_wait = 0;
					_leftWait = 0;
					if (notice != null) Say(notice, true);
				}
				catch (InvalidOperationException ex) when (ex.Message.StartsWith("Ya hay conexión"))
				{
					_wait = 0;
				}
				catch (Exception ex)
				{
					_nextAuto = DateTime.UtcNow.AddSeconds(20);
					Say("No se pudo reconectar automáticamente: " + ex.Message + (_autoTries >= AutoMaxTries ? " Se detuvo tras " + AutoMaxTries + " intentos." : ""), false);
				}
			}
			catch (Exception ex) { Debug.WriteLine(ex); }
			finally
			{
				_autoBusy = false;
				Raise();
			}
		}

		// Un corte corto no reinicia el cronómetro: solo se da por caído tras la tolerancia.
		private void Apply(bool connected)
		{
			if (connected)
			{
				_fails = 0;
				_doubt = null;
				_dropNow = false;
				SetState(State.Online);
				try { File.WriteAllText(StampPath, _since.Ticks.ToString(CultureInfo.InvariantCulture) + "|" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture)); }
				catch (IOException) { }
				return;
			}
			_fails++;
			if (Status == State.Online && !_dropNow)
			{
				if (_doubt == null) _doubt = DateTime.UtcNow;
				if (_fails < 3 || DateTime.UtcNow - _doubt.Value < TimeSpan.FromSeconds(AppSettings.Current.GraceSeconds)) return;
			}
			_doubt = null;
			ClosedByUser = _dropNow;
			_dropNow = false;
			SetState(State.Offline);
		}

		private static string StampPath { get { return Path.Combine(modCommon.CurrentDirectory, "Data", "cronometro.txt"); } }

		// Si la aplicación se reinicia en pocos minutos, el cronómetro continúa.
		private static DateTime PreviousStart()
		{
			try
			{
				string[] parts = File.ReadAllText(StampPath).Split('|');
				DateTime start = new DateTime(long.Parse(parts[0]), DateTimeKind.Utc);
				DateTime seen = new DateTime(long.Parse(parts[1]), DateTimeKind.Utc);
				if (DateTime.UtcNow - seen < TimeSpan.FromMinutes(2) && start <= seen) return start;
			}
			catch (Exception) { }
			return DateTime.UtcNow;
		}

		private void SetState(State state)
		{
			if (Status == state) return;
			State before = Status;
			Status = state;
			ChangedAt = DateTime.UtcNow;
			if (state == State.Online)
			{
				_since = before == State.Checking ? PreviousStart() : DateTime.UtcNow;
				int every = AppSettings.Current.ReminderMinutes;
				_reminders = every > 0 ? (int)((DateTime.UtcNow - _since).TotalMinutes / every) : 0;
				_lowWarned = false;
				_autoTries = 0;
				_askedPin = false;
			}
			else
			{
				_nextAuto = DateTime.UtcNow.AddSeconds(3);
				_left = null;
				_leftWait = 0;
				try { if (before == State.Online) File.Delete(StampPath); }
				catch (IOException) { }
			}
			if (before != State.Checking && InternetChanged != null) InternetChanged(state == State.Online);
		}

		private void Reminders()
		{
			if (Status != State.Online || Reminder == null) return;
			AppSettings a = AppSettings.Current;
			TimeSpan t = DateTime.UtcNow - _since;
			if (a.ReminderMinutes > 0)
			{
				int count = (int)(t.TotalMinutes / a.ReminderMinutes);
				if (count > _reminders) Reminder("Lleva " + (int)t.TotalHours + " h " + t.Minutes + " min conectado");
				_reminders = count;
			}
			if (_left == null) return;
			string[] parts = _left.Split(':');
			int hours, minutes;
			if (parts.Length != 3 || !int.TryParse(parts[0], out hours) || !int.TryParse(parts[1], out minutes)) return;
			bool low = a.LowBalanceMinutes > 0 && hours * 60 + minutes < a.LowBalanceMinutes;
			if (low && !_lowWarned) Reminder("Saldo bajo: quedan " + _left);
			_lowWarned = low;
		}

		private static async Task<long> PingTime(string host)
		{
			try
			{
				using (Ping ping = new Ping())
				{
					PingReply r = await ping.SendPingAsync(host, 3000);
					return r.Status == IPStatus.Success ? r.RoundtripTime : -1;
				}
			}
			catch (Exception) { return -1; }
		}

		// Tiempo de conexión al portal de la región elegida; -1 si no responde o no aplica.
		private static Task<long> PortalTime(AppSettings a, InternetConfig config)
		{
			if (a.IsNauta) return TcpTime(new Uri(config.PortalUrl).Host, new Uri(config.PortalUrl).Port);
			string host;
			int port;
			if (a.IsAlt && a.TryAltTarget(out host, out port)) return TcpTime(host, port);
			return Task.FromResult(-1L);
		}

		// Dirección que abre el botón del portal en la región elegida.
		public static string LoginAddress
		{
			get { return AppSettings.Current.IsAlt ? AppSettings.Current.AltLoginUrl : EtecsaPortal.Config.PortalUrl; }
		}

		private static async Task<long> TcpTime(string host, int port)
		{
			try
			{
				using (TcpClient client = new TcpClient())
				{
					Stopwatch watch = Stopwatch.StartNew();
					Task connect = client.ConnectAsync(host, port);
					if (await Task.WhenAny(connect, Task.Delay(3000)) != connect || connect.IsFaulted)
					{
						var ignored = connect.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
						return -1;
					}
					return watch.ElapsedMilliseconds;
				}
			}
			catch (Exception) { return -1; }
		}

		public void ShowLogin(IWin32Window owner)
		{
			using (frmPortalLogin login = new frmPortalLogin())
			{
				if (login.ShowDialog(owner) != DialogResult.OK) return;
				_wait = 0;
				_leftWait = 0;
				if (login.Notice != null) MessageBox.Show(login.Notice, Product.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
			}
		}

		public void OpenPortal()
		{
			string url = LoginAddress;
			if (string.IsNullOrEmpty(url)) { MessageBox.Show("Primero escriba la dirección del login en Configuración > Región.", Product.Name, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
			// Solo páginas web: la dirección es configurable y no debe poder lanzar otros programas.
			Uri uri;
			if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
			{
				MessageBox.Show("La dirección del login debe empezar por http:// o https://", Product.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}
			Product.Open(uri.AbsoluteUri);
		}

		public async void Disconnect()
		{
			if (Closing) return;
			if (EtecsaPortal.Session == null)
			{
				// Sesión abierta fuera de la aplicación: se admite el enlace copiado.
				string copied = "";
				try { copied = Clipboard.GetText(); }
				catch (Exception) { }
				if (!EtecsaPortal.SaveLogoutLink(copied))
				{
					if (MessageBox.Show("Esta sesión no se inició desde NetMonitor, por eso no tiene los datos para cerrarla.\n\n¿Abrir el portal web para desconectarse allí?", Product.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) OpenPortal();
					return;
				}
			}
			if (MessageBox.Show("¿Cerrar la sesión de Internet?", Product.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
			Closing = true;
			Raise();
			try
			{
				await EtecsaPortal.Logout();
				_dropNow = true;
				_wait = 0;
				MessageBox.Show("Sesión cerrada correctamente.", Product.Name);
			}
			catch (Exception ex)
			{
				if (MessageBox.Show(ex.Message + "\n\n¿Descartar los datos de la sesión guardada?", Product.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) EtecsaPortal.ForgetSession();
			}
			finally
			{
				Closing = false;
				Raise();
			}
		}
	}

	internal class frmPortalLogin : Form
	{
		private readonly Label _status;
		private readonly IconButton _ok;
		private bool _working;
		private int _y = 12;

		public string Notice { get; private set; }

		public frmPortalLogin()
		{
			Text = "Conectar al portal ETECSA";
			Icon = Product.AppIcon;
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = MinimizeBox = false;
			ShowInTaskbar = false;
			TopMost = true;
			StartPosition = FormStartPosition.CenterScreen;
			AutoScaleMode = AutoScaleMode.None;
			BackColor = Theme.Bar;
			ForeColor = Theme.Text;
			Font = new Font("Segoe UI", 9f);
			_status = new Label { ForeColor = Theme.Warning, AutoEllipsis = true };
			_ok = new IconButton { Glyph = Glyph.Login, Text = "Conectar", Filled = true, BackColor = Theme.Bar };
			Build();
			Shown += (s, e) => Theme.RoundCorners(this);
		}

		private void Build()
		{
			foreach (Control c in new System.Collections.ArrayList(Controls)) if (c != _status && c != _ok) c.Dispose();
			Controls.Clear();
			_y = 12;
			string saved = CredentialVault.User;
			TextBox user = null, pass = null, pin = null, again = null;
			CheckBox keep = null;
			if (saved != null)
			{
				Add(new Label { Text = "Cuenta guardada", ForeColor = Theme.Muted }, 19);
				Add(new Label { Text = saved, Font = new Font("Segoe UI Semibold", 10f) }, 24);
				_y += 6;
				pin = Field("PIN", true);
				LinkLabel other = Add(new LinkLabel { Text = "Borrar la cuenta guardada y usar otra", LinkColor = Theme.Accent }, 20);
				other.Click += (s, e) =>
				{
					if (MessageBox.Show(this, "¿Borrar la cuenta guardada?", Product.Name, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
					CredentialVault.Delete();
					_status.Text = "";
					BeginInvoke((Action)Build);
				};
			}
			else
			{
				user = Field("Usuario (con @nauta.com.cu)", false);
				user.Text = EtecsaPortal.Config.Username;
				pass = Field("Contraseña", true);
				keep = Add(new CheckBox { Text = "Guardar usuario y contraseña con un PIN" }, 24);
				pin = Field("PIN nuevo (4 a 12 números)", true);
				again = Field("Repetir PIN", true);
				pin.Enabled = again.Enabled = false;
				TextBox a = pin, b = again;
				keep.CheckedChanged += (s, e) => a.Enabled = b.Enabled = keep.Checked;
			}
			_status.SetBounds(Theme.S(14), Theme.S(_y), Theme.S(292), Theme.S(52));
			Controls.Add(_status);
			_y += 54;
			_ok.SetBounds(Theme.S(176), Theme.S(_y), Theme.S(130), Theme.S(32));
			Controls.Add(_ok);
			_ok.TabStop = true;
			ClientSize = new Size(Theme.S(320), Theme.S(_y + 44));

			Func<Task> connect = async () =>
			{
				if (_working) return;
				string name, password;
				bool save = keep != null && keep.Checked;
				try
				{
					if (saved != null)
					{
						name = saved;
						password = CredentialVault.Open(pin.Text);
					}
					else
					{
						name = user.Text.Trim();
						password = pass.Text;
						if (name.Length == 0 || password.Length == 0) { _status.Text = "Escriba usuario y contraseña."; return; }
						if (save && (!CredentialVault.ValidPin(pin.Text) || pin.Text != again.Text)) { _status.Text = "El PIN debe tener de 4 a 12 números y coincidir en ambas casillas."; return; }
					}
				}
				catch (Exception ex)
				{
					_status.Text = ex.Message;
					if (!CredentialVault.Exists) BeginInvoke((Action)Build);
					else pin.Clear();
					return;
				}
				_working = true;
				_ok.Enabled = false;
				_status.Text = "Conectando…";
				try
				{
					Notice = await EtecsaPortal.Login(name, password);
					if (save) CredentialVault.Save(name, password, pin.Text);
					if ((save || saved != null) && AppSettings.Current.AutoReconnect) CredentialVault.Remember(password);
					DialogResult = DialogResult.OK;
				}
				catch (Exception ex)
				{
					if (!IsDisposed) _status.Text = ex.Message;
				}
				_working = false;
				if (!IsDisposed) _ok.Enabled = true;
			};
			_submit = connect;
			_ok.Click -= OkClick;
			_ok.Click += OkClick;
			foreach (TextBox box in new[] { pass, pin, again })
			{
				if (box != null) box.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await connect(); } };
			}
			ActiveControl = saved != null ? pin : user.Text.Length == 0 ? user : pass;
		}

		private Func<Task> _submit;

		private async void OkClick(object sender, EventArgs e) { await _submit(); }

		private T Add<T>(T control, int height) where T : Control
		{
			control.SetBounds(Theme.S(14), Theme.S(_y), Theme.S(292), Theme.S(height));
			Controls.Add(control);
			_y += height + 2;
			return control;
		}

		private TextBox Field(string label, bool secret)
		{
			Add(new Label { Text = label, ForeColor = Theme.Muted }, 19);
			TextBox box = Add(new TextBox { BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Card, ForeColor = Theme.Text, UseSystemPasswordChar = secret }, 24);
			_y += 6;
			return box;
		}
	}

	// Pregunta el PIN de la cuenta guardada (para la reconexión automática).
	internal class frmPinPrompt : Form
	{
		private readonly TextBox _pin;

		public static string Ask(string user, IWin32Window owner = null)
		{
			using (frmPinPrompt f = new frmPinPrompt(user))
			{
				DialogResult r = owner == null ? f.ShowDialog() : f.ShowDialog(owner);
				return r == DialogResult.OK ? f._pin.Text : null;
			}
		}

		private frmPinPrompt(string user)
		{
			Text = "Reconexión automática";
			Icon = Product.AppIcon;
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = MinimizeBox = false;
			ShowInTaskbar = false;
			TopMost = true;
			StartPosition = FormStartPosition.CenterScreen;
			AutoScaleMode = AutoScaleMode.None;
			BackColor = Theme.Bar;
			ForeColor = Theme.Text;
			Font = new Font("Segoe UI", 9f);
			ClientSize = new Size(Theme.S(320), Theme.S(150));
			Controls.Add(new Label { Text = "Escriba el PIN de la cuenta guardada (" + user + ") para reconectar sin preguntar de nuevo mientras la aplicación esté abierta.", ForeColor = Theme.Text, Bounds = new Rectangle(Theme.S(14), Theme.S(10), Theme.S(292), Theme.S(48)) });
			_pin = new TextBox { BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Card, ForeColor = Theme.Text, UseSystemPasswordChar = true, MaxLength = 12, Bounds = new Rectangle(Theme.S(14), Theme.S(66), Theme.S(292), Theme.S(24)) };
			Controls.Add(_pin);
			Button ok = new Button { Text = "Aceptar", DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Theme.Button, ForeColor = Theme.Text, Bounds = new Rectangle(Theme.S(120), Theme.S(104), Theme.S(90), Theme.S(30)) };
			Button cancel = new Button { Text = "Ahora no", DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Theme.Button, ForeColor = Theme.Text, Bounds = new Rectangle(Theme.S(216), Theme.S(104), Theme.S(90), Theme.S(30)) };
			Controls.Add(ok);
			Controls.Add(cancel);
			AcceptButton = ok;
			CancelButton = cancel;
			ActiveControl = _pin;
			Shown += (s, e) => { Theme.RoundCorners(this); Activate(); _pin.Focus(); };
		}
	}
}
