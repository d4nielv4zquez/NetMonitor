using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using NetMonitor.Properties;

namespace NetMonitor
{
	public class DeviceBox : UserControl
	{
		private static readonly Random Jitter = new Random();

		private readonly Timer _timer = new Timer();

		private Device _device;

		private bool _busy;

				private bool _everChecked;

		private int _replyTtl;

		private float _flash;

		// Color del estado con transición suave y onda de luz al cambiar entre Online y Offline.
		private Color _from = Color.Gray, _to = Color.Gray;
		private float _k = 1f, _wave = 1f;
		private bool _colorInit;

		// Verdadero cuando ya hay un primer estado fiable: antes no se avisa.
		private bool _confirmed;

		private float _appear = 1f;

		private bool _macChecked;

		private DateTime _macAt;

		// MAC de otro equipo que ahora ocupa esta IP (null si todo coincide).
		public string ForeignMac { get; private set; }

		public bool IsNew { get; set; }

		// En vista compacta, un clic despliega la tarjeta.
		public bool Expanded { get; set; }

		// Posición animada dentro de la lista, la gestiona la ventana principal.
		public RectangleF Current;
		public Rectangle Target;
		public bool Shown;

		public float Fade { get { return _appear; } }

		public new void Invalidate()
		{
			if (frmMain.frm != null) frmMain.frm.RequestRender();
		}

		public void Relocate(string ip)
		{
			string mac = MAC;
			IpName = ip;
			MAC = mac;
			ConsecutivePacketsLost = 0;
			if (_device != null) _device.Ip = ip;
			_timer.Interval = 100;
			Invalidate();
		}

		public void AcceptCurrentMac()
		{
			if (ForeignMac == null) return;
			MAC = ForeignMac;
			ForeignMac = null;
			_macChecked = false;
			if (frmMain.frm != null) frmMain.frm.RequestSave();
			Invalidate();
		}

		// Avanza las transiciones; devuelve true mientras quede animación.
		public bool Animate()
		{
			bool moving = false;
			if (_k < 1f) { _k = Math.Min(1f, _k + 0.05f); moving = true; }
			if (_wave < 1f) { _wave = Math.Min(1f, _wave + 0.022f); moving = true; }
			if (_flash <= 0f && _appear >= 1f && !moving) return false;
			_flash = Math.Max(0f, _flash - 0.035f);
			_appear = Math.Min(1f, _appear + 0.09f);
			Invalidate();
			return true;
		}

		public void Appear()
		{
			_appear = 0f;
			if (frmMain.frm != null) frmMain.frm.StartAnimation();
		}

		public Dictionary<int, int> Values;

		public readonly TimeSpan[] _statusDurations = new TimeSpan[2];

		public DateTime _statusReachedAt = DateTime.Now;

		public static bool Compact { get; set; }

		// Vista de cuadros: cada equipo es un recuadro pequeño con su icono.
		public static bool Tiles { get; set; }

		// Cuadros mini: solo el icono del equipo y el indicador de estado.
		public static bool Mini { get; set; }

		// Contenedor de la imagen: otras ventanas leen Avatar.Image.
		public PictureBox Avatar = new PictureBox();

		public string HostName { get; set; }
		public bool AlertOnConnect { get; set; }
		public bool AlertOnDisconnect { get; set; }
		public bool CustomAvatar { get; set; }
		public string Port { get; set; }
		public string MAC { get; set; }
		public bool Running { get; set; }
		public bool DuplicateIp { get; set; }
		public DeviceKind Kind { get; set; }

		// Lugar en el orden manual (0 = sin colocar).
		public int Position { get; set; }
		// Doble clic de este equipo: vacío = según su tipo; web, smb, rdp, winbox, app o none.
		public string OpenMode { get; set; }
		// Solo los equipos que estuvieron en línea y luego cayeron cuentan el tiempo sin conexión.
		private bool _everOnline;
		public int SentPackets { get; set; }
		public int ReceivedPackets { get; set; }
		public int LostPackets { get; set; }
		public int ConsecutivePacketsLost { get; set; }
		public int ConsecutivePacketsLostReceived;
		public bool LastPacketLost { get; set; }
		public long CurrentResponseTime;
		public long MinResponseTime = long.MaxValue;
		public long MaxResponseTime;
		public long TotalResponseTime;
		public DateTime StartTime { get; set; }
		public IPAddress RemoteAddress { get; set; }
		public string OpcionalLocation { get; set; }
		public int Orden { get; set; }
		public string Ping { get; set; }

		private ConnectionStatus _status = ConnectionStatus.Offline;

		public ConnectionStatus Status
		{
			get { return _status; }
			set
			{
				if (_status != value)
				{
					DateTime now = DateTime.Now;
					_statusDurations[(int)_status] += now - _statusReachedAt;
					_statusReachedAt = now;
					_status = value;
					if (value == ConnectionStatus.Online) _everOnline = true;
					if (SentPackets > 1)
					{
						_flash = 1f;
						_wave = 0f;
						if (frmMain.frm != null) frmMain.frm.StartAnimation();
					}
					if (!CustomAvatar && !isWeb)
					{
						SetAvatar(value == ConnectionStatus.Online ? Resources.OnlinePC : Resources.OfflinePC);
					}
					Invalidate();
					if (frmMain.frm != null)
					{
						frmMain.frm.DeviceStateChanged();
						if (_confirmed) frmMain.frm.DeviceEvent(this, value == ConnectionStatus.Online);
					}
				}
			}
		}

		public Device Device
		{
			get { return _device; }
			set
			{
				_device = value;
				if (value == null) return;
				BoxName = value.Name;
				IpName = value.Ip;
				isWeb = value.TCP;
				base.Name = value.Orden.ToString();
				Port = value.Port.ToString();
				Interval = value.Interval;
				OpcionalLocation = value.OpcionalLocation;
				Orden = value.Orden;
				CircularAvatar = value.CircularAvatar;
				Kind = DeviceKinds.Parse(value.Tipo);
				OpenMode = value.Abrir ?? "";
				Position = value.Pos;
				MAC = value.Mac ?? "";
				IsNew = value.Nuevo;
			}
		}

		private int _interval;

		public int Interval
		{
			get { return _interval <= 0 ? 1 : _interval; }
			set { _interval = value; }
		}

		private string _boxName;

		public string BoxName
		{
			get { return _boxName; }
			set { _boxName = value; Invalidate(); }
		}

		private string _ipName;

		public string IpName
		{
			get { return _ipName; }
			set { if (_ipName != value) { if (_ipName != null) MAC = ""; _macChecked = false; _replyTtl = 0; ForeignMac = null; } _ipName = value; Invalidate(); }
		}

		private bool _circular;

		public bool CircularAvatar
		{
			get { return _circular; }
			set { _circular = value; Invalidate(); }
		}

		private Image _boxImage;

		public Image BoxImage
		{
			get { return _boxImage; }
			set { _boxImage = value; Invalidate(); }
		}

		private bool _isWeb;

		public bool isWeb
		{
			get { return _isWeb; }
			set
			{
				_isWeb = value;
				SetAvatar(value ? Resources.glob_v2 : Resources.NeutralPC);
			}
		}

		public string OnlineStatusDuration { get { return DurationToString(GetStatusDuration(ConnectionStatus.Online)); } }

		public string OfflineStatusDuration { get { return DurationToString(GetStatusDuration(ConnectionStatus.Offline)); } }

		public DeviceBox()
		{
			Values = Enumerable.Range(1, 30).ToDictionary(i => i, i => 0);
			StartTime = DateTime.Now;
			_timer.Tick += async (s, e) => await PingOnce();
		}

		private bool _started;

		// Se inicia al añadirse a la lista, aunque un filtro la mantenga oculta.
		protected override void OnParentChanged(EventArgs e)
		{
			base.OnParentChanged(e);
			if (_started || Parent == null) return;
			_started = true;
			string file = DeviceManager.GetAvatarFromOrden(base.Name);
			if (File.Exists(file))
			{
				Image img = DeviceManager.GetDeviceImage(this);
				if (img != null) SetAvatar(img, true);
			}
			// Arranque escalonado para no lanzar todos los ping a la vez.
			_timer.Interval = Jitter.Next(50, 900);
			_timer.Start();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				_timer.Dispose();
			}
			base.Dispose(disposing);
		}

		private async Task PingOnce()
		{
			if (_busy) return;
			_busy = true;
			_timer.Stop();
			try
			{
				string target = IpName;
				IPAddress address;
				long time = -1;
				int ttl = 0;
				string mac = null;
				if (modCommon.IsValidIp(target) && IPAddress.TryParse(target, out address))
				{
					int port;
					int.TryParse(Port, out port);
					int timeout = frmMain.Timeout > 0 ? frmMain.Timeout : 2000;
					if (isWeb && port > 0 && port <= 65535)
					{
						time = await TcpProbe(address, port, timeout);
					}
					else
					{
						try
						{
							using (Ping ping = new Ping())
							{
								byte[] data = new byte[Math.Max(1, Math.Min(frmMain.BufferSize, 65000))];
								PingReply reply = await ping.SendPingAsync(address, timeout, data, new PingOptions(Math.Max(64, Math.Min(frmMain.TTL, 255)), false));
								if (reply.Status == IPStatus.Success)
								{
									time = reply.RoundtripTime;
									if (reply.Options != null) ttl = reply.Options.Ttl;
								}
							}
						}
						catch (PingException) { }
					}
					// La MAC se revisa periódicamente: otra máquina puede tomar la misma IP.
					if (time >= 0 && NetworkWatcher.IsLan(target) && (!_macChecked || DateTime.UtcNow - _macAt > TimeSpan.FromSeconds(ForeignMac == null ? 30 : 10)))
					{
						mac = await Task.Run(() => LookupMac(address));
						_macChecked = true;
						_macAt = DateTime.UtcNow;
					}
					if (time >= 0) RemoteAddress = address;
				}
				if (IsDisposed || target != IpName) return;
				mac = DeviceTracker.Normalize(mac);
				if (mac.Length > 0)
				{
					string known = DeviceTracker.Normalize(MAC);
					if (known.Length > 0 && known != mac && AppSettings.Current.FollowMac)
					{
						if (ForeignMac == null) ConsecutivePacketsLost = Math.Max(ConsecutivePacketsLost, AppSettings.Current.LossesToOffline);
						ForeignMac = mac;
					}
					else
					{
						ForeignMac = null;
						if (MAC != mac)
						{
							MAC = mac;
							if (frmMain.frm != null) frmMain.frm.RequestSave();
						}
					}
				}
				if (ttl > 0) _replyTtl = ttl;
				if (time >= 0 && ForeignMac == null) Received(time); else Lost();
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex);
				if (!IsDisposed) Lost();
			}
			finally
			{
				_busy = false;
				if (!IsDisposed)
				{
					_timer.Interval = (int)Math.Min((long)Interval * 1000, int.MaxValue);
					_timer.Start();
				}
			}
		}

		private static string LookupMac(IPAddress address)
		{
			// El propio equipo no responde por ARP: se toma la MAC de su adaptador.
			foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
			{
				if (n.GetIPProperties().UnicastAddresses.Any(a => a.Address.Equals(address)))
				{
					byte[] own = n.GetPhysicalAddress().GetAddressBytes();
					if (own.Length == 6) return BitConverter.ToString(own).Replace('-', ':');
				}
			}
			return modCommon.GetMacAddress(address);
		}

		private static async Task<long> TcpProbe(IPAddress address, int port, int timeout)
		{
			using (TcpClient client = new TcpClient(address.AddressFamily))
			{
				Stopwatch watch = Stopwatch.StartNew();
				Task connect = client.ConnectAsync(address, port);
				if (await Task.WhenAny(connect, Task.Delay(timeout)) != connect || connect.IsFaulted || connect.IsCanceled)
				{
					// Se observa la excepción de un intento que termine tarde.
					var ignored = connect.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
					return -1;
				}
				return watch.ElapsedMilliseconds;
			}
		}

		private void Received(long time)
		{
			_everChecked = true;
			SentPackets++;
			ReceivedPackets++;
			ConsecutivePacketsLost = 0;
			LastPacketLost = false;
			TotalResponseTime += time;
			CurrentResponseTime = time;
			MaxResponseTime = Math.Max(MaxResponseTime, time);
			MinResponseTime = Math.Min(MinResponseTime, time);
			Ping = time + " ms";
			AddValue((int)time);
			Status = ConnectionStatus.Online;
			_confirmed = true;
			if (AlertOnConnect) ShowAlert();
			Invalidate();
		}

		private void Lost()
		{
			_everChecked = true;
			SentPackets++;
			LostPackets++;
			ConsecutivePacketsLost++;
			LastPacketLost = true;
			AddValue(200);
			// Un único paquete perdido no marca el equipo como caído.
			if (ConsecutivePacketsLost >= AppSettings.Current.LossesToOffline)
			{
				Status = ConnectionStatus.Offline;
				if (AlertOnDisconnect) ShowAlert();
				_confirmed = true;
			}
			Invalidate();
		}

		private void ShowAlert()
		{
			new frmAlert(this).Show();
		}

		private void AddValue(int value)
		{
			for (int i = 1; i < 30; i++) Values[i] = Values[i + 1];
			Values[30] = value;
		}

		public TimeSpan GetStatusDuration(ConnectionStatus status)
		{
			TimeSpan result = _statusDurations[(int)status];
			if (_status == status) result += DateTime.Now - _statusReachedAt;
			return result;
		}

		private static string ShortSpan(TimeSpan d)
		{
			if (d.TotalDays >= 1) return (int)d.TotalDays + " d";
			if (d.TotalHours >= 1) return (int)d.TotalHours + " h";
			return (int)d.TotalMinutes + " min";
		}

		private static string DurationToString(TimeSpan d)
		{
			StringBuilder b = new StringBuilder();
			if (d.Days > 0) b.Append(d.Days).Append(d.Days > 1 ? " days " : " day ");
			b.AppendFormat("{0:d2} : {1:d2} : {2:d2}", d.Hours, d.Minutes, d.Seconds);
			return b.ToString();
		}

		public void SetAvatar(Image image, bool Custom = false)
		{
			if (!Custom && CustomAvatar) return;
			if (Custom) CustomAvatar = true;
			Avatar.Image = image;
			BoxImage = image;
		}

		public void ClearAlerts()
		{
			AlertOnDisconnect = false;
			AlertOnConnect = false;
		}

		public DeviceKind EffectiveKind(out bool estimated)
		{
			estimated = false;
			if (Kind != DeviceKind.Auto) return Kind;
			return DeviceKinds.Detect(BoxName, IpName, _replyTtl, out estimated);
		}

		private string KindText()
		{
			bool estimated;
			DeviceKind kind = EffectiveKind(out estimated);
			return DeviceKinds.Label(kind) + (estimated ? " (TTL)" : "");
		}

		public bool Full { get { return !Compact || Expanded; } }

		public int CardHeight { get { return Theme.S(Full ? 86 : 50); } }

		public void Render(Graphics g, RectangleF r, bool hover)
		{
			bool online = Status == ConnectionStatus.Online;
			Color state = ShownColor(!_everChecked ? Theme.Muted : ForeignMac != null ? Theme.Warning : !online ? Theme.Offline : LastPacketLost || CurrentResponseTime > 100 ? Theme.Warning : Theme.Online);
			float fade = Anim.EaseOut(_appear);
			Color back = Anim.Mix(hover ? Theme.CardHover : Theme.Card, state, 0.30f * _flash);
			Gfx.Card(g, r, Theme.S(14), Theme.Alpha(back, (int)(Theme.CardAlpha * fade)), fade);
			PaintState(g, r, state, fade, online);
			if (_appear < 0.35f) return;
			if (Tiles)
			{
				if (Mini) RenderMini(g, r, online, state, back);
				else RenderTile(g, r, online, state, back);
				return;
			}
			GraphicsState saved = g.Save();
			g.SetClip(r, CombineMode.Intersect);

			float full = Theme.S(50), tall = Theme.S(86);
			float grow = Math.Max(0f, Math.Min(1f, (r.Height - full) / (tall - full)));
			int avatar = (int)Math.Round(Theme.S(32) + (Theme.S(46) - Theme.S(32)) * grow);
			Rectangle ar = new Rectangle((int)r.X + Theme.S(12), (int)(r.Y + (r.Height - avatar) / 2), avatar, avatar);
			bool estimated;
			DeviceKind kind = EffectiveKind(out estimated);
			if (CustomAvatar && BoxImage != null)
			{
				g.DrawImage(AvatarRenderer.Get(BoxImage, avatar, CircularAvatar || BoxImage.Width == BoxImage.Height), ar);
				int badge = Theme.S(grow > 0.5f ? 17 : 14);
				DeviceKinds.DrawBadge(g, new Rectangle(ar.Right - badge + Theme.S(4), ar.Bottom - badge + Theme.S(3), badge, badge), kind, back);
			}
			else
			{
				// Sin foto propia: icono vectorial del tipo de equipo.
				DeviceKinds.DrawBadge(g, ar, kind, back);
			}

			float x = r.X + Theme.S(12) + Theme.S(46) * (0.7f + 0.3f * grow) + Theme.S(12);
			float right = r.Right - Theme.S(11);
			string latency = LatencyText(online);
			Font title = Gfx.Font(9.25f, FontStyle.Bold), small = Gfx.Font(8f), pill = Gfx.Font(7.5f, FontStyle.Bold);
			float line = Theme.S(16);
			float block = Theme.S(18) + line * (1 + 2 * grow);
			float top = r.Y + (r.Height - block) / 2;
			bool dotMode = AppSettings.Current.StatusStyle == 1;
			float tagWidth = Gfx.Width(g, latency, pill) + Theme.S(16) + (dotMode ? Theme.S(13) : 0);
			RectangleF tag = new RectangleF(right - tagWidth, top, tagWidth, Theme.S(18));
			PaintLatency(g, r, tag, latency, pill, state, online, dotMode, true);

			if (IsNew)
			{
				// Un equipo nuevo ya se identifica por su IP: solo se muestra la etiqueta.
				float chip = Gfx.Width(g, "NUEVO", pill) + Theme.S(12);
				RectangleF n = new RectangleF(x, top + Theme.S(2), chip, Theme.S(14));
				Gfx.Fill(g, n, n.Height / 2, Theme.Accent);
				Gfx.Text(g, "NUEVO", pill, Color.White, n, StringAlignment.Center);
			}
			else
			{
				Gfx.Text(g, BoxName, title, Theme.Text, new RectangleF(x, top, Math.Max(0, tag.Left - x - Theme.S(6)), Theme.S(18)));
			}
			float y = top + Theme.S(18);
			string address = IpName + (isWeb ? ":" + Port : "") + (DuplicateIp ? "  ⚠ repetida" : "");
			Gfx.Text(g, address, small, DuplicateIp ? Theme.Warning : Theme.Muted, new RectangleF(x, y, right - x, line));
			if (grow > 0.05f)
			{
				y += line;
				string mac = !string.IsNullOrEmpty(MAC) ? MAC : NetworkWatcher.IsLan(IpName) ? "—" : "no disponible (fuera de la LAN)";
				Gfx.Text(g, ForeignMac != null ? "Ahora responde " + ForeignMac : "MAC " + mac, small, ForeignMac != null ? Theme.Warning : Theme.Muted, new RectangleF(x, y, right - x, line));
				y += line;
				float graph = Theme.S(48);
				int loss = SentPackets == 0 ? 0 : (int)Math.Round(100.0 * LostPackets / SentPackets);
				string info = KindText();
				if (loss > 0) info += " · " + loss + "% pérd.";
				Gfx.Text(g, info, small, Theme.Muted, new RectangleF(x, y, right - graph - x - Theme.S(4), line));
				DrawHistory(g, new Rectangle((int)(right - graph), (int)y + Theme.S(2), (int)graph, (int)line - Theme.S(4)));
			}
			g.Restore(saved);
		}

		// Color que se ve ahora: pasa poco a poco al nuevo estado en lugar de saltar.
		private Color ShownColor(Color target)
		{
			if (!_colorInit)
			{
				_from = _to = target;
				_k = 1f;
				_colorInit = true;
			}
			else if (target.ToArgb() != _to.ToArgb())
			{
				_from = _k >= 1f ? _to : Anim.Mix(_from, _to, Anim.EaseOut(_k));
				_to = target;
				_k = 0f;
				if (frmMain.frm != null) frmMain.frm.StartAnimation();
			}
			return _k >= 1f ? _to : Anim.Mix(_from, _to, Anim.EaseOut(_k));
		}

		// Etiqueta de latencia unificada con el indicador: «● 12 ms» en verde, ámbar con latencia alta
		// o «● Offline» en rojo. Al cambiar de estado el color pasa poco a poco, el texto entra deslizándose,
		// la etiqueta destella y del punto salen ondas.
		private void PaintLatency(Graphics g, RectangleF card, RectangleF slot, string text, Font font, Color c, bool online, bool dotMode, bool background)
		{
			float pulse = _wave < 1f ? 1f - Anim.EaseOut(_wave) : 0f;
			float e = _wave < 1f ? Anim.EaseOut(_wave) : 1f;
			if (background)
			{
				Gfx.Fill(g, slot, slot.Height / 2, Theme.Alpha(c, Math.Min(255, (int)(38 + 70 * pulse))));
				if (pulse > 0.02f)
					using (GraphicsPath edge = Gfx.Path(slot, slot.Height / 2))
					using (Pen pen = new Pen(Theme.Alpha(c, (int)(190 * pulse)), 1.4f)) g.DrawPath(pen, edge);
			}
			float textLeft = slot.X;
			if (dotMode)
			{
				float d = Theme.S(7) * (_wave < 1f ? 1f + 0.55f * (float)Math.Sin(Math.PI * Math.Min(1f, _wave * 1.5f)) : 1f);
				float cx = slot.X + Theme.S(background ? 11 : 6), cy = slot.Y + slot.Height / 2f;
				GraphicsState saved = g.Save();
				using (GraphicsPath clip = Gfx.Path(card, Theme.S(14))) g.SetClip(clip, CombineMode.Intersect);
				if (_everChecked && online)
					using (SolidBrush glow = new SolidBrush(Theme.Alpha(c, 60))) g.FillEllipse(glow, cx - d * 1.1f, cy - d * 1.1f, d * 2.2f, d * 2.2f);
				if (_wave < 1f)
				{
					for (int i = 0; i < 2; i++)
					{
						float t = Math.Max(0f, Math.Min(1f, (_wave - i * 0.18f) / (1f - i * 0.18f)));
						if (t <= 0f || t >= 1f) continue;
						float rad = d / 2f + Theme.S(30) * Anim.EaseOut(t);
						using (Pen pen = new Pen(Theme.Alpha(c, (int)(200 * (1f - t))), 2f)) g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2, rad * 2);
					}
				}
				using (SolidBrush fill = new SolidBrush(c)) g.FillEllipse(fill, cx - d / 2f, cy - d / 2f, d, d);
				g.Restore(saved);
				textLeft = slot.X + Theme.S(background ? 14 : 12);
			}
			RectangleF area = new RectangleF(textLeft, slot.Y + (1f - e) * Theme.S(4), slot.Right - textLeft - (background ? Theme.S(2) : 0), slot.Height);
			Gfx.Text(g, text, font, Theme.Alpha(c, (int)(255 * (0.25f + 0.75f * e))), area, StringAlignment.Center);
		}

		// Variante «punto de color»: insignia en la esquina del icono; al cambiar de estado
		// el punto crece, cambia de color poco a poco y lanza ondas.
		private void PaintDot(Graphics g, RectangleF card, Rectangle ar, Color c, bool online)
		{
			if (AppSettings.Current.StatusStyle != 1) return;
			// En el borde derecho de la tarjeta, sin tocar el icono del equipo.
			float d = Theme.S(Mini ? 9 : Tiles ? 11 : 12);
			float cx = Mini ? card.Right - Theme.S(10) : Tiles ? card.Right - Theme.S(14) : card.Right - Theme.S(16);
			float cy = Mini ? card.Y + Theme.S(10) : Tiles ? card.Y + Theme.S(14) : card.Y + card.Height / 2f;
			float scale = _wave < 1f ? 1f + 0.6f * (float)Math.Sin(Math.PI * Math.Min(1f, _wave * 1.5f)) : 1f;
			float rr = d * scale / 2;
			GraphicsState saved = g.Save();
			using (GraphicsPath clip = Gfx.Path(card, Theme.S(14))) g.SetClip(clip, CombineMode.Intersect);
			if (_everChecked && online)
				using (SolidBrush glow = new SolidBrush(Theme.Alpha(c, 58))) g.FillEllipse(glow, cx - rr * 1.9f, cy - rr * 1.9f, rr * 3.8f, rr * 3.8f);
			if (_wave < 1f)
			{
				for (int i = 0; i < 2; i++)
				{
					float t = Math.Max(0f, Math.Min(1f, (_wave - i * 0.18f) / (1f - i * 0.18f)));
					if (t <= 0f || t >= 1f) continue;
					float rad = rr + Theme.S(28) * Anim.EaseOut(t);
					using (Pen pen = new Pen(Theme.Alpha(c, (int)(200 * (1f - t))), 2f)) g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2, rad * 2);
				}
			}
			using (SolidBrush ring = new SolidBrush(Theme.Alpha(Theme.Card, 255))) g.FillEllipse(ring, cx - rr - 2, cy - rr - 2, (rr + 2) * 2, (rr + 2) * 2);
			using (SolidBrush fill = new SolidBrush(c)) g.FillEllipse(fill, cx - rr, cy - rr, rr * 2, rr * 2);
			g.Restore(saved);
		}

		// El recuadro entero muestra el estado: tinte, borde y, al cambiar, onda de luz y anillo.
		private void PaintState(Graphics g, RectangleF r, Color c, float fade, bool online)
		{
			if (r.Width < 8 || r.Height < 8 || fade <= 0f || AppSettings.Current.StatusStyle == 1) return;
			float radius = Theme.S(14);
			bool known = _everChecked;
			float light = Theme.Light ? 1.4f : 1f;
			int top = known ? (int)((online ? 38 : 52) * light * fade) : 0;
			int bottom = known ? (int)((online ? 9 : 16) * light * fade) : 0;
			float pulse = _wave < 1f ? 1f - Anim.EaseOut(_wave) : 0f;
			using (GraphicsPath body = Gfx.Path(r, radius))
			{
				if (top > 0)
					using (LinearGradientBrush tint = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Theme.Alpha(c, Math.Min(255, top)), Theme.Alpha(c, Math.Min(255, bottom)), 35f)) g.FillPath(tint, body);
				int edgeAlpha = Math.Min(255, (int)((known ? (online ? 110 : 160) : 36) * fade + 110 * pulse));
				using (GraphicsPath edge = Gfx.Path(new RectangleF(r.X + 0.6f, r.Y + 0.6f, r.Width - 1.2f, r.Height - 1.2f), radius))
				using (Pen pen = new Pen(Theme.Alpha(c, edgeAlpha), 1.2f + 1.8f * pulse)) g.DrawPath(pen, edge);
				if (_wave >= 1f) return;
				GraphicsState saved = g.Save();
				g.SetClip(body, CombineMode.Intersect);
				float t = Anim.EaseOut(_wave);
				// Onda de luz que cruza el recuadro de izquierda a derecha.
				float width = r.Width * 0.55f, x0 = r.X - width + (r.Width + width) * t;
				using (LinearGradientBrush sheen = new LinearGradientBrush(new RectangleF(x0, r.Y, width, r.Height), Color.White, Color.White, LinearGradientMode.Horizontal))
				{
					Color glow = Theme.Alpha(Anim.Mix(Color.White, c, 0.45f), (int)(92 * pulse + 14));
					sheen.InterpolationColors = new ColorBlend(3) { Colors = new[] { Theme.Alpha(glow, 0), glow, Theme.Alpha(glow, 0) }, Positions = new[] { 0f, 0.5f, 1f } };
					g.FillRectangle(sheen, x0, r.Y, width, r.Height);
				}
				// Anillo que se abre desde el icono.
				float cx = Tiles ? r.X + r.Width / 2 : r.X + Theme.S(35), cy = Tiles ? r.Y + Theme.S(30) : r.Y + r.Height / 2;
				float ring = Theme.S(14) + t * Math.Max(r.Width, r.Height) * 0.62f;
				using (Pen pen = new Pen(Theme.Alpha(c, (int)(170 * pulse)), 2f)) g.DrawEllipse(pen, cx - ring, cy - ring, ring * 2, ring * 2);
				g.Restore(saved);
			}
		}

		private string LatencyText(bool online)
		{
			if (!_everChecked) return "…";
			if (ForeignMac != null) return "IP ocupada";
			if (online) return Ping;
			// Cuánto lleva caído: un vistazo basta para saber si es un corte reciente o largo.
			if (!_everOnline) return "Offline";
			TimeSpan down = DateTime.Now - _statusReachedAt;
			return down.TotalMinutes >= 1 ? "Offline · " + ShortSpan(down) : "Offline";
		}

		private void RenderMini(Graphics g, RectangleF r, bool online, Color state, Color back)
		{
			GraphicsState saved = g.Save();
			g.SetClip(r, CombineMode.Intersect);
			int avatar = (int)(Math.Min(r.Width, r.Height) * 0.56f);
			Rectangle ar = new Rectangle((int)(r.X + (r.Width - avatar) / 2f), (int)(r.Y + (r.Height - avatar) / 2f), avatar, avatar);
			bool estimated;
			DeviceKind kind = EffectiveKind(out estimated);
			if (CustomAvatar && BoxImage != null) g.DrawImage(AvatarRenderer.Get(BoxImage, avatar, CircularAvatar || BoxImage.Width == BoxImage.Height), ar);
			else DeviceKinds.DrawBadge(g, ar, kind, back);
			PaintDot(g, r, ar, state, online);
			if (IsNew)
			{
				// Marca discreta de equipo nuevo: un punto azul arriba a la izquierda.
				float d = Theme.S(8);
				using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillEllipse(b, r.X + Theme.S(6), r.Y + Theme.S(6), d, d);
			}
			g.Restore(saved);
		}

		private void RenderTile(Graphics g, RectangleF r, bool online, Color state, Color back)
		{
			GraphicsState saved = g.Save();
			g.SetClip(r, CombineMode.Intersect);
			int avatar = Theme.S(38);
			float top = r.Y + Math.Max(Theme.S(8), (r.Height - Theme.S(105)) / 2);
			Rectangle ar = new Rectangle((int)(r.X + (r.Width - avatar) / 2), (int)top, avatar, avatar);
			bool estimated;
			DeviceKind kind = EffectiveKind(out estimated);
			if (CustomAvatar && BoxImage != null)
			{
				g.DrawImage(AvatarRenderer.Get(BoxImage, avatar, CircularAvatar || BoxImage.Width == BoxImage.Height), ar);
				int badge = Theme.S(14);
				DeviceKinds.DrawBadge(g, new Rectangle(ar.Right - badge + Theme.S(4), ar.Bottom - badge + Theme.S(3), badge, badge), kind, back);
			}
			else DeviceKinds.DrawBadge(g, ar, kind, back);
			Font title = Gfx.Font(8.5f, FontStyle.Bold), small = Gfx.Font(7.5f), pill = Gfx.Font(7.25f, FontStyle.Bold);
			float pad = Theme.S(6), y = ar.Bottom + Theme.S(6);
			if (IsNew)
			{
				float chip = Gfx.Width(g, "NUEVO", pill) + Theme.S(14);
				RectangleF n = new RectangleF(r.X + (r.Width - chip) / 2, y + Theme.S(2), chip, Theme.S(15));
				Gfx.Fill(g, n, n.Height / 2, Theme.Accent);
				Gfx.Text(g, "NUEVO", pill, Color.White, n, StringAlignment.Center);
			}
			else Gfx.Text(g, BoxName, title, Theme.Text, new RectangleF(r.X + pad, y, r.Width - pad * 2, Theme.S(18)), StringAlignment.Center);
			y += Theme.S(18);
			Gfx.Text(g, IpName + (isWeb ? ":" + Port : ""), small, DuplicateIp ? Theme.Warning : Theme.Muted, new RectangleF(r.X + pad, y, r.Width - pad * 2, Theme.S(14)), StringAlignment.Center);
			y += Theme.S(18);
			string latencyText = LatencyText(online);
			bool dotMode = AppSettings.Current.StatusStyle == 1;
			float total = Gfx.Width(g, latencyText, pill) + (dotMode ? Theme.S(13) : 0) + Theme.S(4);
			PaintLatency(g, r, new RectangleF(r.X + (r.Width - total) / 2f, y, total, Theme.S(14)), latencyText, pill, state, online, dotMode, false);
			g.Restore(saved);
		}

		public string Details()
		{
			string average = ReceivedPackets > 0 ? (TotalResponseTime / ReceivedPackets) + " ms" : "-";
			return BoxName + "\n" + IpName + "\nTipo: " + KindText()
				+ (_replyTtl > 0 ? "\nTTL de respuesta: " + _replyTtl : "")
				+ "\nMAC: " + (string.IsNullOrEmpty(MAC) ? "-" : MAC)
				+ "\nPromedio: " + average
				+ "\nEn este estado: " + DurationToString(DateTime.Now - _statusReachedAt)
				+ "\nClic: " + (Compact && !Tiles ? "desplegar o contraer · " : "") + "Doble clic: abrir · Clic derecho: opciones";
		}

		private void DrawHistory(Graphics g, Rectangle r)
		{
			int count = Math.Min(SentPackets, 30);
			if (count == 0) return;
			int max = Math.Max(10, Values.Values.Where(v => v < 200).DefaultIfEmpty(10).Max());
			float step = r.Width / 30f;
			for (int i = 31 - count; i <= 30; i++)
			{
				bool lost = Values[i] == 200;
				float h = lost ? r.Height : Math.Max(2f, r.Height * Math.Min(Values[i], max) / (float)max);
				using (SolidBrush b = new SolidBrush(lost ? Color.FromArgb(110, Theme.Offline) : Theme.Accent))
				{
					g.FillRectangle(b, r.X + (i - 1) * step, r.Bottom - h, Math.Max(1f, step - 0.7f), h);
				}
			}
		}

		// Acción efectiva del doble clic: la del equipo, o la de su tipo en Configuración.
		public string EffectiveOpen()
		{
			if (!string.IsNullOrEmpty(OpenMode)) return OpenMode;
			if (!string.IsNullOrEmpty(OpcionalLocation)) return "app";
			bool estimated;
			return AppSettings.Current.OpenFor(EffectiveKind(out estimated));
		}

		public string OpenLabel()
		{
			switch (EffectiveOpen())
			{
			case "web": return "Abrir en el navegador";
			case "smb": return "Abrir en el Explorador (carpetas)";
			case "rdp": return "Abrir escritorio remoto";
			case "winbox": return "Abrir con Winbox";
			case "app": return "Abrir con su programa";
			default: return "Abrir";
			}
		}

		public bool CanOpen()
		{
			string mode = EffectiveOpen();
			if (mode == "none") return false;
			if (mode == "app" || mode == "winbox") return true;
			return Status == ConnectionStatus.Online && modCommon.IsValidIp(IpName);
		}

		private string WebUrl()
		{
			if (!isWeb) return "http://" + IpName;
			return (Port == "443" ? "https://" : "http://") + IpName + ":" + Port;
		}

		// "ruta" argumentos con {ip} y {mac}; sin argumentos, Winbox recibe la IP.
		private void RunProgram(string command, bool addIpWhenEmpty)
		{
			string file = command.Trim(), args = "";
			if (file.StartsWith("\""))
			{
				int end = file.IndexOf('"', 1);
				if (end > 0) { args = file.Substring(end + 1).Trim(); file = file.Substring(1, end - 1); }
			}
			else if (!File.Exists(file))
			{
				// Ruta con espacios sin comillas: se prueba con cada prefijo hasta dar con el archivo.
				for (int i = file.IndexOf(' '); i > 0; i = file.IndexOf(' ', i + 1))
				{
					if (File.Exists(file.Substring(0, i))) { args = file.Substring(i + 1).Trim(); file = file.Substring(0, i); break; }
				}
			}
			args = args.Replace("{ip}", IpName).Replace("{mac}", MAC ?? "");
			if (args.Length == 0 && addIpWhenEmpty) args = IpName;
			Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true });
		}

		private static string FindWinbox()
		{
			string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), pf86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? pf;
			string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
			string down = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
			string[] folders = { modCommon.CurrentDirectory, Path.Combine(pf, "MikroTik", "WinBox"), Path.Combine(pf86, "MikroTik", "Winbox"), Path.Combine(pf, "WinBox"), Path.Combine(local, "Programs", "WinBox"), Path.Combine(local, "MikroTik", "WinBox"), desk, down };
			string[] names = { "winbox64.exe", "winbox.exe", "WinBox.exe", "Winbox64.exe" };
			foreach (string folder in folders)
				foreach (string name in names)
				{
					string path = Path.Combine(folder, name);
					if (File.Exists(path)) return path;
				}
			return null;
		}

		public void Open()
		{
			try
			{
				if (!CanOpen()) return;
				switch (EffectiveOpen())
				{
				case "web":
					Process.Start(WebUrl());
					break;
				case "smb":
					Process.Start("explorer.exe", "\\\\" + IpName);
					break;
				case "rdp":
					Process.Start("mstsc.exe", "/v:" + IpName);
					break;
				case "winbox":
					{
						string path = !string.IsNullOrEmpty(OpcionalLocation) ? OpcionalLocation : FindWinbox();
						if (path == null)
						{
							MessageBox.Show("No se encontró Winbox en este equipo.\n\nEdite el dispositivo y, en «Ejecutar archivo», elija winbox.exe (doble clic en la casilla).", Product.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
							return;
						}
						RunProgram(path, true);
					}
					break;
				case "app":
					RunProgram(OpcionalLocation, OpcionalLocation.IndexOf("winbox", StringComparison.OrdinalIgnoreCase) >= 0);
					break;
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show("No se pudo abrir: " + ex.Message, Product.Name);
			}
		}
	}
}
