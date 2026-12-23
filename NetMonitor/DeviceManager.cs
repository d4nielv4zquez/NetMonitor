using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Windows.Forms;

namespace NetMonitor
{
	public class DeviceManager
	{
		public static Device GetDevice(DeviceBox deviceBox)
		{
			Device device = new Device();
			device.Name = deviceBox.BoxName;
			device.Ip = deviceBox.IpName;
			device.TCP = deviceBox.isWeb;
			if (int.TryParse(deviceBox.Port, out var result))
			{
				device.Port = result;
			}
			device.Interval = deviceBox.Interval;
			device.OpcionalLocation = deviceBox.OpcionalLocation;
			device.Orden = deviceBox.Orden;
			device.CircularAvatar = deviceBox.CircularAvatar;
			device.Tipo = deviceBox.Kind.ToString();
			device.Mac = deviceBox.MAC;
			device.Nuevo = deviceBox.IsNew;
			device.Abrir = deviceBox.OpenMode;
			device.Pos = deviceBox.Position;
			return device;
		}

		public static Device GetDeviceFromIP(IPAddress address)
		{
			Device result = null;
			foreach (Control control in frmMain.frm.DeviceContainer.Controls)
			{
				if (control is DeviceBox)
				{
					DeviceBox deviceBox = (DeviceBox)control;
					if (deviceBox.IpName == address.ToString())
					{
						return deviceBox.Device;
					}
				}
			}
			return result;
		}

		public static DeviceBox GetBoxFromIP(IPAddress address)
		{
			DeviceBox result = null;
			foreach (Control control in frmMain.frm.DeviceContainer.Controls)
			{
				if (control is DeviceBox)
				{
					DeviceBox deviceBox = (DeviceBox)control;
					if (deviceBox.IpName == address.ToString())
					{
						return deviceBox;
					}
				}
			}
			return result;
		}

		public static int GetDeviceCount()
		{
			int num = 0;
			for (int i = 0; i < frmMain.frm.DeviceContainer.Controls.Count; i++)
			{
				if (frmMain.frm.DeviceContainer.Controls[i] is DeviceBox)
				{
					num++;
				}
			}
			return num;
		}

		public static string GetAvatarFromOrden(string name)
		{
			string result = "";
			if (!Directory.Exists(modCommon.CurrentDirectory + "/Data/Images/"))
			{
				Directory.CreateDirectory(modCommon.CurrentDirectory + "/Data/Images/");
				return "";
			}
			string[] files = Directory.GetFiles(modCommon.CurrentDirectory + "/Data/Images/");
			string[] array = files;
			foreach (string text in array)
			{
				if (text.Contains(frmMain.CurrentSection + "_" + name + ".png"))
				{
					result = text;
				}
			}
			return result;
		}

		public static ImageType GetImageType(string imageFile)
		{
			string extension = Path.GetExtension(imageFile);
			if (extension.ToUpper() == ".JPG")
			{
				return ImageType.JPG;
			}
			if (extension.ToUpper() == ".PNG")
			{
				return ImageType.PNG;
			}
			if (extension.ToUpper() == ".ICO")
			{
				return ImageType.ICO;
			}
			if (extension.ToUpper() == ".GIF")
			{
				return ImageType.GIF;
			}
			return ImageType.PNG;
		}

		public static Image GetDeviceImage(DeviceBox device)
		{
			Image result = null;
			string avatarFromOrden = GetAvatarFromOrden(device.Name);
			if (File.Exists(avatarFromOrden))
			{
				switch (GetImageType(avatarFromOrden))
				{
				case ImageType.JPG:
					result = modCommon.ImageFromFile(avatarFromOrden);
					break;
				case ImageType.PNG:
					result = modCommon.ImageFromFile(avatarFromOrden);
					break;
				case ImageType.ICO:
					try
					{
						result = new Icon(avatarFromOrden, 1000, 1000).ToBitmap();
					}
					catch (Exception)
					{
						result = Bitmap.FromHicon(new Icon(avatarFromOrden).Handle);
					}
					break;
				case ImageType.GIF:
					result = modCommon.ImageFromFile(avatarFromOrden);
					break;
				default:
					result = modCommon.ImageFromFile(avatarFromOrden);
					break;
				}
			}
			return result;
		}
	}
}
