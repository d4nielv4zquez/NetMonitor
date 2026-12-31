using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace NetMonitor
{
	// Novedades de cada versión: se muestran tras instalar y desde Acerca de.
	internal static class Changelog
	{
		private static readonly string[][] Versions =
		{
			new[] { "6.7",
				"+Actualización desde la propia aplicación, con descarga verificada desde GitHub.",
				"+MikroTik: elegir la interfaz, ver redes, etiqueta ETECSA y velocidades Rx/Tx.",
				"*MikroTik: corregido «unknown parameter numbers»." },
			new[] { "6.6",
				"+Ventana de novedades al instalar y en Acerca de.",
				"+Guardar la cuenta del portal sin PIN, si usted quiere.",
				"+Experimental: enlace wlan de MikroTik en la barra de Internet." },
			new[] { "6.5",
				"*Mucho menos consumo de CPU y transiciones más limpias.",
				"*Barra inferior sin gráfica; resalta el tráfico alto." },
			new[] { "6.4",
				"+Arrastrar equipos para ordenarlos y «Siempre en primer plano».",
				"+IP pública y bandera; doble clic en el globo cambia de modo.",
				"+Avatar y WhatsApp por código QR en Acerca de; Configuración renovada.",
				"*Se guarda la opción «Doble clic abre» de cada equipo." },
			new[] { "6.3",
				"+Punto de estado unido a la etiqueta de latencia.",
				"+Vista «Cuadros mini», tamaño ajustable y menús con iconos." }
		};

		private static string Flag { get { return Path.Combine(modCommon.CurrentDirectory, "Data", "novedades.flag"); } }

		public static void ShowIfNew()
		{
			AppSettings a = AppSettings.Current;
			bool installed = File.Exists(Flag);
			if (!installed && a.SeenVersion == Product.Version) return;
			try { File.Delete(Flag); }
			catch (Exception) { }
			a.SeenVersion = Product.Version;
			AppSettings.Save();
			Show();
		}

		public static void Show()
		{
			using (frmChangelog form = new frmChangelog(Versions)) form.ShowDialog();
		}

		private class frmChangelog : Form
		{
			public frmChangelog(string[][] versions)
			{
				Text = "Novedades";
				FormBorderStyle = FormBorderStyle.None;
				StartPosition = FormStartPosition.CenterScreen;
				AutoScaleMode = AutoScaleMode.None;
				ShowInTaskbar = false;
				TopMost = true;
				KeyPreview = true;
				BackColor = Theme.Back;
				ClientSize = new Size(Theme.S(460), Theme.S(480));
				KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter) Close(); };
				Shown += (s, e) => Theme.RoundCorners(this);
				ConfigHeader head = new ConfigHeader { Dock = DockStyle.Top, Height = Theme.S(70), BackColor = Theme.Back, Title = "Novedades", Hint = "Cambios, funciones nuevas y arreglos · versión " + Product.Version };
				head.CloseClicked += Close;
				Panel body = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
				int y = 4;
				foreach (string[] version in versions)
				{
					body.Controls.Add(new Label { Text = "Versión " + version[0], ForeColor = Theme.Accent, Font = new Font("Segoe UI", 10.5f * Theme.UiScale, FontStyle.Bold), Bounds = new Rectangle(Theme.S(18), Theme.S(y), Theme.S(400), Theme.S(22)) });
					y += 28;
					for (int i = 1; i < version.Length; i++)
					{
						bool isNew = version[i][0] == '+';
						body.Controls.Add(new Label { Text = isNew ? "NUEVO" : "MEJORA", ForeColor = Color.White, BackColor = isNew ? Color.FromArgb(46, 120, 230) : Color.FromArgb(30, 150, 110), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 7f * Theme.UiScale, FontStyle.Bold), Bounds = new Rectangle(Theme.S(18), Theme.S(y + 1), Theme.S(54), Theme.S(17)) });
						body.Controls.Add(new Label { Text = version[i].Substring(1), ForeColor = Theme.Text, Font = new Font("Segoe UI", 9f * Theme.UiScale), Bounds = new Rectangle(Theme.S(80), Theme.S(y), Theme.S(350), Theme.S(36)) });
						y += 40;
					}
					y += 10;
				}
				Panel bottom = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(58) };
				IconButton ok = new IconButton { Glyph = Glyph.Check, Text = "Entendido", Filled = true, BackColor = Theme.Back, Bounds = new Rectangle(Theme.S(300), Theme.S(10), Theme.S(142), Theme.S(36)) };
				ok.Click += (s, e) => Close();
				bottom.Controls.Add(ok);
				Controls.Add(body);
				Controls.Add(bottom);
				Controls.Add(head);
			}
		}
	}
}
