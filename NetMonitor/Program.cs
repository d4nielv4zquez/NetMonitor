using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace NetMonitor
{
	internal static class Program
	{
		public static int ShowMessage { get; private set; }

		[STAThread]
		private static void Main()
		{
			try { ShowMessage = RegisterWindowMessage("NetMonitor.App.Show"); }
			catch (DllNotFoundException) { }
			catch (EntryPointNotFoundException) { }
			bool first;
			using (new Mutex(true, "Local\\NetMonitor.App", out first))
			{
				if (!first)
				{
					// Pide a la instancia abierta que muestre su ventana.
					PostMessage((IntPtr)0xFFFF, ShowMessage, IntPtr.Zero, IntPtr.Zero);
					return;
				}
				// Un error inesperado se anota en Data\\error.log y se avisa, en lugar de abrir el cuadro de .NET.
				Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
				Application.ThreadException += (s, e) => ErrorLog.Report("Error en la aplicación", e.Exception);
				AppDomain.CurrentDomain.UnhandledException += (s, e) => ErrorLog.Write("Error no controlado", e.ExceptionObject as Exception);
				Application.EnableVisualStyles();
				Application.SetCompatibleTextRenderingDefault(false);
				AppSettings a = AppSettings.Current;
				Theme.Apply(a.Mode, a.Skin);
				Theme.SetUiScale(AppSettings.Current.UiScale);
				Application.Run(new frmMain());
			}
		}

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern int RegisterWindowMessage(string name);

		[DllImport("user32.dll")]
		private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
	}

	internal static class ErrorLog
	{
		private static DateTime _lastShown = DateTime.MinValue;

		public static void Write(string where, Exception ex)
		{
			try
			{
				string dir = Path.Combine(modCommon.CurrentDirectory, "Data");
				Directory.CreateDirectory(dir);
				File.AppendAllText(Path.Combine(dir, "error.log"), DateTime.Now + " · " + where + Environment.NewLine + (ex == null ? "" : ex.ToString()) + Environment.NewLine + Environment.NewLine);
			}
			catch (Exception) { }
		}

		// Anota el error y avisa como máximo una vez cada 5 segundos.
		public static void Report(string where, Exception ex)
		{
			Write(where, ex);
			if (DateTime.UtcNow - _lastShown < TimeSpan.FromSeconds(5)) return;
			_lastShown = DateTime.UtcNow;
			try { MessageBox.Show(where + ": " + (ex == null ? "" : ex.Message) + "\n\nSe anotó en Data\\error.log.", "NetMonitor", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
			catch (Exception) { }
		}
	}
}
