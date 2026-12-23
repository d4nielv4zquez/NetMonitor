using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NetMonitor
{
	internal class frmConfig : Form
	{
		private static readonly string[] Pages = { "Apariencia", "Dispositivos", "Notificaciones", "General", "Acerca de" };

		private static readonly Glyph[] PageIcons = { Glyph.Palette, Glyph.Radar, Glyph.Bell, Glyph.Gear, Glyph.Info };
		private static readonly string[] PageHints = { "Tema, tamaño y lo que se ve en la ventana", "Sus equipos y lo que hace el doble clic", "Avisos de Internet y de equipos", "Región, arranque y ping", "Autor y versión" };

		private readonly ConfigNav _nav = new ConfigNav { Dock = DockStyle.Left };
		private readonly ConfigHeader _head = new ConfigHeader { Dock = DockStyle.Top };
		// Cada sección se dibuja como una tarjeta: inicio y fin de cada una.
		private readonly List<int> _cardTop = new List<int>(), _cardEnd = new List<int>();
		private readonly Panel _body = new SmoothPanel { Dock = DockStyle.Fill, AutoScroll = true };
		private int _page;
		private int _y;

		private static frmConfig _open;

		public static void Display(int page)
		{
			if (_open == null || _open.IsDisposed) _open = new frmConfig();
			_open.ShowPage(page);
			_open.Show();
			_open.Activate();
		}

		private frmConfig()
		{
			Text = "Configuración · " + Product.Name;
			Icon = Product.AppIcon;
			TopMost = true;
			Shown += (s, e) => Theme.RoundCorners(this);
			FormBorderStyle = FormBorderStyle.None;
			StartPosition = FormStartPosition.CenterScreen;
			AutoScaleMode = AutoScaleMode.None;
			Font = new Font("Segoe UI", 9f * Theme.UiScale);
			Rectangle area = Screen.PrimaryScreen.WorkingArea;
			ClientSize = new Size(Theme.S(700), Math.Min(Theme.S(580), area.Height));
			_nav.Width = Theme.S(204);
			_nav.Titles = Pages;
			_nav.Icons_ = PageIcons;
			_nav.Picked += index => BeginInvoke((Action)(() => ShowPage(index)));
			_head.Height = Theme.S(70);
			_head.CloseClicked += Close;
			_body.Paint += PaintCards;
			KeyPreview = true;
			KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
			Controls.Add(_body);
			Controls.Add(_head);
			Controls.Add(_nav);
		}

		private static void Persist()
		{
			AppSettings.Save();
			frmMain.frm.settings.SaveSettings();
		}

		protected override void OnFormClosing(FormClosingEventArgs e)
		{
			ActiveControl = null;
			AppSettings.Save();
			frmMain.frm.SaveGeneral();
			base.OnFormClosing(e);
		}

		private void ShowPage(int page)
		{
			_page = page;
			BackColor = Theme.Back;
			_body.BackColor = Theme.Back;
			_head.BackColor = Theme.Back;
			Clear(_body);
			_cardTop.Clear();
			_cardEnd.Clear();
			_nav.Page = page;
			_nav.Invalidate();
			_head.Title = Pages[page];
			_head.Hint = PageHints[page];
			_head.Invalidate();
			_body.AutoScrollPosition = Point.Empty;
			_y = 10;
			AppSettings a = AppSettings.Current;
			switch (page)
			{
			case 0:
				Header("Tema");
				Choice("Modo", new[] { "Oscuro", "Claro", "Según Windows" }, a.Mode, v => { a.Mode = v; Restyle(); });
				Choice("Skin", Theme.SkinNames, a.Skin, v => { a.Skin = v; Restyle(); });
				Choice("Contorno", new[] { "Ninguno", "Fino", "Grueso", "Degradado" }, a.Outline, v => { a.Outline = v; Restyle(); });
				Check("Esquinas redondeadas", a.RoundedWindow, v => { a.RoundedWindow = v; frmMain.frm.ApplyTheme(); });
				Header("Tamaño de la interfaz");
				Scale_();
				Header("Fondo y transparencia");
				Opacity_();
				Check("Desenfoque Aero detrás del fondo (experimental)", a.Aero, v => { a.Aero = v; frmMain.frm.ApplyTheme(); });
				Check("Fondo flotante: solo recuadros, sin fondo", a.Floating, v => { a.Floating = v; Restyle(); });
				Header("Elementos visibles");
				Check("Panel de Internet", a.ShowInternet, v => { a.ShowInternet = v; frmMain.frm.ApplyTheme(); });
				Check("Contadores Online / Offline", a.ShowFilterBar, v => { a.ShowFilterBar = v; frmMain.frm.ApplyTheme(); });
				Check("Barra inferior", a.ShowFooter, v => { a.ShowFooter = v; frmMain.frm.ApplyTheme(); });
				Check("IP pública y bandera (con Internet)", a.ShowPublicIp, v => { a.ShowPublicIp = v; if (v) PublicInfo.Refresh(); frmMain.frm.RequestRender(); });
				Choice("Vista de los equipos", frmMain.ViewNames, frmMain.ViewNames[frmMain.frm.ViewMode], v => frmMain.frm.SetView(Array.IndexOf(frmMain.ViewNames, v)));
				Choice("Indicador de estado", AppSettings.StatusStyleNames, AppSettings.StatusStyleNames[Math.Max(0, Math.Min(1, a.StatusStyle))], v => { a.StatusStyle = Math.Max(0, Array.IndexOf(AppSettings.StatusStyleNames, v)); frmMain.frm.RequestRender(); });
				Choice("Ordenar equipos por", frmMain.SortNames, frmMain.SortNames[frmMain.frm.SortMode], v => frmMain.frm.SetSort(Array.IndexOf(frmMain.SortNames, v)));
				break;
			case 1:
				Header("Equipos");
				Action_("Añadir nuevo dispositivo", Glyph.Login, () => frmMain.frm.ShowManager());
				Action_("Buscar equipos", Glyph.Search, () => Single.Show(() => new frmNewDevices()));
				Action_("Perfiles", Glyph.Rows, () => new frmProfile().ShowDialog());
				Header("Detección automática");
				Check("Seguir a cada equipo por su MAC si cambia de IP", a.FollowMac, v => { a.FollowMac = v; frmMain.frm.RestartScan(); });
				Check("Agregar las IP nuevas con la etiqueta «Nuevo»", a.AutoAddNew, v => { a.AutoAddNew = v; frmMain.frm.RestartScan(); });
				Note("Clic derecho sobre un equipo para editarlo. Los móviles con MAC aleatoria pueden aparecer como nuevos.");
				Header("Doble clic según el tipo de equipo");
				foreach (DeviceKind kind in new[] { DeviceKind.Windows, DeviceKind.Linux, DeviceKind.Router, DeviceKind.Camara, DeviceKind.Servidor, DeviceKind.NAS, DeviceKind.Impresora, DeviceKind.TV, DeviceKind.Android, DeviceKind.Apple, DeviceKind.Desconocido })
				{
					DeviceKind k = kind;
					string current = AppSettings.OpenNames[Math.Max(0, Array.IndexOf(AppSettings.OpenCodes, a.OpenFor(k)))];
					Choice(k == DeviceKind.Desconocido ? "Sin identificar" : DeviceKinds.Label(k), AppSettings.OpenNames, current, v => a.SetOpen(k, AppSettings.OpenCodes[Math.Max(0, Array.IndexOf(AppSettings.OpenNames, v))]));
				}
				Note("Es lo que hace el doble clic sobre cada equipo. En cada equipo se puede cambiar (clic derecho > Editar), por ejemplo para abrir Winbox en un MikroTik.");
				break;
			case 2:
				Header("Internet");
				Check("Avisar cuando haya conexión", a.NotifyInternetUp, v => a.NotifyInternetUp = v);
				Check("Avisar cuando se pierda", a.NotifyInternetDown, v => a.NotifyInternetDown = v);
				if (!a.IsWorld) Check(a.IsAlt ? "Avisar cuando el login esté disponible" : "Avisar cuando el portal ETECSA esté disponible", a.NotifyPortal, v => a.NotifyPortal = v);
				if (a.IsNauta)
				{
					Check("Reconectar automáticamente si vuelve la red sin Internet", a.AutoReconnect, v =>
					{
						a.AutoReconnect = v;
						if (!v) { CredentialVault.Forget(); return; }
						if (!CredentialVault.Exists)
						{
							MessageBox.Show(this, "Para reconectar solo hace falta una cuenta guardada con PIN. Pulse «Conectar», marque «Guardar usuario y contraseña con un PIN» e inicie sesión una vez.", Product.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
							return;
						}
						BeginInvoke((Action)(() => frmMain.frm.UnlockAccount(this)));
					});
					Note("Usa la cuenta guardada con PIN. La contraseña queda solo en memoria: al abrir la aplicación se pide el PIN una vez.");
					Note("No actúa si pulsó Desconectar y se detiene tras 3 intentos fallidos.");
				}
				Number("Recordar el tiempo conectado cada (min, 0 = no)", a.ReminderMinutes, 0, 600, v => a.ReminderMinutes = v);
				if (a.IsNauta) Number("Avisar si el saldo baja de (min, 0 = no)", a.LowBalanceMinutes, 0, 600, v => a.LowBalanceMinutes = v);
				Number("Tolerar cortes de hasta (segundos)", a.GraceSeconds, 2, 120, v => a.GraceSeconds = v);
				Number("Comprobar cada (segundos)", EtecsaPortal.Config.Seconds, 3, 300, v => { EtecsaPortal.Config.Seconds = v; SaveInternet(); });
				Field("Servidor para medir el ping de Internet", EtecsaPortal.Config.PingHost, v => { if (v.Length > 0) { EtecsaPortal.Config.PingHost = v; SaveInternet(); } });
				if (a.IsNauta)
				{
					Header("Cuenta del portal");
					Action_("Borrar la cuenta guardada con PIN", Glyph.Close, ForgetAccount);
				}
				Header("Dispositivos");
				Check("Avisar cuando un equipo se desconecte", a.NotifyDeviceDown, v => a.NotifyDeviceDown = v);
				Check("Avisar cuando un equipo vuelva", a.NotifyDeviceUp, v => a.NotifyDeviceUp = v);
				Number("Paquetes perdidos para marcar Offline", a.LossesToOffline, 1, 10, v => a.LossesToOffline = v);
				Check("Avisar de IP nuevas", a.WatchNew, v => { a.WatchNew = v; frmMain.frm.RestartScan(); });
				Number("Explorar la red cada (segundos)", a.ScanSeconds, 30, 3600, v => { a.ScanSeconds = v; frmMain.frm.RestartScan(); });
				Header("Forma del aviso");
				Check("Notificación de Windows", a.Balloon, v => a.Balloon = v);
				Check("Sonido", a.Sound, v => a.Sound = v);
				Check("Usar un sonido propio (.wav)", frmMain.CustomSound, v => frmMain.CustomSound = v);
				Action_(File.Exists(frmMain.CustomSoundPatch) ? Path.GetFileName(frmMain.CustomSoundPatch) : "Elegir archivo de sonido", Glyph.External, ChooseSound);
				Action_("Probar aviso", Glyph.Info, () => frmMain.frm.Alert("Aviso de prueba", Theme.Accent));
				break;
			case 3:
				Header("Región");
				WideChoice("¿Cómo se conecta a Internet?", AppSettings.RegionNames, AppSettings.RegionNames[Math.Max(0, Math.Min(2, a.Region))], v =>
				{
					a.Region = Math.Max(0, Array.IndexOf(AppSettings.RegionNames, v));
					frmMain.frm.RegionChanged();
					BeginInvoke((Action)(() => ShowPage(_page)));
				});
				if (a.IsNauta) Note("Se muestran Conectar, Portal web y Desconectar del portal de ETECSA (Nauta Hogar o WiFi ETECSA).");
				if (a.IsAlt)
				{
					Field("Dirección del login", a.AltUrl, v => { a.AltUrl = v; frmMain.frm.RegionChanged(); });
					Number("Puerto que se vigila", a.AltPort, 1, 65535, v => { a.AltPort = v; frmMain.frm.RegionChanged(); });
					Note("«Abrir el login» abre esa dirección. Se vigila ese puerto y se avisa cuando responde sin Internet.");
				}
				if (a.IsWorld) Note("Solo se vigila Internet: se avisa cuando se conecta o se pierde. Sin portal ni botones de acceso.");
				Header("Inicio y ventana");
				Check("Siempre en primer plano", a.AlwaysOnTop, v => frmMain.frm.SetAlwaysOnTop(v));
				Check("Iniciar oculto en la bandeja", a.StartHidden, v => a.StartHidden = v);
				Check("Iniciar con Windows", frmMain.LaunchWindowsStart, v => { frmMain.LaunchWindowsStart = v; frmMain.frm.ApplyStartup(); });
				Check("Al cerrar, seguir en la bandeja", frmMain.MinimizeWhenClose, v => frmMain.MinimizeWhenClose = v);
				Check("Colocar la ventana a la izquierda", frmMain.ShowInLeft, v => frmMain.frm.Maximize(v));
				Choice("Tecla para mostrar u ocultar", Enumerable.Range(1, 12).Select(i => "F" + i).ToArray(), frmMain.Key, v => frmMain.frm.ChangeKey(v));
				Header("Ping");
				Number("Tiempo de espera (ms)", frmMain.Timeout, 200, 20000, v => frmMain.Timeout = v);
				Number("TTL", frmMain.TTL, 64, 255, v => frmMain.TTL = v);
				Number("Tamaño del paquete (bytes)", frmMain.BufferSize, 1, 65000, v => frmMain.BufferSize = v);
				break;
			default:
				Header(Product.Name + " " + Product.Version);
				Note(Product.Author + "\n" + Product.Email);
				Action_("Abrir «Acerca de»", Glyph.Info, frmAboutBox.Display);
				break;
			}
			if (_cardTop.Count > 0) _cardEnd.Add(_y + 4);
			_body.AutoScrollMinSize = new Size(0, Theme.S(_y + 22));
			_body.Invalidate();
		}

		private static void Clear(Control parent)
		{
			foreach (Control c in parent.Controls.Cast<Control>().ToList()) c.Dispose();
		}

		private void Restyle()
		{
			frmMain.frm.ApplyTheme();
			// Se reconstruye la página después de que termine el evento del control.
			BeginInvoke((Action)(() => ShowPage(_page)));
		}

		private static void SaveInternet()
		{
			try { EtecsaPortal.SaveConfig(); }
			catch (Exception ex) { MessageBox.Show(ex.Message, Product.Name); }
		}

		private void ChooseSound()
		{
			using (OpenFileDialog d = new OpenFileDialog { Filter = "Sonido WAV|*.wav" })
			{
				if (d.ShowDialog(this) != DialogResult.OK) return;
				frmMain.CustomSoundPatch = d.FileName;
				frmMain.CustomSound = true;
				ShowPage(_page);
			}
		}

		private void PaintCards(object sender, PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
			int width = _body.ClientSize.Width - Theme.S(30);
			for (int i = 0; i < _cardTop.Count && i < _cardEnd.Count; i++)
			{
				RectangleF r = new RectangleF(Theme.S(8), Theme.S(_cardTop[i]) + _body.AutoScrollPosition.Y, width, Theme.S(_cardEnd[i] - _cardTop[i]));
				using (System.Drawing.Drawing2D.GraphicsPath path = Gfx.Path(r, Theme.S(12)))
				{
					using (SolidBrush fill = new SolidBrush(Theme.Card)) g.FillPath(fill, path);
					using (Pen edge = new Pen(Theme.Alpha(Theme.Muted, 38))) g.DrawPath(edge, path);
				}
			}
		}

		private T Add<T>(T control, int x, int width, int height) where T : Control
		{
			// Los controles se apoyan en la tarjeta; las cajas de entrada van un punto más oscuras.
			control.BackColor = control is ComboBox || control is TextBox || control is NumericUpDown ? Theme.Bar : Theme.Card;
			control.SetBounds(Theme.S(x), Theme.S(_y), Theme.S(width), Theme.S(height));
			_body.Controls.Add(control);
			return control;
		}

		private static readonly KeyValuePair<string, Glyph>[] HeaderIcons =
		{
			new KeyValuePair<string, Glyph>("Tema", Glyph.Palette), new KeyValuePair<string, Glyph>("Tamaño", Glyph.Layers),
			new KeyValuePair<string, Glyph>("Fondo", Glyph.Layers), new KeyValuePair<string, Glyph>("Elementos", Glyph.Eye),
			new KeyValuePair<string, Glyph>("Equipos", Glyph.Grid), new KeyValuePair<string, Glyph>("Detección", Glyph.Radar),
			new KeyValuePair<string, Glyph>("Doble clic", Glyph.Pointer), new KeyValuePair<string, Glyph>("Internet", Glyph.Globe),
			new KeyValuePair<string, Glyph>("Cuenta", Glyph.Login), new KeyValuePair<string, Glyph>("Dispositivos", Glyph.Radar),
			new KeyValuePair<string, Glyph>("Forma", Glyph.Bell), new KeyValuePair<string, Glyph>("Región", Glyph.Globe),
			new KeyValuePair<string, Glyph>("Acerca", Glyph.Info), new KeyValuePair<string, Glyph>("Inicio", Glyph.Gear),
			new KeyValuePair<string, Glyph>("Ping", Glyph.Pulse)
		};

		private void Header(string text)
		{
			if (_cardTop.Count > 0)
			{
				_cardEnd.Add(_y + 4);
				_y += 16;
			}
			_cardTop.Add(_y);
			_y += 10;
			Glyph glyph = Glyph.Dot;
			foreach (KeyValuePair<string, Glyph> h in HeaderIcons) if (text.StartsWith(h.Key, StringComparison.Ordinal)) { glyph = h.Value; break; }
			PictureBox icon = Add(new PictureBox { Image = Icons.Image(glyph, Theme.Accent, Theme.S(18)), SizeMode = PictureBoxSizeMode.CenterImage, BackColor = Color.Transparent }, 16, 20, 22);
			Add(new Label { Text = text, ForeColor = Theme.Accent, Font = new Font("Segoe UI", 9.5f * Theme.UiScale, FontStyle.Bold) }, 40, 340, 22);
			_y += 28;
		}

		private void Note(string text)
		{
			Add(new Label { Text = text, ForeColor = Theme.Muted }, 16, 370, 40);
			_y += 44;
		}

		private void Check(string text, bool value, Action<bool> change)
		{
			SwitchBox c = Add(new SwitchBox { Text = text, Checked = value, ForeColor = Theme.Text }, 18, 380, 24);
			c.CheckedChanged += (s, e) => { change(c.Checked); Persist(); };
			_y += 28;
		}

		private void Label_(string text)
		{
			Add(new Label { Text = text, ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleLeft }, 16, 240, 24);
		}

		private void Choice(string text, string[] options, string value, Action<string> change)
		{
			Label_(text);
			ComboBox box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Theme.Card, ForeColor = Theme.Text };
			box.Items.AddRange(options);
			box.SelectedItem = options.Contains(value) ? value : options[0];
			Add(box, 262, 128, 24);
			box.SelectedIndexChanged += (s, e) => { change((string)box.SelectedItem); Persist(); };
			_y += 30;
		}

		// Selector de ancho completo para opciones con nombres largos.
		private void WideChoice(string text, string[] options, string value, Action<string> change)
		{
			Label_(text);
			_y += 26;
			ComboBox box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Theme.Card, ForeColor = Theme.Text };
			box.Items.AddRange(options);
			box.SelectedItem = options.Contains(value) ? value : options[0];
			Add(box, 18, 368, 24);
			box.SelectedIndexChanged += (s, e) => { change((string)box.SelectedItem); Persist(); };
			_y += 32;
		}

		private void Number(string text, int value, int min, int max, Action<int> change)
		{
			Add(new Label { Text = text, ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleLeft }, 16, 292, 24);
			NumericUpDown n = Add(new NumericUpDown { Minimum = min, Maximum = max, BackColor = Theme.Card, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle }, 312, 78, 24);
			n.Value = Math.Max(min, Math.Min(max, value));
			n.ValueChanged += (s, e) => { change((int)n.Value); Persist(); };
			_y += 30;
		}

		private void Field(string text, string value, Action<string> change)
		{
			Label_(text);
			TextBox t = Add(new TextBox { Text = value, BackColor = Theme.Card, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle }, 262, 128, 24);
			t.Leave += (s, e) => { change(t.Text.Trim()); Persist(); };
			_y += 30;
		}

		// Escala de toda la aplicación: se aplica al soltar el deslizador.
		private void Scale_()
		{
			AppSettings a = AppSettings.Current;
			Label label = Add(new Label { ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleLeft }, 16, 150, 30);
			int current = Math.Max(50, Math.Min(150, a.UiScale));
			label.Text = "Escala: " + current + " %";
			label.Width = Theme.S(165);
			TrackBar bar = Add(new TrackBar { Minimum = 10, Maximum = 30, Value = current / 5, TickStyle = TickStyle.None, AutoSize = false, BackColor = Theme.Back }, 182, 208, 30);
			bar.ValueChanged += (s, e) => label.Text = "Escala: " + bar.Value * 5 + " %";
			EventHandler apply = (s, e) => { frmMain.frm.SetUiScale(bar.Value * 5); BeginInvoke((Action)(() => ShowPage(_page))); };
			bar.MouseUp += (s, e) => apply(s, e);
			bar.KeyUp += (s, e) => apply(s, e);
			_y += 36;
			Note("Útil en pantallas pequeñas: reduce toda la ventana. Entre 50 % y 150 %.");
		}

		private void Opacity_()
		{
			AppSettings a = AppSettings.Current;
			Label label = Add(new Label { ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleLeft }, 16, 150, 30);
			int current = Math.Max(15, Math.Min(100, a.BackgroundOpacity));
			label.Text = "Opacidad del fondo: " + current + " %";
			label.Width = Theme.S(165);
			TrackBar bar = Add(new TrackBar { Minimum = 15, Maximum = 100, Value = current, TickStyle = TickStyle.None, AutoSize = false, BackColor = Theme.Back }, 182, 208, 30);
			bar.MouseUp += (s, e) => Persist();
			bar.KeyUp += (s, e) => Persist();
			bar.ValueChanged += (s, e) =>
			{
				a.BackgroundOpacity = bar.Value;
				frmMain.frm.RequestRender();
				label.Text = "Opacidad del fondo: " + bar.Value + " %";
			};
			_y += 36;
		}

		private void ForgetAccount()
		{
			if (!CredentialVault.Exists) { MessageBox.Show(this, "No hay ninguna cuenta guardada.", Product.Name); return; }
			if (MessageBox.Show(this, "¿Borrar la cuenta guardada?", Product.Name, MessageBoxButtons.YesNo) == DialogResult.Yes) CredentialVault.Delete();
		}

		private void Action_(string text, Glyph glyph, Action action)
		{
			IconButton b = Add(new IconButton { Text = text, Glyph = glyph, Filled = true, BackColor = Theme.Back }, 16, 300, 32);
			b.Click += (s, e) => BeginInvoke(action);
			_y += 38;
		}
	}

	// Casilla con aspecto de interruptor, más limpia que el cuadro clásico.
	internal class SwitchBox : CheckBox
	{
		private float _t;
		private readonly Timer _timer = new Timer { Interval = 15 };

		public SwitchBox()
		{
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			Cursor = Cursors.Hand;
			_timer.Tick += (s, e) =>
			{
				float target = Checked ? 1f : 0f;
				_t += (target - _t) * 0.4f;
				if (Math.Abs(target - _t) < 0.02f) { _t = target; _timer.Stop(); }
				Invalidate();
			};
		}

		protected override void OnHandleCreated(EventArgs e)
		{
			_t = Checked ? 1f : 0f;
			base.OnHandleCreated(e);
		}

		protected override void OnCheckedChanged(EventArgs e)
		{
			_timer.Start();
			base.OnCheckedChanged(e);
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing) _timer.Dispose();
			base.Dispose(disposing);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
			g.Clear(BackColor);
			float pw = Theme.S(34), ph = Theme.S(18), py = (Height - ph) / 2f;
			using (System.Drawing.Drawing2D.GraphicsPath path = Theme.Rounded(new Rectangle(0, (int)py, (int)pw, (int)ph), (int)(ph / 2)))
			using (SolidBrush b = new SolidBrush(Anim.Mix(Anim.Mix(Theme.Back, Theme.Muted, 0.35f), Theme.Accent, _t))) g.FillPath(b, path);
			float kd = ph - Theme.S(4), kx = Theme.S(2) + _t * (pw - ph);
			using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, kx, py + Theme.S(2), kd, kd);
			using (SolidBrush b = new SolidBrush(ForeColor)) g.DrawString(Text, Font, b, new RectangleF(pw + Theme.S(10), 0, Width - pw - Theme.S(10), Height), new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });
		}
	}

	// Mueve la ventana sin bordes al arrastrar una zona libre.
	internal static class WindowDrag
	{
		[System.Runtime.InteropServices.DllImport("user32.dll")]
		private static extern bool ReleaseCapture();

		[System.Runtime.InteropServices.DllImport("user32.dll")]
		private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

		public static void Start(Control control)
		{
			Form form = control.FindForm();
			if (form == null) return;
			try
			{
				ReleaseCapture();
				SendMessage(form.Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
			}
			catch (Exception) { }
		}
	}

	// Barra lateral con la misma línea del instalador: degradado, logotipo y páginas con icono.
	internal class ConfigNav : Control
	{
		public string[] Titles = new string[0];
		public Glyph[] Icons_ = new Glyph[0];
		public int Page;
		public event Action<int> Picked;
		private int _hover = -1;

		public ConfigNav()
		{
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
		}

		private Rectangle Item(int i)
		{
			return new Rectangle(Theme.S(12), Theme.S(116) + i * Theme.S(46), Width - Theme.S(24), Theme.S(38));
		}

		private int At(Point p)
		{
			for (int i = 0; i < Titles.Length; i++) if (Item(i).Contains(p)) return i;
			return -1;
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			int h = At(e.Location);
			if (h != _hover) { _hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
			base.OnMouseMove(e);
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			_hover = -1;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			int i = At(e.Location);
			if (i >= 0) { if (Picked != null) Picked(i); }
			else WindowDrag.Start(this);
			base.OnMouseDown(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
			using (System.Drawing.Drawing2D.LinearGradientBrush back = new System.Drawing.Drawing2D.LinearGradientBrush(ClientRectangle, Color.FromArgb(30, 42, 86), Color.FromArgb(13, 17, 28), 70f)) g.FillRectangle(back, ClientRectangle);
			using (System.Drawing.Drawing2D.GraphicsPath halo = new System.Drawing.Drawing2D.GraphicsPath())
			{
				halo.AddEllipse(-Theme.S(90), Height - Theme.S(180), Theme.S(280), Theme.S(280));
				using (System.Drawing.Drawing2D.PathGradientBrush glow = new System.Drawing.Drawing2D.PathGradientBrush(halo) { CenterColor = Color.FromArgb(70, 124, 92, 246), SurroundColors = new[] { Color.FromArgb(0, 124, 92, 246) } }) g.FillPath(glow, halo);
			}
			Product.DrawMark(g, new RectangleF(Theme.S(18), Theme.S(22), Theme.S(40), Theme.S(40)));
			Gfx.Text(g, Product.Name, Gfx.Font(13f, FontStyle.Bold), Color.White, new RectangleF(Theme.S(64), Theme.S(20), Width - Theme.S(68), Theme.S(26)));
			Gfx.Text(g, "Versión " + Product.Version, Gfx.Font(8f), Color.FromArgb(180, 194, 222), new RectangleF(Theme.S(65), Theme.S(44), Width - Theme.S(70), Theme.S(18)));
			Gfx.Text(g, "CONFIGURACIÓN", Gfx.Font(7.5f, FontStyle.Bold), Color.FromArgb(130, 148, 186), new RectangleF(Theme.S(22), Theme.S(90), Width, Theme.S(18)));
			for (int i = 0; i < Titles.Length; i++)
			{
				Rectangle r = Item(i);
				bool on = i == Page;
				if (on || i == _hover) Gfx.Fill(g, r, Theme.S(10), on ? Color.FromArgb(70, 59, 135, 250) : Color.FromArgb(22, 255, 255, 255));
				if (on) Gfx.Fill(g, new RectangleF(r.X + Theme.S(2), r.Y + Theme.S(10), Theme.S(3), r.Height - Theme.S(20)), Theme.S(1), Color.FromArgb(96, 165, 250));
				Color ink = on ? Color.White : Color.FromArgb(178, 190, 214);
				Icons.Draw(g, Icons_[i], new RectangleF(r.X + Theme.S(14), r.Y + (r.Height - Theme.S(18)) / 2f, Theme.S(18), Theme.S(18)), ink);
				Gfx.Text(g, Titles[i], Gfx.Font(9.5f, on ? FontStyle.Bold : FontStyle.Regular), ink, new RectangleF(r.X + Theme.S(42), r.Y, r.Width - Theme.S(44), r.Height));
			}
		}
	}

	// Título de la página y botón de cierre.
	internal class ConfigHeader : Control
	{
		public string Title = "", Hint = "";
		public event Action CloseClicked;
		private bool _hover;

		public ConfigHeader()
		{
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
		}

		private Rectangle CloseArea { get { return new Rectangle(Width - Theme.S(42), Theme.S(12), Theme.S(30), Theme.S(30)); } }

		protected override void OnMouseMove(MouseEventArgs e)
		{
			bool h = CloseArea.Contains(e.Location);
			if (h != _hover) { _hover = h; Cursor = h ? Cursors.Hand : Cursors.Default; Invalidate(); }
			base.OnMouseMove(e);
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			_hover = false;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			if (CloseArea.Contains(e.Location)) { if (CloseClicked != null) CloseClicked(); }
			else WindowDrag.Start(this);
			base.OnMouseDown(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
			g.Clear(BackColor);
			Gfx.Text(g, Title, Gfx.Font(17f, FontStyle.Bold), Theme.Text, new RectangleF(Theme.S(14), Theme.S(10), Width - Theme.S(70), Theme.S(32)));
			Gfx.Text(g, Hint, Gfx.Font(8.5f), Theme.Muted, new RectangleF(Theme.S(16), Theme.S(42), Width - Theme.S(30), Theme.S(20)));
			Rectangle c = CloseArea;
			if (_hover) using (SolidBrush b = new SolidBrush(Color.FromArgb(200, 232, 72, 85))) g.FillEllipse(b, c);
			Icons.Draw(g, Glyph.Close, new RectangleF(c.X + Theme.S(6), c.Y + Theme.S(6), Theme.S(18), Theme.S(18)), _hover ? Color.White : Theme.Muted);
		}
	}
}
