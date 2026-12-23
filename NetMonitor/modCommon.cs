using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.VisualBasic.CompilerServices;

namespace NetMonitor
{
	internal class modCommon
	{
		public struct MacIpPair
		{
			public string MacAddress;

			public string IpAddress;
		}

		private static Image image1;

		private static Bitmap bitmap;

		private static Process currentProcess;

		public static readonly Regex regex_0 = new Regex("((?:25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9])\\.(?:25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9])\\.(?:25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9])\\.(?:25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9]))", RegexOptions.IgnoreCase | RegexOptions.Compiled);

		public static string CurrentDirectory
		{
			get { return AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar); }
		}

		public static bool Hackerprod => Environment.UserName == "Hackerprod";

		public static bool IsActiveMainWindow()
		{
			return (IntPtr)GetForegroundwindowHandle() == frmMain.frm.Handle;
		}

		public static long GetForegroundwindowHandle()
		{
			return (long)GetForegroundWindow();
		}

		[DllImport("user32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
		private static extern IntPtr GetForegroundWindow();

		public static string GetMacAddress(string ipAddress)
		{
			string empty = string.Empty;
			Process process = new Process();
			process.StartInfo.FileName = "arp";
			process.StartInfo.Arguments = "-a " + ipAddress;
			process.StartInfo.UseShellExecute = false;
			process.StartInfo.RedirectStandardOutput = true;
			process.StartInfo.CreateNoWindow = true;
			process.Start();
			string text = process.StandardOutput.ReadToEnd();
			string[] array = text.Split(new char[1] { '-' });
			if (array.Length >= 8)
			{
				return array[3].Substring(Math.Max(0, array[3].Length - 2)) + "-" + array[4] + "-" + array[5] + "-" + array[6] + "-" + array[7] + "-" + array[8].Substring(0, 2);
			}
			return "not found";
		}

		public static string GetMacAddress(IPAddress address)
		{
			try
			{
				int destIpAddress = BitConverter.ToInt32(address.GetAddressBytes(), 0);
				int srcIpAddress = BitConverter.ToInt32(IPAddress.Any.GetAddressBytes(), 0);
				byte[] array = new byte[6];
				int macAddressLength = array.Length;
				if (SendArp(destIpAddress, srcIpAddress, array, ref macAddressLength) != 0)
				{
					return "";
				}
				PhysicalAddress physicalAddress = new PhysicalAddress(array);
				return BitConverter.ToString(array).Replace('-', ':');
			}
			catch (Exception)
			{
				return "";
			}
		}

		[DllImport("Iphlpapi.dll", EntryPoint = "SendARP")]
		private static extern int SendArp(int destIpAddress, int srcIpAddress, byte[] macAddress, ref int macAddressLength);

		public static string GetMacByIp(string ip)
		{
			List<MacIpPair> allMacAddressesAndIppairs = GetAllMacAddressesAndIppairs();
			int num = allMacAddressesAndIppairs.FindIndex((MacIpPair x) => x.IpAddress == ip);
			if (num >= 0)
			{
				return allMacAddressesAndIppairs[num].MacAddress.ToUpper();
			}
			return null;
		}

		public static List<MacIpPair> GetAllMacAddressesAndIppairs()
		{
			List<MacIpPair> list = new List<MacIpPair>();
			Process process = new Process();
			process.StartInfo.FileName = "arp";
			process.StartInfo.Arguments = "-a ";
			process.StartInfo.UseShellExecute = false;
			process.StartInfo.RedirectStandardOutput = true;
			process.StartInfo.CreateNoWindow = true;
			process.Start();
			string input = process.StandardOutput.ReadToEnd();
			string pattern = "(?<ip>([0-9]{1,3}\\.?){4})\\s*(?<mac>([a-f0-9]{2}-?){6})";
			foreach (Match item in Regex.Matches(input, pattern, RegexOptions.IgnoreCase))
			{
				list.Add(new MacIpPair
				{
					MacAddress = item.Groups["mac"].Value,
					IpAddress = item.Groups["ip"].Value
				});
			}
			return list;
		}

		internal static string BoolToString(bool text)
		{
			if (text)
			{
				return "1";
			}
			return "0";
		}

		public static string GetHostName(string ipAddress)
		{
			try
			{
				IPHostEntry hostEntry = Dns.GetHostEntry(ipAddress);
				if (hostEntry != null)
				{
					return hostEntry.HostName;
				}
			}
			catch
			{
			}
			return null;
		}

		internal static string FirstUpper(string text)
		{
			string text2 = "";
			for (int i = 0; i < text.Count(); i++)
			{
				text2 = ((i != 0) ? (text2 + text[i].ToString().ToLower()) : (text2 + text[i].ToString().ToUpper()));
			}
			return text2;
		}

		internal static bool GetBool(string boolean)
		{
			switch (boolean.ToLower())
			{
			case "1":
				return true;
			case "true":
				return true;
			case "0":
				return false;
			case "false":
				return false;
			default:
				return false;
			}
		}

		[DllImport("wininet.dll")]
		private static extern bool InternetGetConnectedState(out int Description, int ReversedValue);

		internal static bool IsCableConnected()
		{
			int Description;
			return InternetGetConnectedState(out Description, 0);
		}

		internal static void Show(object v = null, frmMessage.TypeMessage type = frmMessage.TypeMessage.Normal, string header = "", IPAddress ipaddress = null)
		{
			frmMessage frmMessage2 = new frmMessage(v.ToString(), type, header, ipaddress);
			frmMessage2.ShowDialog();
		}

		internal static void Write(object ticks)
		{
			frmMain.frm.Write(ticks);
		}

		internal static void Save(string text)
		{
			File.WriteAllText("Saved.txt", text);
		}

		public static SizeF GetTextSize(string text, Font font)
		{
			using (Graphics graphics = Graphics.FromImage(new Bitmap(1, 1)))
			{
				return graphics.MeasureString(text, font);
			}
		}

		internal static List<string> ReadAllLines(string FilePath)
		{
			List<string> list = new List<string>();
			byte[] bytes = File.ReadAllBytes(FilePath);
			string @string = Encoding.Default.GetString(bytes);
			TextBox textBox = new TextBox
			{
				Text = @string
			};
			for (int i = 0; i < textBox.Lines.Count(); i++)
			{
				list.Add(textBox.Lines[i]);
			}
			return list;
		}

		internal static void ShowBars(bool @checked)
		{
			frmMain.ShowTopPanel = @checked;
			frmMain.frm.TopPanel.Visible = @checked;
			frmMain.frm.PanelBottom.Visible = @checked;
		}

		internal static void WriteAllLines(string FilePath, List<string> line)
		{
			string text = "";
			for (int i = 0; i < line.Count; i++)
			{
				text = ((i != line.Count - 1) ? (text + line[i] + Environment.NewLine) : (text + line[i]));
			}
			byte[] bytes = Encoding.Default.GetBytes(text);
			FileStream fileStream = new FileStream(FilePath, FileMode.OpenOrCreate);
			fileStream.Write(bytes, 0, bytes.Length);
			fileStream.Close();
		}

		public static Image ImageFromFile(string filePath)
		{
			Image result = null;
			try
			{
				Image image = Image.FromStream(new MemoryStream(File.ReadAllBytes(filePath)));
				result = new Bitmap(image, image.Size);
				return result;
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
				return result;
			}
		}

		public static Image CropToCircle(Image image)
		{
			checked
			{
				try
				{
					if (image == null)
					{
						image1 = null;
					}
					else
					{
						int width = image.Width;
						Bitmap bitmap = new Bitmap(image.Width, image.Height);
						using (Graphics graphics = Graphics.FromImage(bitmap))
						{
							graphics.Clear(Color.Transparent);
							graphics.SmoothingMode = SmoothingMode.HighQuality;
							graphics.CompositingQuality = CompositingQuality.HighQuality;
							graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
							using (Brush brush = new TextureBrush(image))
							{
								using (GraphicsPath graphicsPath = new GraphicsPath())
								{
									graphicsPath.AddArc(-1, -1, width, width, 180f, 90f);
									graphicsPath.AddArc(bitmap.Width - width, -1, width, width, 270f, 90f);
									graphicsPath.AddArc(bitmap.Width - width, bitmap.Height - width, width, width, 0f, 90f);
									graphicsPath.AddArc(-1, bitmap.Height - width, width, width, 90f, 90f);
									graphics.FillPath(brush, graphicsPath);
								}
							}
							image1 = bitmap;
						}
					}
				}
				catch
				{
				}
				return image1;
			}
		}

		internal static string GetMacAddress(object remoteAddress)
		{
			throw new NotImplementedException();
		}

		public static void Resize(string sourcePath, int maxWidth, int maxHeight, string destPath)
		{
			try
			{
				Resize(new Bitmap(sourcePath), maxWidth, maxHeight, destPath);
			}
			catch (Exception ex)
			{
				ProjectData.SetProjectError(ex);
				Exception ex2 = ex;
				ProjectData.ClearProjectError();
			}
		}

		public static void Resize(Bitmap image, int maxWidth, int maxHeight, string destPath)
		{
			checked
			{
				try
				{
					int width = image.Width;
					int height = image.Height;
					float val = (float)maxWidth / (float)width;
					float val2 = (float)maxHeight / (float)height;
					float num = Math.Min(val, val2);
					int width2 = (int)Math.Round((float)width * num);
					int height2 = (int)Math.Round((float)height * num);
					bitmap = new Bitmap(width2, height2, PixelFormat.Format24bppRgb);
					using (Graphics graphics = Graphics.FromImage(bitmap))
					{
						graphics.CompositingQuality = CompositingQuality.HighQuality;
						graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
						graphics.SmoothingMode = SmoothingMode.HighQuality;
						graphics.DrawImage(image, 0, 0, width2, height2);
					}
					ImageCodecInfo encoderInfo = GetEncoderInfo(ImageFormat.Jpeg);
					System.Drawing.Imaging.Encoder quality = System.Drawing.Imaging.Encoder.Quality;
					EncoderParameters encoderParameters = new EncoderParameters(1);
					EncoderParameter encoderParameter = new EncoderParameter(quality, 75L);
					encoderParameters.Param[0] = encoderParameter;
					bitmap.Save(destPath, encoderInfo, encoderParameters);
				}
				catch (Exception ex)
				{
					ProjectData.SetProjectError(ex);
					Exception ex2 = ex;
					ProjectData.ClearProjectError();
				}
			}
		}

		private static ImageCodecInfo GetEncoderInfo(ImageFormat format)
		{
			return ImageCodecInfo.GetImageDecoders().SingleOrDefault((ImageCodecInfo c) => c.FormatID == format.Guid);
		}

		public static string ConvertHtmlTotext(string source)
		{
			try
			{
				string text = source.Replace("\r", " ");
				text = text.Replace("\n", " ");
				text = text.Replace("\t", string.Empty);
				text = Regex.Replace(text, "( )+", " ");
				text = Regex.Replace(text, "<( )*head([^>])*>", "<head>", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(<( )*(/)( )*head( )*>)", "</head>", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(<head>).*(</head>)", string.Empty, RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "<( )*script([^>])*>", "<script>", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(<( )*(/)( )*script( )*>)", "</script>", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(<script>).*(</script>)", string.Empty, RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "<( )*style([^>])*>", "<style>", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(<( )*(/)( )*style( )*>)", "</style>", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(<style>).*(</style>)", string.Empty, RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "<( )*td([^>])*>", "\t", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "<( )*br( )*>", "\r", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "<( )*li( )*>", "\r", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "<( )*div([^>])*>", "\r\r", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "<( )*tr([^>])*>", "\r\r", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "<( )*p([^>])*>", "\r\r", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "<[^>]*>", string.Empty, RegexOptions.IgnoreCase);
				text = Regex.Replace(text, " ", " ", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "&bull;", " * ", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "&lsaquo;", "<", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "&rsaquo;", ">", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "&trade;", "(tm)", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "&frasl;", "/", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "&lt;", "<", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "&gt;", ">", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "&copy;", "(c)", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "&reg;", "(r)", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "&(.{2,6});", string.Empty, RegexOptions.IgnoreCase);
				text = text.Replace("\n", "\r");
				text = Regex.Replace(text, "(\r)( )+(\r)", "\r\r", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(\t)( )+(\t)", "\t\t", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(\t)( )+(\r)", "\t\r", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(\r)( )+(\t)", "\r\t", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(\r)(\t)+(\r)", "\r\r", RegexOptions.IgnoreCase);
				text = Regex.Replace(text, "(\r)(\t)+", "\r\t", RegexOptions.IgnoreCase);
				string text2 = "\r\r\r";
				string text3 = "\t\t\t\t\t";
				for (int i = 0; i < text.Length; i++)
				{
					text = text.Replace(text2, "\r\r");
					text = text.Replace(text3, "\t\t\t\t");
					text2 += "\r";
					text3 += "\t";
				}
				return text;
			}
			catch
			{
				MessageBox.Show("Error");
				return source;
			}
		}

		public static string GetPatch()
		{
			try
			{
				currentProcess = Process.GetCurrentProcess();
				return new FileInfo(currentProcess.MainModule.FileName).Directory.FullName;
			}
			finally
			{
				currentProcess = null;
			}
		}

		internal static bool IsValidIp(string ip)
		{
			if (string.IsNullOrEmpty(ip))
			{
				return false;
			}
			return regex_0.IsMatch(ip);
		}

		public static Bitmap ChangeOpacity(Image img, float opacityvalue)
		{
			Bitmap result = null;
			try
			{
				Bitmap bitmap = new Bitmap(img.Width, img.Height);
				Graphics graphics = Graphics.FromImage(bitmap);
				ColorMatrix newColorMatrix = new ColorMatrix
				{
					Matrix33 = opacityvalue
				};
				ImageAttributes imageAttributes = new ImageAttributes();
				imageAttributes.SetColorMatrix(newColorMatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
				graphics.DrawImage(img, new Rectangle(0, 0, bitmap.Width, bitmap.Height), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, imageAttributes);
				graphics.Dispose();
				result = bitmap;
				return result;
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
				return result;
			}
		}

		public static void ReleaseMemory()
		{
			try
			{
				SetProcessWorkingSetSize(GetCurrentProcess(), -1, -1);
			}
			catch (Exception ex)
			{
				object obj = ex;
				ProjectData.SetProjectError((Exception)obj);
				Exception ex2 = (Exception)obj;
				ProjectData.ClearProjectError();
			}
		}

		[DllImport("KERNEL32.DLL", CallingConvention = CallingConvention.StdCall, SetLastError = true)]
		private static extern bool SetProcessWorkingSetSize(IntPtr pProcess, int dwMinimumWorkingSetSize, int dwMaximumWorkingSetSize);

		[DllImport("KERNEL32.DLL", CallingConvention = CallingConvention.StdCall, SetLastError = true)]
		private static extern IntPtr GetCurrentProcess();

		public static string LongToMbytes(long lBytes)
		{
			StringBuilder stringBuilder = new StringBuilder();
			string arg = "Bytes";
			if (lBytes > 1024)
			{
				string arg2;
				float num;
				if (lBytes < 1048576)
				{
					arg2 = "KB";
					num = Convert.ToSingle(lBytes) / 1024f;
				}
				else
				{
					arg2 = "MB";
					num = Convert.ToSingle(lBytes) / 1048576f;
				}
				stringBuilder.AppendFormat("{0:0.0} {1}", num, arg2);
			}
			else
			{
				float num2 = Convert.ToSingle(lBytes);
				stringBuilder.AppendFormat("{0:0} {1}", num2, arg);
			}
			return stringBuilder.ToString();
		}
	}
}
