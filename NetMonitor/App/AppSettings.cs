using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Web.Script.Serialization;

namespace NetMonitor
{
	// Ajustes propios de NetMonitor; viajan con la carpeta Data.
	public class AppSettings
	{
		public string Mode { get; set; } = "Oscuro";
		public string Skin { get; set; } = "Grafito";
		public string Outline { get; set; } = "Fino";
		public bool RoundedWindow { get; set; } = true;
		public bool Floating { get; set; }
		public bool ShowInternet { get; set; } = true;
		public bool ShowFilterBar { get; set; } = true;
		public bool ShowFooter { get; set; } = true;
		public int BackgroundOpacity { get; set; } = 72;
		public bool Aero { get; set; }
		public bool StartHidden { get; set; }
		// Región de conexión: 0 = Cuba vía Nauta Hogar / WiFi ETECSA, 1 = Cuba vía alternativa
		// (Starlink / redes privadas), 2 = resto del mundo. -1 solo aparece en archivos antiguos.
		public int Region { get; set; } = -1;
		// Solo para leer archivos de versiones anteriores (antes: Vivo en Cuba sí/no).
		public bool Cuba { get; set; } = true;
		// Región 1: dirección de la página de acceso y puerto que se vigila.
		public string AltUrl { get; set; } = "http://192.168.1.1";
		public int AltPort { get; set; } = 80;
		// No molestar: no se muestran ni suenan avisos hasta esta hora (UTC).
		public string MuteUntil { get; set; } = "";

		public bool AlwaysOnTop { get; set; }

		// IP pública y bandera en el panel de Internet (consulta un servicio externo cuando hay conexión).
		public bool ShowPublicIp { get; set; } = true;
		public string IpApiUrl { get; set; } = "https://ipwho.is/";
		public string FlagUrl { get; set; } = "https://flagcdn.com/w320/{cc}.png";

		// Tamaño de la interfaz en porcentaje (50 a 150).
		public int UiScale { get; set; } = 100;

		// Cómo se indica el estado de cada equipo: 0 = recuadro entero, 1 = punto de color.
		public int StatusStyle { get; set; }
		public static readonly string[] StatusStyleNames = { "Recuadro entero", "Punto de color" };

		// Doble clic según el tipo de equipo (nombre del tipo → web, smb, rdp, winbox, none).
		public Dictionary<string, string> OpenActions { get; set; } = new Dictionary<string, string>();

		public static readonly string[] OpenCodes = { "web", "smb", "rdp", "winbox", "none" };
		public static readonly string[] OpenNames = { "Navegador web", "Explorador (SMB)", "Escritorio remoto", "Winbox", "Ninguna" };

		public static string DefaultOpen(DeviceKind kind)
		{
			switch (kind)
			{
			case DeviceKind.Router:
			case DeviceKind.Camara:
			case DeviceKind.Servidor:
			case DeviceKind.Impresora:
			case DeviceKind.Linux:
				return "web";
			case DeviceKind.TV:
			case DeviceKind.Android:
			case DeviceKind.Apple:
			case DeviceKind.Internet:
				return "none";
			default:
				// Windows, NAS y los equipos sin identificar: carpetas compartidas.
				return "smb";
			}
		}

		public string OpenFor(DeviceKind kind)
		{
			string code;
			if (OpenActions != null && OpenActions.TryGetValue(kind.ToString(), out code) && Array.IndexOf(OpenCodes, code) >= 0) return code;
			return DefaultOpen(kind);
		}

		public void SetOpen(DeviceKind kind, string code)
		{
			if (OpenActions == null) OpenActions = new Dictionary<string, string>();
			if (code == DefaultOpen(kind)) OpenActions.Remove(kind.ToString());
			else OpenActions[kind.ToString()] = code;
		}

		[ScriptIgnore] public bool IsNauta { get { return Region == 0; } }
		[ScriptIgnore] public bool IsAlt { get { return Region == 1; } }
		[ScriptIgnore] public bool IsWorld { get { return Region == 2; } }

		public static readonly string[] RegionNames = { "Cuba · Nauta Hogar / WiFi ETECSA", "Cuba · vía alternativa (Starlink / redes privadas)", "Resto del mundo" };

		[ScriptIgnore]
		public DateTime? MutedUntilUtc
		{
			get
			{
				DateTime d;
				return DateTime.TryParse(MuteUntil, null, System.Globalization.DateTimeStyles.RoundtripKind, out d) ? (DateTime?)d.ToUniversalTime() : null;
			}
		}

		[ScriptIgnore] public bool Muted { get { DateTime? d = MutedUntilUtc; return d.HasValue && d.Value > DateTime.UtcNow; } }

		// Dirección y puerto que se vigilan en la región alternativa.
		public bool TryAltTarget(out string host, out int port)
		{
			host = null;
			port = Math.Max(1, Math.Min(65535, AltPort));
			Uri uri;
			string text = (AltUrl ?? "").Trim();
			if (text.Length == 0) return false;
			if (text.IndexOf("://", StringComparison.Ordinal) < 0) text = "http://" + text;
			if (!Uri.TryCreate(text, UriKind.Absolute, out uri) || string.IsNullOrEmpty(uri.Host)) return false;
			host = uri.Host;
			return true;
		}

		// Dirección que se abre en el navegador (la configurada, con http:// si falta).
		public string AltLoginUrl
		{
			get
			{
				string text = (AltUrl ?? "").Trim();
				if (text.Length == 0) return "";
				return text.IndexOf("://", StringComparison.Ordinal) < 0 ? "http://" + text : text;
			}
		}
		public bool FollowMac { get; set; } = true;
		public bool AutoAddNew { get; set; }
		public int GraceSeconds { get; set; } = 15;

		// Avisa cuando el portal de ETECSA vuelve a responder estando sin Internet.
		public bool NotifyPortal { get; set; } = true;
		// Si la conexión se pierde del todo y vuelve sin Internet, inicia sesión sola con la cuenta guardada.
		public bool AutoReconnect { get; set; }
		public bool NotifyInternetUp { get; set; } = true;
		public bool NotifyInternetDown { get; set; } = true;
		public int ReminderMinutes { get; set; }
		public int LowBalanceMinutes { get; set; } = 10;
		public bool NotifyDeviceDown { get; set; } = true;
		public bool NotifyDeviceUp { get; set; }
		public int LossesToOffline { get; set; } = 2;
		public bool WatchNew { get; set; } = true;
		public int ScanSeconds { get; set; } = 90;
		public bool Balloon { get; set; } = true;
		public bool Sound { get; set; } = true;

		private static AppSettings _current;

		private static string FilePath { get { return Path.Combine(modCommon.CurrentDirectory, "Data", "ajustes.cfg"); } }

		public static AppSettings Current
		{
			get
			{
				if (_current == null)
				{
					try
					{
						if (File.Exists(FilePath)) _current = new JavaScriptSerializer().Deserialize<AppSettings>(File.ReadAllText(FilePath));
					}
					catch (Exception) { }
					if (_current == null) _current = new AppSettings();
					// Archivos de versiones anteriores: Vivo en Cuba sí/no pasa a la región correspondiente.
					if (_current.Region < 0 || _current.Region > 2) _current.Region = _current.Cuba ? 0 : 2;
				}
				return _current;
			}
		}

		public static void Save()
		{
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
				Current.Cuba = Current.Region != 2;
				File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(Current));
			}
			catch (Exception ex) { System.Windows.Forms.MessageBox.Show("No se pudieron guardar los ajustes: " + ex.Message, "NetMonitor"); }
		}

		public static void PlaySound()
		{
			try
			{
				if (frmMain.CustomSound && File.Exists(frmMain.CustomSoundPatch)) new SoundPlayer(frmMain.CustomSoundPatch).Play();
				else SystemSounds.Asterisk.Play();
			}
			catch (Exception) { }
		}
	}
}
