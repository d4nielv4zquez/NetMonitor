using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;

namespace NetMonitor
{
	public class PortScanner
	{
		public delegate void ScannedPortEventHandler(int port, long miliseconds);

		public delegate void ScannerFinishedEventHandler();

		private ProgressBar progressBarCheck;

		public static ManualResetEvent connectDone = new ManualResetEvent(initialState: false);

		public event ScannedPortEventHandler ClosedPortScanned;

		public event ScannedPortEventHandler OpenPortScanned;

		public event ScannedPortEventHandler FailedPortScanned;

		public event ScannedPortEventHandler ScannerFinished;

		public PortScanner(string Host, int Min, int Max, int TimeOut, ProgressBar progress)
		{
			try
			{
				progressBarCheck = progress;
				int num = 0;
				progressBarCheck.Maximum = Max - Min + 1;
				progressBarCheck.Value = 0;
				IPAddress address = IPAddress.Parse(Host);
				for (int i = Min; i <= Max; i++)
				{
					IPEndPoint remoteEP = new IPEndPoint(address, i);
					Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
					IAsyncResult asyncResult = socket.BeginConnect(remoteEP, ConnectCallback, socket);
					if (!asyncResult.AsyncWaitHandle.WaitOne(TimeOut, exitContext: false))
					{
						socket.Close();
						this.ClosedPortScanned(i, 0L);
						progressBarCheck.Value++;
					}
					else
					{
						socket.Close();
						this.OpenPortScanned(i, 0L);
						num++;
						progressBarCheck.Value++;
					}
				}
			}
			catch
			{
			}
		}

		private static void ConnectCallback(IAsyncResult ar)
		{
			try
			{
				Socket socket = (Socket)ar.AsyncState;
				socket.EndConnect(ar);
				connectDone.Set();
			}
			catch
			{
			}
		}

		public void Scan()
		{
		}
	}
}
