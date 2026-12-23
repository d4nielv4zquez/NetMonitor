using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using WebSocketSharp.Server;

namespace NetMonitor
{
	public class MessageProcessor
	{
		private HttpServer server;

		public MessageProcessor()
		{
			server = new HttpServer(28082);
			server.OnGet += OnMessage;
			server.OnPost += OnMessage;
		}

		private void OnMessage(object sender, HttpRequestEventArgs e)
		{
			IPAddress source = e.Request.RemoteEndPoint.Address;
			if (!IsKnown(source))
			{
				e.Response.StatusCode = 403;
				e.Response.Close();
				return;
			}
			string absolutePath = e.Request.Url.AbsolutePath;
			string text = absolutePath;
			string text2 = text;
			if (!(text2 == "/onMessage"))
			{
				if (text2 == "/onPing")
				{
					e.Response.StatusCode = 200;
				}
				else
				{
					e.Response.StatusCode = 400;
				}
				e.Response.Close();
				return;
			}
			if (e.Request.ContentLength64 > 8192)
			{
				e.Response.StatusCode = 413;
				e.Response.Close();
				return;
			}
			byte[] body = GetBody(e.Request.InputStream);
			IPEndPoint remoteEndPoint = e.Request.RemoteEndPoint;
			e.Response.StatusCode = 200;
			e.Response.Close();
			string @string = Encoding.Default.GetString(body);
			frmMain.frm.BeginInvoke((Action)delegate
			{
				Device device = DeviceManager.GetDeviceFromIP(remoteEndPoint.Address);
				string from = device == null ? remoteEndPoint.Address.ToString() : device.Name;
				modCommon.Show(@string, frmMessage.TypeMessage.UserMessage, "Message received from " + from, remoteEndPoint.Address);
			});
		}

		private static bool IsKnown(IPAddress address)
		{
			if (IPAddress.IsLoopback(address)) return true;
			string text = address.ToString();
			return (bool)frmMain.frm.Invoke((Func<bool>)(() => frmMain.frm.DeviceContainer.Controls.OfType<DeviceBox>().Any(b => b.IpName == text)));
		}

		private byte[] GetBody(Stream inputStream)
		{
			MemoryStream memoryStream = new MemoryStream();
			using (Stream stream = inputStream)
			{
				stream.CopyTo(memoryStream);
			}
			return memoryStream.ToArray();
		}

		public bool Start()
		{
			try
			{
				server.Start();
				return true;
			}
			catch
			{
			}
			return false;
		}
	}
}
