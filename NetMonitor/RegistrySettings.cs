using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NetMonitor
{
	public class RegistrySettings
	{
		private string SubKey = "SOFTWARE\\NetMonitor\\";

		public RegistryKey Registry { get; private set; }

		public object WriteLog { get; private set; }

		public RegistrySettings()
		{
			Registry = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(SubKey, writable: true);
			if (Registry == null)
			{
				Microsoft.Win32.Registry.CurrentUser.CreateSubKey(SubKey);
				frmMain.MinimizeWhenClose = false;
				frmMain.LaunchWindowsStart = false;
				frmMain.FirstLaunch = false;
				frmMain.CurrentSection = "Device";
				frmMain.Key = "F8";
				frmMain.ShowInLeft = false;
				frmMain.OpacityForm = 100.0;
				frmMain.Timeout = 2000;
				frmMain.BufferSize = 32;
				frmMain.TTL = 32;
				frmMain.CustomSound = false;
				frmMain.CustomSoundPatch = "";
				frmMain.ShowTopPanel = true;
			}
		}

		public int ReadInt(string name, int fallback)
		{
			using (RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(SubKey))
			{
				int value;
				return int.TryParse(key?.GetValue(name)?.ToString(), out value) ? value : fallback;
			}
		}

		public bool ReadBool(string name, bool fallback)
		{
			using (RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(SubKey))
			{
				bool value;
				return bool.TryParse(key?.GetValue(name)?.ToString(), out value) ? value : fallback;
			}
		}

		public void Write(string name, object value)
		{
			using (RegistryKey key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(SubKey))
			{
				key.SetValue(name, value.ToString());
			}
		}

		public void SaveSettings()
		{
			Registry = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(SubKey, writable: true);
			try
			{
				Registry.SetValue("MinimizeWhenClose", frmMain.MinimizeWhenClose.ToString());
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message);
			}
			try
			{
				Registry.SetValue("LaunchWindowsStart", frmMain.LaunchWindowsStart.ToString());
			}
			catch (Exception ex2)
			{
				MessageBox.Show(ex2.Message);
			}
			try
			{
				Registry.SetValue("CurrentSection", frmMain.CurrentSection.ToString());
			}
			catch (Exception ex3)
			{
				MessageBox.Show(ex3.Message);
			}
			try
			{
				Registry.SetValue("Key", frmMain.Key.ToString());
			}
			catch (Exception ex4)
			{
				MessageBox.Show(ex4.Message);
			}
			try
			{
				Registry.SetValue("ShowInLeft", frmMain.ShowInLeft.ToString());
			}
			catch (Exception ex5)
			{
				MessageBox.Show(ex5.Message);
			}
			try
			{
				Registry.SetValue("OpacityForm", frmMain.OpacityForm.ToString());
			}
			catch (Exception ex6)
			{
				MessageBox.Show(ex6.Message);
			}
			try
			{
				Registry.SetValue("Timeout", frmMain.Timeout.ToString());
			}
			catch (Exception ex7)
			{
				MessageBox.Show(ex7.Message);
			}
			try
			{
				Registry.SetValue("BufferSize", frmMain.BufferSize.ToString());
			}
			catch (Exception ex8)
			{
				MessageBox.Show(ex8.Message);
			}
			try
			{
				Registry.SetValue("TTL", frmMain.TTL.ToString());
			}
			catch (Exception ex9)
			{
				MessageBox.Show(ex9.Message);
			}
			try
			{
				Registry.SetValue("CustomSound", frmMain.CustomSound.ToString());
			}
			catch (Exception ex10)
			{
				MessageBox.Show(ex10.Message);
			}
			try
			{
				Registry.SetValue("CustomSoundPatch", frmMain.CustomSoundPatch.ToString());
			}
			catch (Exception ex11)
			{
				MessageBox.Show(ex11.Message);
			}
			try
			{
				Registry.SetValue("ShowTopPanel", frmMain.ShowTopPanel.ToString());
			}
			catch (Exception ex12)
			{
				MessageBox.Show(ex12.Message);
			}
		}

		public void CargarSettings()
		{
			using (RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(SubKey))
			{
				Func<string, string> read = name => key?.GetValue(name)?.ToString();
				bool b;
				int n;
				double d;
				if (bool.TryParse(read("LaunchWindowsStart"), out b)) frmMain.LaunchWindowsStart = b;
				if (bool.TryParse(read("MinimizeWhenClose"), out b)) frmMain.MinimizeWhenClose = b;
				if (bool.TryParse(read("ShowInLeft"), out b)) frmMain.ShowInLeft = b;
				if (bool.TryParse(read("CustomSound"), out b)) frmMain.CustomSound = b;
				if (bool.TryParse(read("ShowTopPanel"), out b)) frmMain.ShowTopPanel = b;
				if (int.TryParse(read("Timeout"), out n) && n > 0) frmMain.Timeout = n;
				if (int.TryParse(read("BufferSize"), out n) && n > 0) frmMain.BufferSize = n;
				if (int.TryParse(read("TTL"), out n) && n > 0) frmMain.TTL = n;
				if (double.TryParse(read("OpacityForm"), out d) && d > 0) frmMain.OpacityForm = d > 1 ? 1.0 : d;
				if (!string.IsNullOrEmpty(read("CurrentSection"))) frmMain.CurrentSection = read("CurrentSection");
				if (!string.IsNullOrEmpty(read("Key"))) frmMain.Key = read("Key");
				frmMain.CustomSoundPatch = read("CustomSoundPatch") ?? "";
			}
		}
	}
}
