using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Windows.Forms;

namespace NetMonitor
{
	// Dibujo y disposición de la ventana principal.
	public partial class frmMain
	{
		private float _scroll, _scrollTarget;
		private int _contentHeight;
		private RectangleF _list, _thumb;
		private float _dragFrom = -1f, _dragScroll;

		private int Pad { get { return Theme.S(10); } }

		private bool Matches(DeviceBox box)
		{
			if (_filter == 1) return box.Status == ConnectionStatus.Online;
			if (_filter == 2) return box.Status != ConnectionStatus.Online;
			return true;
		}

		private const int TileMinWidth = 92;

		// 0 = orden de creación, 1 = por IP, 2 = por MAC.
		public static readonly string[] SortNames = { "Creación", "IP", "MAC", "Manual" };
		private const int ManualSort = 3;
		private int _sort;
		public int SortMode { get { return _sort; } }

		private static ulong IpKey(string ip)
		{
			IPAddress address;
			if (modCommon.IsValidIp(ip) && IPAddress.TryParse(ip, out address) && address.AddressFamily == AddressFamily.InterNetwork)
			{
				byte[] x = address.GetAddressBytes();
				return ((ulong)x[0] << 24) | ((ulong)x[1] << 16) | ((ulong)x[2] << 8) | x[3];
			}
			return ulong.MaxValue;
		}

		private static string MacKey(string mac)
		{
			return DeviceTracker.Normalize(mac) ?? "";
		}

		// Solo cambia cómo se muestran: el orden guardado en el perfil no se toca.
		private List<DeviceBox> Sorted()
		{
			switch (_sort)
			{
			case 1:
				return Boxes.OrderBy(b => IpKey(b.IpName)).ThenBy(b => b.IpName ?? "", StringComparer.OrdinalIgnoreCase).ThenBy(b => b.Orden).ToList();
			case ManualSort:
				return Boxes.OrderBy(b => b.Position <= 0 ? int.MaxValue : b.Position).ThenBy(b => b.Orden).ToList();
			case 2:
				return Boxes.OrderBy(b => MacKey(b.MAC).Length == 0 ? 1 : 0).ThenBy(b => MacKey(b.MAC), StringComparer.Ordinal).ThenBy(b => b.Orden).ToList();
			default:
				return Boxes.OrderBy(b => b.Orden).ToList();
			}
		}

		public void SetSort(int mode)
		{
			_sort = Math.Max(0, Math.Min(SortNames.Length - 1, mode));
			settings.Write("Sort", _sort);
			_scroll = _scrollTarget = 0;
			LayoutCards();
		}

		private string SortLabel()
		{
			return _sort == 0 ? "orden de creación" : _sort == ManualSort ? "orden manual" : SortNames[_sort];
		}

		private void CycleSort()
		{
			SetSort((_sort + 1) % SortNames.Length);
			Notify("Ordenados por " + SortLabel(), Theme.Accent);
		}

		// Coloca la tarjeta; si acaba de aparecer, entra con una pequeña animación.
		private void Settle(DeviceBox box, Rectangle target)
		{
			box.Target = target;
			if (box.Shown) return;
			box.Shown = true;
			box.Current = new RectangleF(target.X, target.Y + Theme.S(18), target.Width, target.Height);
			box.Appear();
		}

		private void LayoutCards()
		{
			// El constructor cambia el tamaño antes de que exista la lista.
			if (_loading || DeviceContainer == null) return;
			int gap = Theme.S(8);
			int available = ClientSize.Width - Pad * 2;
			if (available <= 0) return;
			List<DeviceBox> ordered = Sorted();
			if (DeviceBox.Tiles)
			{
				bool mini = DeviceBox.Mini;
				int tgap = mini ? Theme.S(6) : gap;
				int tileColumns = Math.Max(1, (available + tgap) / (Theme.S(mini ? 58 : TileMinWidth) + tgap));
				int tileWidth = (available - tgap * (tileColumns - 1)) / tileColumns;
				int tileHeight = mini ? tileWidth : Math.Max(Theme.S(106), Math.Min(tileWidth, Theme.S(132)));
				gap = tgap;
				int shown = 0;
				foreach (DeviceBox box in ordered)
				{
					if (!Matches(box))
					{
						box.Shown = false;
						continue;
					}
					int col = shown % tileColumns, row = shown / tileColumns;
					shown++;
					Settle(box, new Rectangle(Pad + col * (tileWidth + gap), Theme.S(3) + row * (tileHeight + gap), tileWidth, tileHeight));
				}
				int rows = (shown + tileColumns - 1) / tileColumns;
				_contentHeight = Theme.S(3) + rows * (tileHeight + gap);
				StartAnimation();
				RequestRender();
				return;
			}
			int columns = Math.Max(1, Math.Min(4, available / Theme.S(CardMinWidth)));
			int width = (available - gap * (columns - 1)) / columns;
			int[] bottom = new int[columns];
			for (int c = 0; c < columns; c++) bottom[c] = Theme.S(3);
			int index = 0;
			foreach (DeviceBox box in ordered)
			{
				if (!Matches(box))
				{
					box.Shown = false;
					continue;
				}
				int column = index++ % columns;
				Settle(box, new Rectangle(Pad + column * (width + gap), bottom[column], width, box.CardHeight));
				bottom[column] += box.CardHeight + gap;
			}
			_contentHeight = bottom.Max();
			StartAnimation();
			RequestRender();
		}

		public void StartAnimation()
		{
			_animation.Start();
		}

		private static bool Approach(ref float value, float target, float speed)
		{
			if (Math.Abs(target - value) < 0.6f)
			{
				value = target;
				return false;
			}
			value += (target - value) * speed;
			return true;
		}

		private void AnimationTick(object sender, EventArgs e)
		{
			bool busy = Approach(ref _scroll, _scrollTarget, 0.35f);
			foreach (DeviceBox box in Boxes.ToList())
			{
				busy |= box.Animate();
				if (!box.Shown) continue;
				float x = box.Current.X, y = box.Current.Y, w = box.Current.Width, h = box.Current.Height;
				busy |= Approach(ref x, box.Target.X, 0.28f) | Approach(ref y, box.Target.Y, 0.28f) | Approach(ref w, box.Target.Width, 0.28f) | Approach(ref h, box.Target.Height, 0.28f);
				box.Current = new RectangleF(x, y, w, h);
			}
			if (!busy) _animation.Stop();
			if (Visible) RenderNow();
		}

		private void ScrollTo(float value)
		{
			_scrollTarget = Math.Max(0, Math.Min(value, _contentHeight - _list.Height));
			StartAnimation();
		}

		protected override void OnMouseWheel(MouseEventArgs e)
		{
			base.OnMouseWheel(e);
			ClosePopup();
			ScrollTo(_scrollTarget - e.Delta / 120f * Theme.S(70));
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left && !_thumb.IsEmpty && RectangleF.Inflate(_thumb, Theme.S(5), 0).Contains(e.Location))
			{
				_dragFrom = e.Y;
				_dragScroll = _scroll;
				return;
			}
			base.OnMouseDown(e);
			DragDown(e);
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			if (_dragFrom >= 0)
			{
				float track = _list.Height - _thumb.Height;
				if (track > 0) ScrollTo(_dragScroll + (e.Y - _dragFrom) * (_contentHeight - _list.Height) / track);
				_scroll = _scrollTarget;
				return;
			}
			if (DragMove(e)) return;
			base.OnMouseMove(e);
		}

		protected override void OnMouseUp(MouseEventArgs e)
		{
			if (_dragFrom >= 0)
			{
				_dragFrom = -1;
				return;
			}
			if (DragUp()) return;
			base.OnMouseUp(e);
		}

		protected override void OnSizeChanged(EventArgs e)
		{
			LayoutCards();
			// Al cambiar el tamaño las tarjetas se colocan sin transición.
			if (DeviceContainer != null) foreach (DeviceBox box in Boxes.ToList()) box.Current = box.Target;
			base.OnSizeChanged(e);
			FollowBackdrop();
		}

		protected override void Render(Graphics g)
		{
			if (DeviceContainer == null) return;
			AppSettings a = AppSettings.Current;
			float w = ClientSize.Width, h = ClientSize.Height;
			float radius = a.RoundedWindow ? Theme.S(18) : 0;
			bool floating = a.Floating;
			GripOnly = floating;
			PaintBackground(g, new RectangleF(0.5f, 0.5f, w - 1, h - 1), radius, a);

			float y = Pad, width = w - Pad * 2;
			PaintHeader(g, new RectangleF(Pad, y, width, Theme.S(38)), floating);
			y += Theme.S(44);
			if (a.ShowInternet)
			{
				int box = a.IsWorld ? 84 : 124;
				PaintInternet(g, new RectangleF(Pad, y, width, Theme.S(box)));
				y += Theme.S(box + 8);
			}
			if (_bannerHeight > 0.5f)
			{
				RectangleF r = new RectangleF(Pad, y, width, _bannerHeight);
				Gfx.Fill(g, r, Theme.S(11), Theme.Alpha(_bannerColor, 240));
				if (_bannerHeight > Theme.S(18)) Gfx.Text(g, _bannerText, Gfx.Font(8.5f, FontStyle.Bold), Color.White, RectangleF.Inflate(r, -Theme.S(8), 0), StringAlignment.Center);
				AddHit("banner", r, e => { _bannerLife = 0; _bannerTimer.Start(); ShowDetected(); });
				y += _bannerHeight + Theme.S(8) * Math.Min(1f, _bannerHeight / Theme.S(30));
			}
			if (a.ShowFilterBar)
			{
				PaintCounters(g, y);
				y += Theme.S(41);
			}
			float bottom = h - Pad;
			if (a.ShowFooter)
			{
				bottom -= Theme.S(46);
				PaintFooter(g, new RectangleF(Pad, bottom, width, Theme.S(46)), floating);
				bottom -= Theme.S(4);
			}
			PaintList(g, new RectangleF(0, y, w, Math.Max(0, bottom - y)));
			if (floating) PaintGrip(g, w, h);
		}

		// Asa para cambiar el tamaño cuando el fondo flotante no tiene bordes.
		private void PaintGrip(Graphics g, float w, float h)
		{
			float size = Theme.S(18);
			RectangleF r = new RectangleF(w - size - Theme.S(3), h - size - Theme.S(3), size, size);
			Gfx.Card(g, r, Theme.S(7), Theme.Card);
			using (Pen pen = new Pen(Theme.Alpha(Theme.Text, 150), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
			{
				for (int i = 1; i <= 3; i++)
				{
					float d = Theme.S(3) * i;
					g.DrawLine(pen, r.Right - Theme.S(4) - d, r.Bottom - Theme.S(4), r.Right - Theme.S(4), r.Bottom - Theme.S(4) - d);
				}
			}
		}

		private void PaintBackground(Graphics g, RectangleF all, float radius, AppSettings a)
		{
			if (a.Floating)
			{
				// Totalmente transparente: Windows deja pasar los clics a lo que hay detrás.
				return;
			}
			int alpha = Math.Max(a.Skin == "Neón" && !Theme.Light ? 92 : 15, Math.Min(100, a.BackgroundOpacity)) * 255 / 100;
			Color second = Theme.Second;
			using (GraphicsPath path = Gfx.Path(all, radius))
			{
				if (_frostOn && _frost != null && _frost.Image != null)
				{
					GraphicsState saved = g.Save();
					g.SetClip(path);
					g.InterpolationMode = InterpolationMode.HighQualityBicubic;
					g.PixelOffsetMode = PixelOffsetMode.Half;
					g.DrawImage(_frost.Image, new RectangleF(0, 0, ClientSize.Width, ClientSize.Height));
					g.Restore(saved);
				}
				using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(all, 1, 1), Theme.Alpha(Anim.Mix(Theme.Back, Theme.Accent, 0.20f), alpha), Theme.Alpha(Anim.Mix(Theme.Back, second, 0.14f), alpha), 75f))
				{
					g.FillPath(b, path);
				}
				GraphicsState state = g.Save();
				g.SetClip(path);
				Glow(g, new RectangleF(all.Width - Theme.S(190), -Theme.S(130), Theme.S(300), Theme.S(280)), Theme.Alpha(Theme.Accent, alpha / 3));
				Glow(g, new RectangleF(-Theme.S(150), all.Height * 0.55f, Theme.S(320), Theme.S(360)), Theme.Alpha(second, alpha / 5));
				g.Restore(state);
			}
			switch (a.Outline)
			{
			case "Ninguno":
				break;
			case "Grueso":
				Gfx.Stroke(g, RectangleF.Inflate(all, -Theme.S(2), -Theme.S(2)), Math.Max(0, radius - Theme.S(2)), Theme.Accent, Theme.S(3));
				break;
			case "Degradado":
				using (GraphicsPath path = Gfx.Path(RectangleF.Inflate(all, -1, -1), radius - 1))
				using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(all, 1, 1), Theme.Accent, Theme.Edge, 65f))
				using (Pen pen = new Pen(b, Theme.S(2)))
				{
					g.DrawPath(pen, path);
				}
				break;
			default:
				Gfx.Stroke(g, all, radius, Theme.Light ? Color.FromArgb(70, 30, 45, 70) : Color.FromArgb(62, 255, 255, 255), 1f);
				break;
			}
		}

		private static void Glow(Graphics g, RectangleF r, Color color)
		{
			using (GraphicsPath p = new GraphicsPath())
			{
				p.AddEllipse(r);
				using (PathGradientBrush b = new PathGradientBrush(p) { CenterColor = color, SurroundColors = new[] { Color.FromArgb(0, color) } })
				{
					g.FillPath(b, p);
				}
			}
		}

		private void PaintHeader(Graphics g, RectangleF r, bool floating)
		{
			if (floating) Gfx.Card(g, r, Theme.S(13), Theme.Card);
			float mark = Theme.S(24);
			Product.DrawMark(g, new RectangleF(r.X + Theme.S(6), r.Y + (r.Height - mark) / 2, mark, mark));
			int size = Theme.S(28);
			float x = r.Right - size - Theme.S(2);
			Action<string, Glyph, string, Action> button = (id, glyph, help, action) =>
			{
				RectangleF b = new RectangleF(x, r.Y + (r.Height - size) / 2, size, size);
				bool hover = HoverId == id;
				if (hover) Gfx.Fill(g, b, size / 2f, id == "close" ? Theme.Offline : Theme.Alpha(Theme.Text, 34));
				Icons.Draw(g, glyph, RectangleF.Inflate(b, -Theme.S(6), -Theme.S(6)), hover && id == "close" ? Color.White : Theme.Text);
				AddHit(id, b, e => action(), () => help);
				x -= size + Theme.S(1);
			};
			button("close", Glyph.Close, "Cerrar", () => Close());
			button("min", Glyph.Minimize, "Ocultar en la bandeja", HideWindow);
			button("gear", Glyph.Gear, "Configuración y Acerca de", () => MainMenu.Show(Cursor.Position));
			button("radar", Glyph.Radar, "Equipos detectados en la red", ShowDetected);
			button("sort", Glyph.Sort, "Orden: " + SortLabel() + " (clic para cambiar)", CycleSort);
			button("rows", DeviceBox.Tiles ? Glyph.Grid : Glyph.Rows, "Vista: " + ViewName() + " (clic para cambiar)", ToggleCompact);
			button("cols", Glyph.Columns, "Una o dos columnas", ToggleColumns);
			float left = r.X + Theme.S(36);
			// Con poco ancho (una columna y muchos botones) el nombre no cabe: se deja solo el icono.
			Font titleFont = Gfx.Font(10.5f, FontStyle.Bold);
			float room = x + size - left - Theme.S(6);
			if (Gfx.Width(g, Product.Name, titleFont) <= room)
				Gfx.Text(g, Product.Name, titleFont, Theme.Text, new RectangleF(left, r.Y, room, r.Height));
			else
				AddHit("title", new RectangleF(r.X, r.Y, Theme.S(36), r.Height), e => { }, () => Product.Name);
		}

		// Bandera del país de fondo: desenfocada, oscurecida y recortada en diagonal, con un toque de cristal.
		private void PaintFlagBackdrop(Graphics g, RectangleF r)
		{
			Bitmap flag = PublicInfo.Flag;
			if (flag == null) return;
			GraphicsState saved = g.Save();
			using (GraphicsPath card = Gfx.Path(r, Theme.S(16)))
			{
				g.SetClip(card, CombineMode.Intersect);
				float x0 = r.X + r.Width * 0.36f, x1 = r.X + r.Width * 0.50f;
				using (GraphicsPath band = new GraphicsPath())
				{
					band.AddPolygon(new[] { new PointF(x1, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right, r.Bottom), new PointF(x0, r.Bottom) });
					g.SetClip(band, CombineMode.Intersect);
					RectangleF area = new RectangleF(x0, r.Y, r.Right - x0, r.Height);
					float scale = Math.Max(area.Width / flag.Width, area.Height / flag.Height);
					float fw = flag.Width * scale, fh = flag.Height * scale;
					g.InterpolationMode = InterpolationMode.HighQualityBicubic;
					g.DrawImage(flag, new RectangleF(area.X + (area.Width - fw) / 2f, area.Y + (area.Height - fh) / 2f, fw, fh));
					// Velo oscuro que se vuelve más opaco hacia la izquierda.
					using (LinearGradientBrush veil = new LinearGradientBrush(RectangleF.Inflate(area, 1, 1), Theme.Alpha(Theme.Card, 245), Theme.Alpha(Theme.Card, 120), 0f)) g.FillRectangle(veil, area);
					// Brillo de cristal en la mitad superior.
					using (LinearGradientBrush glass = new LinearGradientBrush(new RectangleF(area.X, area.Y, area.Width, area.Height * 0.55f), Color.FromArgb(34, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f)) g.FillRectangle(glass, area.X, area.Y, area.Width, area.Height * 0.55f);
				}
			}
			g.Restore(saved);
			using (Pen edge = new Pen(Color.FromArgb(46, 255, 255, 255), 1.2f)) g.DrawLine(edge, r.X + r.Width * 0.50f, r.Y + 1, r.X + r.Width * 0.36f, r.Bottom - 1);
		}

		private void PaintInternet(Graphics g, RectangleF r)
		{
			Gfx.Card(g, r, Theme.S(16), Theme.Card);
			InternetMonitor m = _internet;
			bool online = m.Status == InternetMonitor.State.Online;
			bool showIp = AppSettings.Current.ShowPublicIp && online && PublicInfo.Ready;
			if (showIp) PaintFlagBackdrop(g, r);
			Color color = m.Verifying ? Theme.Warning : online ? Theme.Online : m.Status == InternetMonitor.State.Offline ? Theme.Offline : Theme.Muted;
			PointF center = new PointF(r.X + Theme.S(28), r.Y + Theme.S(29));
			float radius = Theme.S(17);
			double since = (DateTime.UtcNow - m.ChangedAt).TotalSeconds;
			if (m.Verifying || online && since < 4)
			{
				float phase = (float)(DateTime.UtcNow.TimeOfDay.TotalSeconds % 1.3 / 1.3);
				float spread = radius + Theme.S(9) * phase;
				using (SolidBrush b = new SolidBrush(Theme.Alpha(color, (int)(80 * (1f - phase))))) g.FillEllipse(b, center.X - spread, center.Y - spread, spread * 2, spread * 2);
			}
			using (SolidBrush b = new SolidBrush(Theme.Alpha(color, 48))) g.FillEllipse(b, center.X - radius, center.Y - radius, radius * 2, radius * 2);
			Icons.Draw(g, Glyph.Globe, new RectangleF(center.X - Theme.S(11), center.Y - Theme.S(11), Theme.S(22), Theme.S(22)), color);

			float x = r.X + Theme.S(54);
			Font big = Gfx.Font(15f, FontStyle.Regular, "Segoe UI Light");
			string time = m.Clock;
			float timeWidth = time.Length == 0 ? 0 : Gfx.Width(g, "00:00:00", big) + Theme.S(4);
			Gfx.Text(g, m.Title, Gfx.Font(9.5f, FontStyle.Bold), Theme.Text, new RectangleF(x, r.Y + Theme.S(11), r.Right - x - timeWidth - Theme.S(10), Theme.S(19)));
			if (timeWidth > 0) Gfx.Text(g, time, big, color, new RectangleF(r.Right - timeWidth - Theme.S(10), r.Y + Theme.S(10), timeWidth, Theme.S(22)), StringAlignment.Far);
			float ipRoom = showIp ? Theme.S(150) : 0;
			Gfx.Text(g, m.Detail, Gfx.Font(8f), Theme.Muted, new RectangleF(x, r.Y + Theme.S(31), r.Right - x - Theme.S(10) - ipRoom, Theme.S(17)));
			AddHit("globe", new RectangleF(r.X + Theme.S(8), r.Y + Theme.S(8), Theme.S(42), Theme.S(42)), e => GlobeClick(), () => "Doble clic: cambiar de modo (Nauta, alternativa o resto del mundo)");
			if (showIp)
			{
				string place = PublicInfo.Country.Length > 0 ? PublicInfo.Ip + "  ·  " + PublicInfo.Country : PublicInfo.Ip;
				Gfx.Text(g, place, Gfx.Font(8f, FontStyle.Bold), Theme.Text, new RectangleF(r.Right - ipRoom - Theme.S(10), r.Y + Theme.S(31), ipRoom, Theme.S(17)), StringAlignment.Far);
				AddHit("ip", new RectangleF(r.Right - ipRoom - Theme.S(10), r.Y + Theme.S(29), ipRoom, Theme.S(20)), e => { try { Clipboard.SetText(PublicInfo.Ip); Notify("IP pública copiada", Theme.Accent); } catch (Exception) { } }, () => "IP pública de su conexión. Clic para copiarla.");
			}

			AppSettings cfg = AppSettings.Current;
			if (cfg.IsWorld)
			{
				// Resto del mundo: solo el estado de Internet y su ping.
				PaintPing(g, r.X + Theme.S(14), r.Y + Theme.S(59), r.Width - Theme.S(24), "Internet", m.Google);
				return;
			}
			float half = (r.Width - Theme.S(24)) / 2;
			PaintPing(g, r.X + Theme.S(14), r.Y + Theme.S(59), half, "Internet", m.Google);
			PaintPing(g, r.X + Theme.S(14) + half, r.Y + Theme.S(59), half, cfg.IsAlt ? "Login" : "Portal", m.Portal);
			if (cfg.IsAlt)
			{
				// Cuba por vía alternativa: un único acceso a la página de login configurada.
				PaintButton(g, "web", new RectangleF(r.X + Theme.S(9), r.Bottom - Theme.S(39), r.Width - Theme.S(18), Theme.S(30)), Glyph.External, "Abrir el login", "Abrir " + InternetMonitor.LoginAddress + " en el navegador", _internet.OpenPortal);
				return;
			}

			float gap = Theme.S(6), button = (r.Width - Theme.S(18) - gap * 2) / 3;
			float bx = r.X + Theme.S(9), by = r.Bottom - Theme.S(39);
			PaintButton(g, "in", new RectangleF(bx, by, button, Theme.S(30)), Glyph.Login, "Conectar", "Iniciar sesión en el portal", () => _internet.ShowLogin(this));
			PaintButton(g, "web", new RectangleF(bx + button + gap, by, button, Theme.S(30)), Glyph.External, "Portal web", "Abrir el portal de ETECSA en el navegador", _internet.OpenPortal);
			PaintButton(g, "out", new RectangleF(bx + (button + gap) * 2, by, button, Theme.S(30)), Glyph.Logout, m.Closing ? "Cerrando…" : "Desconectar", "Cerrar la sesión de Internet", _internet.Disconnect);
		}

		private void PaintPing(Graphics g, float x, float y, float width, string name, long value)
		{
			float dot = Theme.S(7);
			using (SolidBrush b = new SolidBrush(value < 0 ? Theme.Offline : Theme.Online)) g.FillEllipse(b, x, y + Theme.S(5), dot, dot);
			Gfx.Text(g, name + "  " + (value < 0 ? "sin respuesta" : value + " ms"), Gfx.Font(8f), Theme.Muted, new RectangleF(x + dot + Theme.S(6), y, width - dot - Theme.S(8), Theme.S(17)));
		}

		private void PaintButton(Graphics g, string id, RectangleF r, Glyph glyph, string text, string help, Action click)
		{
			bool hover = HoverId == id;
			Gfx.Fill(g, r, r.Height / 2, hover ? Theme.Alpha(Theme.Accent, 235) : Theme.Alpha(Theme.Text, Theme.Light ? 18 : 22));
			Color ink = hover ? Color.White : Theme.Text;
			Font font = Gfx.Font(8f);
			float icon = Theme.S(14), label = Gfx.Width(g, text, font);
			float x = r.X + Math.Max(Theme.S(6), (r.Width - icon - Theme.S(4) - label) / 2);
			Icons.Draw(g, glyph, new RectangleF(x, r.Y + (r.Height - icon) / 2, icon, icon), ink);
			Gfx.Text(g, text, font, ink, new RectangleF(x + icon + Theme.S(4), r.Y, r.Right - x - icon - Theme.S(7), r.Height));
			AddHit(id, r, e => click(), () => help);
		}

		private void PaintCounters(Graphics g, float y)
		{
			float width = Math.Min(Theme.S(264), ClientSize.Width - Pad * 2);
			RectangleF pill = new RectangleF((ClientSize.Width - width) / 2, y, width, Theme.S(32));
			Gfx.Card(g, pill, pill.Height / 2, Theme.Card);
			int online = Boxes.Count(b => b.Status == ConnectionStatus.Online);
			Segment(g, new RectangleF(pill.X, pill.Y, width / 2, pill.Height), 1, online + " Online", Theme.Online);
			Segment(g, new RectangleF(pill.X + width / 2, pill.Y, width / 2, pill.Height), 2, (Boxes.Count() - online) + " Offline", Theme.Offline);
		}

		private void Segment(Graphics g, RectangleF r, int filter, string text, Color color)
		{
			string id = "filter" + filter;
			RectangleF inner = RectangleF.Inflate(r, -Theme.S(3), -Theme.S(3));
			if (_filter == filter) Gfx.Fill(g, inner, inner.Height / 2, Theme.Alpha(color, 70));
			else if (HoverId == id) Gfx.Fill(g, inner, inner.Height / 2, Theme.Alpha(color, 30));
			Font font = Gfx.Font(9f, FontStyle.Bold);
			float dot = Theme.S(8), label = Gfx.Width(g, text, font);
			float x = r.X + (r.Width - dot - Theme.S(7) - label) / 2;
			using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, x, r.Y + (r.Height - dot) / 2, dot, dot);
			Gfx.Text(g, text, font, Theme.Text, new RectangleF(x + dot + Theme.S(7), r.Y, label + Theme.S(2), r.Height));
			AddHit(id, r, e =>
			{
				_filter = _filter == filter ? 0 : filter;
				_scroll = _scrollTarget = 0;
				LayoutCards();
			}, () => "Clic para filtrar; otro clic para ver todos");
		}

		// Dos mosaicos, descarga y subida: cifra animada y gráfica mínima de fondo.
		private void PaintFooter(Graphics g, RectangleF r, bool floating)
		{
			float gap = Theme.S(8), half = (r.Width - gap) / 2f, e = Ease(_trafficT);
			PaintSpeed(g, new RectangleF(r.X, r.Y, half, r.Height), "Descarga", "↓", _downHist, _downPrev + (_downNow - _downPrev) * e, ref _downMax, Theme.Accent, e);
			PaintSpeed(g, new RectangleF(r.X + half + gap, r.Y, half, r.Height), "Subida", "↑", _upHist, _upPrev + (_upNow - _upPrev) * e, ref _upMax, Color.FromArgb(167, 139, 250), e);
			AddHit("traffic", r, x => { }, () => ProfileSelected.Text + (_traffic.Length > 0 ? "\n" + _traffic : ""));
		}

		private void PaintSpeed(Graphics g, RectangleF r, string caption, string arrow, float[] history, float value, ref float max, Color c, float e)
		{
			Gfx.Card(g, r, Theme.S(12), Theme.Card);
			GraphicsState saved = g.Save();
			using (GraphicsPath clip = Gfx.Path(r, Theme.S(12))) g.SetClip(clip, CombineMode.Intersect);
			float peak = 8000f;
			foreach (float v in history) if (v > peak) peak = v;
			max += (peak * 1.2f - max) * 0.12f;
			float top = r.Y + r.Height * 0.30f, height = r.Bottom - top - Theme.S(3), step = r.Width / (history.Length - 2f);
			PointF[] points = new PointF[history.Length];
			for (int i = 0; i < history.Length; i++)
				points[i] = new PointF(r.X + (i - 1 + e) * step, top + height * (1f - Math.Min(1f, history[i] / Math.Max(1f, max))));
			List<PointF> area = new List<PointF>(points) { new PointF(points[points.Length - 1].X, r.Bottom), new PointF(points[0].X, r.Bottom) };
			using (GraphicsPath path = new GraphicsPath())
			{
				path.AddCurve(points, 0.4f);
				path.AddLine(points[points.Length - 1], new PointF(points[points.Length - 1].X, r.Bottom));
				path.AddLine(new PointF(points[points.Length - 1].X, r.Bottom), new PointF(points[0].X, r.Bottom));
				path.CloseFigure();
				using (LinearGradientBrush fill = new LinearGradientBrush(new RectangleF(r.X, top, r.Width, r.Bottom - top + 1), Theme.Alpha(c, 70), Theme.Alpha(c, 0), 90f)) g.FillPath(fill, path);
			}
			using (Pen line = new Pen(Theme.Alpha(c, 170), 1.4f)) g.DrawCurve(line, points, 0.4f);
			g.Restore(saved);
			Gfx.Text(g, arrow + "  " + modCommon.LongToMbytes((long)value) + "/s", Gfx.Font(9f, FontStyle.Bold), Theme.Text, new RectangleF(r.X + Theme.S(10), r.Y + Theme.S(5), r.Width - Theme.S(14), Theme.S(18)));
			Gfx.Text(g, caption, Gfx.Font(7f), Theme.Muted, new RectangleF(r.X + Theme.S(10), r.Y + Theme.S(21), r.Width - Theme.S(14), Theme.S(14)));
		}

		private void PaintList(Graphics g, RectangleF area)
		{
			_list = area;
			float maximum = Math.Max(0, _contentHeight - area.Height);
			_scrollTarget = Math.Max(0, Math.Min(_scrollTarget, maximum));
			_scroll = Math.Max(0, Math.Min(_scroll, maximum));
			_thumb = RectangleF.Empty;
			GraphicsState state = g.Save();
			g.SetClip(area);
			bool any = false;
			foreach (DeviceBox box in Boxes.ToList())
			{
				if (!box.Shown) continue;
				any = true;
				if (box == _drag) continue;
				RectangleF r = box.Current;
				r.Offset(0, area.Y - _scroll);
				if (r.Bottom < area.Y - Theme.S(8) || r.Y > area.Bottom) continue;
				string id = "box" + box.Name + "#" + box.GetHashCode();
				box.Render(g, r, HoverId == id);
				RectangleF visible = RectangleF.Intersect(r, area);
				if (visible.Height <= 0) continue;
				DeviceBox target = box;
				Hit hit = AddHit(id, visible, e => CardClick(target, e), target.Details);
				hit.DoubleClick = target.Open;
			}
			PaintDropSlot(g);
			g.Restore(state);
			PaintDragged(g);
			PaintPopup(g, area);
			if (!any)
			{
				if (Boxes.Any())
				{
					Gfx.Text(g, "Ningún equipo coincide", Gfx.Font(9f), Theme.Muted, new RectangleF(area.X, area.Y, area.Width, Math.Min(area.Height, Theme.S(120))), StringAlignment.Center);
				}
				else
				{
					float cw = Math.Min(area.Width - Pad * 2, Theme.S(300)), ch = Theme.S(176);
					RectangleF card = new RectangleF(area.X + (area.Width - cw) / 2, area.Y + Theme.S(8), cw, Math.Min(ch, Math.Max(0, area.Height - Theme.S(8))));
					if (card.Height > Theme.S(150))
					{
						Gfx.Card(g, card, Theme.S(16), Theme.Card);
						Gfx.Text(g, "Aún no hay dispositivos", Gfx.Font(11f, FontStyle.Bold), Theme.Text, new RectangleF(card.X, card.Y + Theme.S(16), card.Width, Theme.S(24)), StringAlignment.Center);
						Gfx.Text(g, "Añada el primero o busque los equipos de su red.", Gfx.Font(8.5f), Theme.Muted, new RectangleF(card.X + Theme.S(12), card.Y + Theme.S(44), card.Width - Theme.S(24), Theme.S(20)), StringAlignment.Center);
						float bw = card.Width - Theme.S(36);
						PaintButton(g, "emptyAdd", new RectangleF(card.X + Theme.S(18), card.Y + Theme.S(80), bw, Theme.S(32)), Glyph.Info, "Añadir dispositivo", "Añadir un dispositivo a mano", () => ShowManager());
						PaintButton(g, "emptyFind", new RectangleF(card.X + Theme.S(18), card.Y + Theme.S(122), bw, Theme.S(32)), Glyph.Search, "Buscar equipos en la red", "Rescanear o buscar en un rango y elegir equipos", () => Single.Show(() => new frmNewDevices()));
					}
				}
			}
			if (maximum > 0 && area.Height > Theme.S(40))
			{
				float height = Math.Max(Theme.S(30), area.Height * area.Height / _contentHeight);
				_thumb = new RectangleF(area.Right - Theme.S(7), area.Y + (area.Height - height) * _scroll / maximum, Theme.S(4), height);
				Gfx.Fill(g, _thumb, Theme.S(2), Theme.Alpha(Theme.Text, _dragFrom >= 0 ? 170 : 90));
			}
		}

		private void CardClick(DeviceBox box, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Right) ShowMenuInBox(box, 0, 0);
			else if (e.Button == MouseButtons.Left && DeviceBox.Mini) TogglePopup(box);
			else if (e.Button == MouseButtons.Left && DeviceBox.Compact && !DeviceBox.Tiles)
			{
				box.Expanded = !box.Expanded;
				LayoutCards();
			}
		}

		// ---------- Desenfoque Aero ----------

		private Frost _frost;
		private bool _frostOn;
		private readonly Timer _frostTimer = new Timer { Interval = 1000 };
		private readonly Timer _moveTimer = new Timer { Interval = 120 };

		private void UpdateBackdrop()
		{
			bool wanted = AppSettings.Current.Aero && !AppSettings.Current.Floating && Visible && IsHandleCreated && Frost.Supported;
			if (wanted && !_frostOn)
			{
				// Si Windows no permite excluir la ventana de la captura, no se desenfoca (evitaría verse a sí misma).
				_frostOn = Frost.Exclude(Handle, true);
				if (_frostOn)
				{
					if (_frost == null)
					{
						_frost = new Frost();
						_frostTimer.Tick += (s, e) => RefreshFrost();
						_moveTimer.Tick += (s, e) => { _moveTimer.Stop(); RefreshFrost(); };
					}
					_frostTimer.Start();
				}
			}
			else if (!wanted && (_frostOn || _frost != null && _frost.Image != null))
			{
				_frostTimer.Stop();
				_moveTimer.Stop();
				if (_frostOn && Visible) Frost.Exclude(Handle, false);
				_frostOn = false;
				if (_frost != null) _frost.Dispose();
				RequestRender();
			}
			if (_frostOn) RefreshFrost();
		}

		private void RefreshFrost()
		{
			if (!_frostOn || !Visible || IsDisposed) return;
			if (_frost.Capture(Bounds)) RequestRender();
		}

		private void FollowBackdrop()
		{
			if (_frostOn && !_moveTimer.Enabled) _moveTimer.Start();
		}

		protected override void OnLocationChanged(EventArgs e)
		{
			base.OnLocationChanged(e);
			FollowBackdrop();
		}

		protected override void OnVisibleChanged(EventArgs e)
		{
			base.OnVisibleChanged(e);
			if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)UpdateBackdrop);
		}
	}
}
