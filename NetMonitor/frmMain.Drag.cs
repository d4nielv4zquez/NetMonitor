using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NetMonitor
{
	// Ordenar arrastrando (las tarjetas encajan en la rejilla) y cuadro ampliado de la vista mini.
	partial class frmMain
	{
		private DeviceBox _press, _drag, _popup;
		private Point _pressAt, _mouseAt;
		private PointF _grab;
		private RectangleF _popupRect;
		private int _popupStep;
		private Timer _popTimer;

		private RectangleF OnScreen(DeviceBox box, RectangleF r)
		{
			r.Offset(0, _list.Y - _scroll);
			return r;
		}

		private DeviceBox BoxAt(Point p)
		{
			if (!_list.Contains(p)) return null;
			foreach (DeviceBox box in Boxes)
				if (box.Shown && OnScreen(box, box.Current).Contains(p)) return box;
			return null;
		}

		private void DragDown(MouseEventArgs e)
		{
			_press = null;
			if (e.Button != MouseButtons.Left) return;
			if (_popup != null)
			{
				if (_popupRect.Contains(e.Location)) return;
				if (BoxAt(e.Location) == null) ClosePopup();
			}
			_press = BoxAt(e.Location);
			_pressAt = e.Location;
		}

		// Devuelve true mientras se está arrastrando una tarjeta.
		private bool DragMove(MouseEventArgs e)
		{
			if (_press == null || (e.Button & MouseButtons.Left) == 0) return false;
			if (_drag == null)
			{
				if (Math.Abs(e.X - _pressAt.X) + Math.Abs(e.Y - _pressAt.Y) < Theme.S(8)) return false;
				BeginManualOrder();
				_drag = _press;
				ClosePopup();
				RectangleF start = OnScreen(_drag, _drag.Current);
				_grab = new PointF(_pressAt.X - start.X, _pressAt.Y - start.Y);
			}
			_mouseAt = e.Location;
			if (e.Y < _list.Y + Theme.S(24)) ScrollTo(_scrollTarget - Theme.S(14));
			else if (e.Y > _list.Bottom - Theme.S(24)) ScrollTo(_scrollTarget + Theme.S(14));
			Point inList = new Point(e.X, (int)(e.Y - _list.Y + _scroll));
			foreach (DeviceBox other in Boxes)
			{
				if (other == _drag || !other.Shown || !other.Target.Contains(inList)) continue;
				MoveTo(_drag, other);
				break;
			}
			RequestRender();
			return true;
		}

		private bool DragUp()
		{
			_press = null;
			if (_drag == null) return false;
			_drag = null;
			UpdateAndSave();
			LayoutCards();
			return true;
		}

		// La primera vez se parte del orden que se está viendo.
		private void BeginManualOrder()
		{
			if (_sort == ManualSort) return;
			List<DeviceBox> ordered = Sorted();
			for (int i = 0; i < ordered.Count; i++) ordered[i].Position = i + 1;
			_sort = ManualSort;
			settings.Write("Sort", _sort);
			Notify("Orden manual: arrastre los equipos a su sitio", Theme.Accent);
		}

		private void MoveTo(DeviceBox moved, DeviceBox over)
		{
			List<DeviceBox> ordered = Sorted();
			int to = ordered.IndexOf(over);
			if (to < 0 || !ordered.Remove(moved)) return;
			ordered.Insert(Math.Min(to, ordered.Count), moved);
			for (int i = 0; i < ordered.Count; i++) ordered[i].Position = i + 1;
			LayoutCards();
		}

		// El hueco de destino y la tarjeta que sigue al puntero.
		private void PaintDropSlot(Graphics g)
		{
			if (_drag == null) return;
			RectangleF slot = OnScreen(_drag, _drag.Target);
			using (GraphicsPath path = Gfx.Path(slot, Theme.S(14)))
			using (SolidBrush fill = new SolidBrush(Theme.Alpha(Theme.Accent, 34)))
			using (Pen pen = new Pen(Theme.Alpha(Theme.Accent, 190), 1.6f) { DashStyle = DashStyle.Dash })
			{
				g.FillPath(fill, path);
				g.DrawPath(pen, path);
			}
		}

		private void PaintDragged(Graphics g)
		{
			if (_drag == null) return;
			RectangleF r = new RectangleF(_mouseAt.X - _grab.X, _mouseAt.Y - _grab.Y, _drag.Current.Width, _drag.Current.Height);
			Gfx.Fill(g, new RectangleF(r.X + Theme.S(3), r.Y + Theme.S(8), r.Width, r.Height), Theme.S(14), Color.FromArgb(90, 0, 0, 0));
			Gfx.Fill(g, r, Theme.S(14), Color.FromArgb(245, Theme.Bar));
			_drag.Render(g, r, true);
		}

		private void TogglePopup(DeviceBox box)
		{
			if (_popup == box) { ClosePopup(); return; }
			_popup = box;
			_popupStep = 0;
			if (_popTimer == null)
			{
				_popTimer = new Timer { Interval = 15 };
				_popTimer.Tick += (s, e) =>
				{
					if (++_popupStep >= 10) _popTimer.Stop();
					RequestRender();
				};
			}
			_popTimer.Start();
			RequestRender();
		}

		private void ClosePopup()
		{
			if (_popup == null) return;
			_popup = null;
			_popupRect = RectangleF.Empty;
			RequestRender();
		}

		// Cuadro completo (nombre, IP y latencia) sobre el cuadro mini pulsado.
		private void PaintPopup(Graphics g, RectangleF area)
		{
			_popupRect = RectangleF.Empty;
			if (_popup == null) return;
			if (!DeviceBox.Mini || !_popup.Shown || _popup.IsDisposed) { _popup = null; return; }
			RectangleF tile = OnScreen(_popup, _popup.Current);
			float w = Theme.S(132), h = Theme.S(120), k = 0.8f + 0.2f * Ease(_popupStep / 10f);
			float x = Math.Max(Pad, Math.Min(ClientSize.Width - Pad - w, tile.X + tile.Width / 2f - w / 2f));
			float y = Math.Max(area.Y, Math.Min(area.Bottom - h, tile.Y + tile.Height / 2f - h / 2f));
			RectangleF r = new RectangleF(x + w * (1 - k) / 2f, y + h * (1 - k) / 2f, w * k, h * k);
			Gfx.Fill(g, new RectangleF(r.X + Theme.S(2), r.Y + Theme.S(8), r.Width, r.Height), Theme.S(16), Color.FromArgb(110, 0, 0, 0));
			Gfx.Fill(g, r, Theme.S(14), Color.FromArgb(250, Theme.Bar));
			DeviceBox.Mini = false;
			try { _popup.Render(g, r, true); }
			finally { DeviceBox.Mini = true; }
			_popupRect = r;
			DeviceBox shown = _popup;
			Hit hit = AddHit("popup", r, e =>
			{
				if (e.Button == MouseButtons.Right) ShowMenuInBox(shown, 0, 0);
				else ClosePopup();
			}, shown.Details);
			hit.DoubleClick = shown.Open;
		}
	}
}
