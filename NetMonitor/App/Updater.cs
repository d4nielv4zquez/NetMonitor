using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace NetMonitor
{
	// Actualización desde las publicaciones (releases) del repositorio en GitHub.
	internal static class Updater
	{
		internal static string ApiUrl = "https://api.github.com/repos/d4nielv4zquez/NetMonitor/releases?per_page=30";
		// Solo se descargan archivos publicados en este repositorio.
		internal static string DownloadPrefix = "https://github.com/d4nielv4zquez/NetMonitor/releases/download/";
		private static DateTime _checked = DateTime.MinValue;
		private static bool _checking;

		internal class Release
		{
			public Version Version;
			public string Tag = "", Notes = "", Url = "", Sha256 = "";
			public long Size;
		}

		private static HttpWebRequest Request(string url)
		{
			ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
			HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
			request.UserAgent = "NetMonitor/" + Product.Version;
			request.Timeout = request.ReadWriteTimeout = 20000;
			return request;
		}

		// "v6.7" → 6.7
		private static Version Parse(string tag)
		{
			string digits = (tag ?? "").TrimStart('v', 'V').Split('-', ' ')[0];
			if (digits.IndexOf('.') < 0) digits += ".0";
			Version version;
			return Version.TryParse(digits, out version) ? version : null;
		}

		private static string Text(Dictionary<string, object> d, string key)
		{
			object v;
			return d.TryGetValue(key, out v) && v != null ? v.ToString() : "";
		}

		// La versión más nueva que la instalada (incluidas las marcadas como pre-release), o null.
		public static async Task<Release> Check()
		{
			string json;
			try
			{
				using (WebResponse response = await Request(ApiUrl).GetResponseAsync())
				using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
					json = await reader.ReadToEndAsync();
			}
			catch (WebException ex)
			{
				HttpWebResponse answer = ex.Response as HttpWebResponse;
				if (answer != null && ((int)answer.StatusCode == 403 || (int)answer.StatusCode == 429))
					throw new InvalidOperationException("GitHub limita las consultas desde su conexión. Pruebe de nuevo en una hora.");
				throw;
			}
			object[] list = new JavaScriptSerializer { MaxJsonLength = 4000000 }.DeserializeObject(json) as object[];
			if (list == null) throw new InvalidOperationException("Respuesta no válida de GitHub.");
			Version current = Parse(Product.Version);
			Release best = null;
			foreach (object item in list)
			{
				var release = item as Dictionary<string, object>;
				if (release == null || Text(release, "draft") == "True") continue;
				Version version = Parse(Text(release, "tag_name"));
				if (version == null || version <= current || (best != null && version <= best.Version)) continue;
				object raw;
				if (!release.TryGetValue("assets", out raw) || !(raw is object[])) continue;
				foreach (object a in (object[])raw)
				{
					var asset = a as Dictionary<string, object>;
					if (asset == null) continue;
					string name = Text(asset, "name").ToLowerInvariant(), url = Text(asset, "browser_download_url"), digest = Text(asset, "digest");
					// El instalador: un .exe con «instal» en el nombre.
					if (!name.EndsWith(".exe") || !name.Contains("instal") || !url.StartsWith(DownloadPrefix, StringComparison.OrdinalIgnoreCase)) continue;
					long size;
					long.TryParse(Text(asset, "size"), out size);
					best = new Release { Version = version, Tag = Text(release, "tag_name"), Notes = Text(release, "body"), Url = url, Size = size, Sha256 = digest.StartsWith("sha256:") ? digest.Substring(7) : "" };
					break;
				}
			}
			_checked = DateTime.UtcNow;
			return best;
		}

		// Descarga a la carpeta temporal y comprueba tamaño y huella SHA-256 antes de darlo por bueno.
		public static async Task<string> Download(Release release, Action<int> progress)
		{
			if (release.Sha256.Length != 64) throw new InvalidOperationException("La publicación no trae huella SHA-256 para verificarla. Descárguela a mano desde GitHub.");
			string folder = Path.Combine(Path.GetTempPath(), "NetMonitor_actualizacion");
			Directory.CreateDirectory(folder);
			string file = Path.Combine(folder, "NetMonitor_Instalador_" + release.Version + ".exe");
			using (WebResponse response = await Request(release.Url).GetResponseAsync())
			using (Stream input = response.GetResponseStream())
			using (FileStream output = new FileStream(file, FileMode.Create))
			{
				byte[] buffer = new byte[65536];
				long total = release.Size > 0 ? release.Size : response.ContentLength, done = 0;
				int read;
				while ((read = await input.ReadAsync(buffer, 0, buffer.Length)) > 0)
				{
					output.Write(buffer, 0, read);
					done += read;
					if (done > 100L * 1024 * 1024) throw new InvalidOperationException("La descarga es demasiado grande.");
					if (total > 0 && progress != null) progress((int)Math.Min(100, done * 100 / total));
				}
			}
			string hash;
			using (SHA256 sha = SHA256.Create())
			using (FileStream check = File.OpenRead(file)) hash = BitConverter.ToString(sha.ComputeHash(check)).Replace("-", "");
			if (!hash.Equals(release.Sha256, StringComparison.OrdinalIgnoreCase) || (release.Size > 0 && new FileInfo(file).Length != release.Size))
			{
				File.Delete(file);
				throw new InvalidOperationException("El archivo descargado no coincide con el publicado. No se instaló nada.");
			}
			return file;
		}

		// Abre el instalador sobre la carpeta actual y cierra la aplicación.
		public static void Install(string file)
		{
			Process.Start(new ProcessStartInfo(file, "/D=\"" + modCommon.CurrentDirectory.TrimEnd('\\', '/') + "\"") { UseShellExecute = true });
			frmMain.frm.Quit();
		}

		// Aviso como mucho una vez al día, con Internet.
		public static async void AutoCheck()
		{
			if (_checking || !AppSettings.Current.CheckUpdates || DateTime.UtcNow - _checked < TimeSpan.FromHours(24)) return;
			_checking = true;
			_checked = DateTime.UtcNow;
			try
			{
				Release release = await Check();
				if (release != null) frmMain.frm.AnnounceUpdate(release.Version.ToString());
			}
			catch (Exception ex) { Debug.WriteLine(ex.Message); }
			_checking = false;
		}

		public static void Display()
		{
			using (frmUpdate form = new frmUpdate()) form.ShowDialog();
		}

		private class frmUpdate : Form
		{
			private readonly Label _status;
			private readonly TextBox _notes;
			private readonly Panel _fill;
			private readonly IconButton _action;
			private Release _release;
			private bool _busy;

			public frmUpdate()
			{
				Text = "Actualización";
				FormBorderStyle = FormBorderStyle.None;
				StartPosition = FormStartPosition.CenterScreen;
				AutoScaleMode = AutoScaleMode.None;
				ShowInTaskbar = false;
				TopMost = true;
				KeyPreview = true;
				BackColor = Theme.Back;
				ClientSize = new Size(Theme.S(460), Theme.S(390));
				KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape && !_busy) Close(); };
				Shown += (s, e) => { Theme.RoundCorners(this); Search(); };
				ConfigHeader head = new ConfigHeader { Bounds = new Rectangle(0, 0, ClientSize.Width, Theme.S(70)), BackColor = Theme.Back, Title = "Actualización", Hint = "Versión instalada: " + Product.Version };
				head.CloseClicked += () => { if (!_busy) Close(); };
				_status = new Label { Text = "Buscando en GitHub…", ForeColor = Theme.Text, Font = new Font("Segoe UI", 10f * Theme.UiScale, FontStyle.Bold), Bounds = new Rectangle(Theme.S(18), Theme.S(78), Theme.S(424), Theme.S(42)) };
				_notes = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Theme.Card, ForeColor = Theme.Text, Font = new Font("Segoe UI", 9f * Theme.UiScale), Bounds = new Rectangle(Theme.S(18), Theme.S(124), Theme.S(424), Theme.S(180)), Visible = false };
				Panel track = new Panel { BackColor = Theme.Card, Bounds = new Rectangle(Theme.S(18), Theme.S(316), Theme.S(424), Theme.S(6)) };
				_fill = new Panel { BackColor = Theme.Accent, Bounds = new Rectangle(0, 0, 0, Theme.S(6)) };
				track.Controls.Add(_fill);
				_action = new IconButton { Glyph = Glyph.Download, Text = "Actualizar ahora", Filled = true, BackColor = Theme.Back, Visible = false, Bounds = new Rectangle(Theme.S(268), Theme.S(336), Theme.S(174), Theme.S(36)) };
				_action.Click += (s, e) => Update_();
				Controls.AddRange(new Control[] { head, _status, _notes, track, _action });
			}

			protected override void OnFormClosing(FormClosingEventArgs e)
			{
				if (_busy && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
				base.OnFormClosing(e);
			}

			private async void Search()
			{
				try
				{
					_release = await Check();
					if (IsDisposed) return;
					if (_release == null) { _status.Text = "Tiene la última versión publicada."; _status.ForeColor = Theme.Online; return; }
					_status.Text = "Versión " + _release.Version + " disponible · " + Math.Max(1, _release.Size / 1024 / 1024) + " MB";
					_notes.Text = _release.Notes.Length > 0 ? _release.Notes.Replace("\r\n", "\n").Replace("\n", "\r\n") : "Esta publicación no incluye notas.";
					_notes.Visible = _action.Visible = true;
				}
				catch (Exception ex)
				{
					if (IsDisposed) return;
					_status.Text = "No se pudo consultar GitHub: " + ex.Message;
					_status.ForeColor = Theme.Warning;
				}
			}

			private async void Update_()
			{
				if (_busy || _release == null) return;
				_busy = true;
				_action.Enabled = false;
				_status.Text = "Descargando y verificando…";
				try
				{
					string file = await Download(_release, percent => { if (!IsDisposed) _fill.Width = _fill.Parent.Width * percent / 100; });
					_status.Text = "Verificado. Abriendo el instalador…";
					_busy = false;
					Close();
					Install(file);
				}
				catch (Exception ex)
				{
					_busy = false;
					if (IsDisposed) return;
					_fill.Width = 0;
					_action.Enabled = true;
					_status.Text = ex.Message;
					_status.ForeColor = Theme.Warning;
				}
			}
		}
	}
}
