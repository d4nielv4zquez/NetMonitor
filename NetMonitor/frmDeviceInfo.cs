using System;
using System.ComponentModel;
using System.Drawing;
using System.Media;
using System.Net;
using System.Text;
using System.Timers;
using System.Windows.Forms;
using NetUtils;
using NetMonitor.Properties;
using WindowsFormsApp;

namespace NetMonitor
{
	public class frmDeviceInfo : Form
	{
		private bool mouseDown;

		private Point lastLocation;

		private readonly DeviceBox device;

		private Image BoxImage;

		private readonly AsyncHostNameResolver _nameResolver = new AsyncHostNameResolver();

		private readonly System.Timers.Timer _timer = new System.Timers.Timer();

		private int PingCount = 0;

		private ConnectionStatus LastStatus;

		private int tick = 0;

		private IContainer components = null;

		private Panel TopPanel;

		private Label label3;

		private Panel panelClose;

		private PictureBox closeBtn;

		private Panel DeviceInfo;

		private Label label4;

		private Label label2;

		private Label StatusDevice;

		private Label label8;

		private PictureBox Avatar;

		private Label MAC;

		private Label DeviceName;

		private Label DeviceIp;

		private Panel panel11;

		private Panel panel10;

		private Panel panel9;

		private Panel panel26;

		private Panel panel25;

		private Label CurrentResponseTime;

		private Label label27;

		private Label AverageResponseTime;

		private Label label26;

		private Label MinResponseTime;

		private Label label25;

		private Label MaxResponseTime;

		private Label label24;

		private Label CurrentStatusDuration;

		private Label label23;

		private Panel panel19;

		private Label GetAliveDuration;

		private Label label22;

		private Panel panel18;

		private Label GetDeadDuration;

		private Label label21;

		private Panel panel3;

		private Panel panel2;

		private Label HostDescription;

		private Label label1;

		private Panel panel12;

		private Label ConsecutivePacketsLost;

		private Label label19;

		private Panel panel13;

		private Label LastPacketLost;

		private Label label11;

		private Panel panel14;

		private Label LostPacketsPercent;

		private Label label12;

		private Panel panel6;

		private Label LostPackets;

		private Label label13;

		private Panel panel7;

		private Label ReceivedPacketsPercent;

		private Label label9;

		private Panel panel8;

		private Label ReceivedPackets;

		private Label label7;

		private Panel panel5;

		private Label SentPackets;

		private Label label6;

		private Panel panel4;

		private Label Status;

		private Label label5;

		private Panel panel1;

		private Label label28;

		private Label HostName;

		private PictureBox D_Status;

		private PictureBox StatusICON;

		private Label StatusLabel;

		private Panel panel15;

		private Label TotalTime;

		private Label label14;

		private DeviceHistory deviceHistory1;

		private bool CustomAvatar { get; set; }

		private ConnectionStatus _Status
		{
			get
			{
				return _Status;
			}
			set
			{
				label23.Text = "Duración del estado actual (            )";
				if (value == ConnectionStatus.Online)
				{
					StatusICON.Image = Resources.D_Online;
					StatusLabel.Text = "Online";
				}
				else
				{
					StatusICON.Image = Resources.D_Offline;
					StatusLabel.Text = "Offline";
				}
			}
		}

		public frmDeviceInfo(DeviceBox tool = null)
		{
			InitializeComponent();
			Control.CheckForIllegalCrossThreadCalls = false;
			StatusLabel.Text = "";
			if (tool != null)
			{
				device = tool;
				for (int i = 1; i < device.Values.Count; i++)
				{
					AddBarGraphic(device.Values[i]);
				}
				CustomAvatar = device.CustomAvatar;
				if (CustomAvatar)
				{
					BoxImage = DeviceManager.GetDeviceImage(device);
					if (device.CircularAvatar)
					{
						Avatar.Image = modCommon.CropToCircle(BoxImage);
					}
					else
					{
						Avatar.Image = BoxImage;
					}
				}
				else
				{
					Avatar.Image = device.Avatar.Image;
				}
				if (device.isWeb && string.IsNullOrEmpty(device.Port))
				{
					device.Port = "80";
				}
				DeviceName.Text = device.BoxName;
				if (device.isWeb)
				{
					DeviceIp.Text = device.IpName + ":" + device.Port;
				}
				else
				{
					DeviceIp.Text = device.IpName;
				}
				MAC.Text = device.MAC;
				D_Status.Image = GetImageFromStatus(device.Status);
				StatusDevice.Text = device.Status.ToString();
				CenterDeviceInfo();
				device = tool;
				_timer.AutoReset = false;
				_timer.Elapsed += _timer_Elapsed;
				_timer.Start();
				_nameResolver.ResolveHostName(IPAddress.Parse(device.IpName), StoreHostName);
			}
			else
			{
				Close();
			}
			D_Status.Parent = Avatar;
		}

		private Image GetImageFromStatus(ConnectionStatus status)
		{
			if (status == ConnectionStatus.Online)
			{
				return Resources.D_Online;
			}
			return Resources.D_Offline;
		}

		public void StoreHostName(string name)
		{
			if (name.Length > 12)
			{
				HostDescription.Font = new Font("Segoe UI Emoji", 7f, FontStyle.Regular, GraphicsUnit.Point, 0);
			}
			HostDescription.Text = name;
		}

		private void CenterDeviceInfo()
		{
			foreach (Control control in DeviceInfo.Controls)
			{
				if (control is Label)
				{
					int num = DeviceInfo.Width / 2;
					int num2 = Convert.ToInt32(modCommon.GetTextSize(control.Text, control.Font).Width) / 2;
					int x = num - num2;
					int num3 = base.Height - 300;
					control.Location = new Point(x, control.Location.Y);
				}
			}
		}

		private void Event_MouseMove(object sender, MouseEventArgs e)
		{
			if (mouseDown)
			{
				base.Location = new Point(base.Location.X - lastLocation.X + e.X, base.Location.Y - lastLocation.Y + e.Y);
				Update();
				base.Opacity = 0.93;
			}
		}

		private void Event_MouseDown(object sender, MouseEventArgs e)
		{
			mouseDown = true;
			lastLocation = e.Location;
		}

		private void Event_MouseUp(object sender, MouseEventArgs e)
		{
			mouseDown = false;
			base.Opacity = 100.0;
		}

		private void Close_Click(object sender, EventArgs e)
		{
			_timer.Stop();
			Close();
		}

		private void PanelClose_MouseMove(object sender, MouseEventArgs e)
		{
			panelClose.BackColor = Color.FromArgb(53, 64, 78);
		}

		private void PanelClose_MouseLeave(object sender, EventArgs e)
		{
			panelClose.BackColor = Color.FromArgb(43, 54, 68);
		}

		private void _timer_Elapsed(object sender, ElapsedEventArgs e)
		{
			try
			{
				_Status = device.Status;
				CustomAvatar = device.CustomAvatar;
				if (!CustomAvatar)
				{
					Avatar.Image = device.Avatar.Image;
				}
				if (PingCount != device.SentPackets)
				{
					int graphicTime = (int)device.CurrentResponseTime;
					AddBarGraphic(graphicTime);
					if (LastStatus != device.Status)
					{
						SoundPlayer soundPlayer = null;
						switch (device.Status)
						{
						case ConnectionStatus.Online:
							soundPlayer = new SoundPlayer(Resources.Online1);
							break;
						case ConnectionStatus.Offline:
							soundPlayer = new SoundPlayer(Resources.Offline);
							break;
						}
						soundPlayer.Play();
						LastStatus = device.Status;
					}
				}
				else
				{
					LastStatus = device.Status;
				}
				DeviceName.Text = device.BoxName;
				if (device.isWeb)
				{
					DeviceIp.Text = device.IpName + ":" + device.Port;
				}
				else
				{
					DeviceIp.Text = device.IpName;
				}
				HostName.Text = device.IpName;
				MAC.Text = device.MAC;
				StatusDevice.Text = device.Status.ToString();
				D_Status.Image = GetImageFromStatus(device.Status);
				if (string.IsNullOrEmpty(HostDescription.Text) || HostDescription.Text == "Loading info...")
				{
					HostDescription.Text = device.BoxName;
				}
				if (device.BoxName.Length > 12)
				{
					HostDescription.Font = new Font("Segoe UI Emoji", 7.7f, FontStyle.Regular, GraphicsUnit.Point, 0);
				}
				Status.Text = device.Status.ToString();
				SentPackets.Text = device.SentPackets.ToString();
				ReceivedPackets.Text = device.ReceivedPackets.ToString();
				ReceivedPacketsPercent.Text = PercentToString(GetPacketsPercent(device.ReceivedPackets, device.SentPackets));
				LostPackets.Text = device.LostPackets.ToString();
				LostPacketsPercent.Text = PercentToString(GetPacketsPercent(device.LostPackets, device.SentPackets));
				if (device.LastPacketLost)
				{
					LastPacketLost.Text = "Si";
				}
				else
				{
					LastPacketLost.Text = "No";
				}
				ConsecutivePacketsLost.Text = device.ConsecutivePacketsLost.ToString();
				Label currentResponseTime = CurrentResponseTime;
				long currentResponseTime2 = device.CurrentResponseTime;
				currentResponseTime.Text = currentResponseTime2 + " ms";
				AverageResponseTime.Text = ToString(GetAverageResponseTime(device.ReceivedPackets, device.TotalResponseTime)) + " ms";
				if (device.MinResponseTime == long.MaxValue)
				{
					MinResponseTime.Text = "1000 ms";
				}
				else
				{
					Label minResponseTime = MinResponseTime;
					currentResponseTime2 = device.MinResponseTime;
					minResponseTime.Text = currentResponseTime2 + " ms";
				}
				Label maxResponseTime = MaxResponseTime;
				currentResponseTime2 = device.MaxResponseTime;
				maxResponseTime.Text = currentResponseTime2 + " ms";
				CurrentStatusDuration.Text = DurationToString(DateTime.Now.Subtract(device._statusReachedAt));
				GetAliveDuration.Text = device.OnlineStatusDuration;
				GetDeadDuration.Text = device.OfflineStatusDuration;
				TotalTime.Text = GetTotalTime(device.StartTime);
			}
			catch
			{
			}
			_timer.Interval = 1000.0;
			_timer.Start();
		}

		private void AddBarGraphic(int GraphicTime)
		{
			if (device.Status == ConnectionStatus.Offline)
			{
				GraphicTime = 200;
			}
			deviceHistory1.Add(GraphicTime);
		}

		private string ToString(float v)
		{
			string text = v.ToString();
			string[] array = text.Split(new char[1] { ',' });
			if (array.Length == 2)
			{
				text = array[0] + ",";
				for (int i = 0; i < array[1].Length; i++)
				{
					text += array[1][i];
					if (i == 2)
					{
						break;
					}
				}
			}
			return text;
		}

		private string GetTotalTime(DateTime startTime)
		{
			TimeSpan timeSpan = DateTime.Now - startTime;
			StringBuilder stringBuilder = new StringBuilder();
			if (timeSpan.Days > 0)
			{
				stringBuilder.Append(timeSpan.Days);
				stringBuilder.Append((timeSpan.Days > 1) ? " days " : " day ");
			}
			stringBuilder.AppendFormat("{0:d2} : {1:d2} : {2:d2}", timeSpan.Hours, timeSpan.Minutes, timeSpan.Seconds);
			return stringBuilder.ToString();
		}

		private string DurationToString(TimeSpan duration)
		{
			StringBuilder stringBuilder = new StringBuilder();
			if (duration.Days > 0)
			{
				stringBuilder.Append(duration.Days);
				stringBuilder.Append((duration.Days > 1) ? " days " : " day ");
			}
			stringBuilder.AppendFormat("{0:d2} : {1:d2} : {2:d2}", duration.Hours, duration.Minutes, duration.Seconds);
			return stringBuilder.ToString();
		}

		public TimeSpan GetStatusDuration(ConnectionStatus status, DeviceBox Box)
		{
			TimeSpan result = Box._statusDurations[(int)Box.Status];
			if (Box.Status == status)
			{
				result += DateTime.Now - Box._statusReachedAt;
			}
			return result;
		}

		private string PercentToString(float percent)
		{
			return $"{percent / 100f:P}";
		}

		public float GetAverageResponseTime(long receivedPackets, long totalResponseTime)
		{
			return (receivedPackets != 0L) ? ((float)totalResponseTime / (float)receivedPackets) : 0f;
		}

		public float GetPacketsPercent(long LostPackets, long SentPackets)
		{
			return (float)LostPackets / (float)SentPackets * 100f;
		}

		private void Label3_Click(object sender, EventArgs e)
		{
		}

		private void DeviceName_Click(object sender, EventArgs e)
		{
		}

		protected override void OnActivated(EventArgs e)
		{
			base.OnActivated(e);
			int attrValue = 2;
			DwmApi.DwmSetWindowAttribute(base.Handle, 2, ref attrValue, 4);
			DwmApi.MARGINS mARGINS = default(DwmApi.MARGINS);
			mARGINS.cyBottomHeight = 1;
			mARGINS.cxLeftWidth = 0;
			mARGINS.cxRightWidth = 0;
			mARGINS.cyTopHeight = 0;
			DwmApi.MARGINS marInset = mARGINS;
			DwmApi.DwmExtendFrameIntoClientArea(base.Handle, ref marInset);
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing && components != null)
			{
				components.Dispose();
			}
			try
			{
				base.Dispose(disposing);
			}
			catch
			{
			}
		}

		private void InitializeComponent()
		{
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NetMonitor.frmDeviceInfo));
			this.TopPanel = new System.Windows.Forms.Panel();
			this.panelClose = new System.Windows.Forms.Panel();
			this.closeBtn = new System.Windows.Forms.PictureBox();
			this.label3 = new System.Windows.Forms.Label();
			this.DeviceInfo = new System.Windows.Forms.Panel();
			this.D_Status = new System.Windows.Forms.PictureBox();
			this.label4 = new System.Windows.Forms.Label();
			this.label2 = new System.Windows.Forms.Label();
			this.StatusDevice = new System.Windows.Forms.Label();
			this.label8 = new System.Windows.Forms.Label();
			this.Avatar = new System.Windows.Forms.PictureBox();
			this.MAC = new System.Windows.Forms.Label();
			this.DeviceName = new System.Windows.Forms.Label();
			this.DeviceIp = new System.Windows.Forms.Label();
			this.panel11 = new System.Windows.Forms.Panel();
			this.CurrentResponseTime = new System.Windows.Forms.Label();
			this.label27 = new System.Windows.Forms.Label();
			this.panel10 = new System.Windows.Forms.Panel();
			this.AverageResponseTime = new System.Windows.Forms.Label();
			this.label26 = new System.Windows.Forms.Label();
			this.panel9 = new System.Windows.Forms.Panel();
			this.MinResponseTime = new System.Windows.Forms.Label();
			this.label25 = new System.Windows.Forms.Label();
			this.panel26 = new System.Windows.Forms.Panel();
			this.MaxResponseTime = new System.Windows.Forms.Label();
			this.label24 = new System.Windows.Forms.Label();
			this.panel25 = new System.Windows.Forms.Panel();
			this.StatusLabel = new System.Windows.Forms.Label();
			this.StatusICON = new System.Windows.Forms.PictureBox();
			this.CurrentStatusDuration = new System.Windows.Forms.Label();
			this.label23 = new System.Windows.Forms.Label();
			this.panel19 = new System.Windows.Forms.Panel();
			this.GetAliveDuration = new System.Windows.Forms.Label();
			this.label22 = new System.Windows.Forms.Label();
			this.panel18 = new System.Windows.Forms.Panel();
			this.GetDeadDuration = new System.Windows.Forms.Label();
			this.label21 = new System.Windows.Forms.Label();
			this.panel3 = new System.Windows.Forms.Panel();
			this.panel15 = new System.Windows.Forms.Panel();
			this.TotalTime = new System.Windows.Forms.Label();
			this.label14 = new System.Windows.Forms.Label();
			this.panel2 = new System.Windows.Forms.Panel();
			this.HostDescription = new System.Windows.Forms.Label();
			this.label1 = new System.Windows.Forms.Label();
			this.panel12 = new System.Windows.Forms.Panel();
			this.ConsecutivePacketsLost = new System.Windows.Forms.Label();
			this.label19 = new System.Windows.Forms.Label();
			this.panel13 = new System.Windows.Forms.Panel();
			this.LastPacketLost = new System.Windows.Forms.Label();
			this.label11 = new System.Windows.Forms.Label();
			this.panel14 = new System.Windows.Forms.Panel();
			this.LostPacketsPercent = new System.Windows.Forms.Label();
			this.label12 = new System.Windows.Forms.Label();
			this.panel6 = new System.Windows.Forms.Panel();
			this.LostPackets = new System.Windows.Forms.Label();
			this.label13 = new System.Windows.Forms.Label();
			this.panel7 = new System.Windows.Forms.Panel();
			this.ReceivedPacketsPercent = new System.Windows.Forms.Label();
			this.label9 = new System.Windows.Forms.Label();
			this.panel8 = new System.Windows.Forms.Panel();
			this.ReceivedPackets = new System.Windows.Forms.Label();
			this.label7 = new System.Windows.Forms.Label();
			this.panel5 = new System.Windows.Forms.Panel();
			this.SentPackets = new System.Windows.Forms.Label();
			this.label6 = new System.Windows.Forms.Label();
			this.panel4 = new System.Windows.Forms.Panel();
			this.Status = new System.Windows.Forms.Label();
			this.label5 = new System.Windows.Forms.Label();
			this.panel1 = new System.Windows.Forms.Panel();
			this.label28 = new System.Windows.Forms.Label();
			this.HostName = new System.Windows.Forms.Label();
			this.deviceHistory1 = new WindowsFormsApp.DeviceHistory();
			this.TopPanel.SuspendLayout();
			this.panelClose.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.closeBtn).BeginInit();
			this.DeviceInfo.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.D_Status).BeginInit();
			((System.ComponentModel.ISupportInitialize)this.Avatar).BeginInit();
			this.panel11.SuspendLayout();
			this.panel10.SuspendLayout();
			this.panel9.SuspendLayout();
			this.panel26.SuspendLayout();
			this.panel25.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.StatusICON).BeginInit();
			this.panel19.SuspendLayout();
			this.panel18.SuspendLayout();
			this.panel3.SuspendLayout();
			this.panel15.SuspendLayout();
			this.panel2.SuspendLayout();
			this.panel12.SuspendLayout();
			this.panel13.SuspendLayout();
			this.panel14.SuspendLayout();
			this.panel6.SuspendLayout();
			this.panel7.SuspendLayout();
			this.panel8.SuspendLayout();
			this.panel5.SuspendLayout();
			this.panel4.SuspendLayout();
			this.panel1.SuspendLayout();
			base.SuspendLayout();
			this.TopPanel.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.TopPanel.Controls.Add(this.panelClose);
			this.TopPanel.Controls.Add(this.label3);
			this.TopPanel.Dock = System.Windows.Forms.DockStyle.Top;
			this.TopPanel.ForeColor = System.Drawing.Color.White;
			this.TopPanel.Location = new System.Drawing.Point(0, 0);
			this.TopPanel.Name = "TopPanel";
			this.TopPanel.Size = new System.Drawing.Size(520, 26);
			this.TopPanel.TabIndex = 5;
			this.TopPanel.MouseDown += new System.Windows.Forms.MouseEventHandler(Event_MouseDown);
			this.TopPanel.MouseMove += new System.Windows.Forms.MouseEventHandler(Event_MouseMove);
			this.TopPanel.MouseUp += new System.Windows.Forms.MouseEventHandler(Event_MouseUp);
			this.panelClose.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panelClose.Controls.Add(this.closeBtn);
			this.panelClose.Dock = System.Windows.Forms.DockStyle.Right;
			this.panelClose.Location = new System.Drawing.Point(484, 0);
			this.panelClose.Name = "panelClose";
			this.panelClose.Size = new System.Drawing.Size(36, 26);
			this.panelClose.TabIndex = 8;
			this.panelClose.Click += new System.EventHandler(Close_Click);
			this.panelClose.MouseLeave += new System.EventHandler(PanelClose_MouseLeave);
			this.panelClose.MouseMove += new System.Windows.Forms.MouseEventHandler(PanelClose_MouseMove);
			this.closeBtn.Image = NetMonitor.Properties.Resources.close;
			this.closeBtn.Location = new System.Drawing.Point(10, 5);
			this.closeBtn.Name = "closeBtn";
			this.closeBtn.Size = new System.Drawing.Size(16, 16);
			this.closeBtn.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.closeBtn.TabIndex = 4;
			this.closeBtn.TabStop = false;
			this.closeBtn.Click += new System.EventHandler(Close_Click);
			this.closeBtn.MouseLeave += new System.EventHandler(PanelClose_MouseLeave);
			this.closeBtn.MouseMove += new System.Windows.Forms.MouseEventHandler(PanelClose_MouseMove);
			this.label3.AutoSize = true;
			this.label3.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.label3.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
			this.label3.ForeColor = System.Drawing.Color.White;
			this.label3.Location = new System.Drawing.Point(9, 4);
			this.label3.Name = "label3";
			this.label3.Size = new System.Drawing.Size(135, 16);
			this.label3.TabIndex = 7;
			this.label3.Text = "Datos del monitoreo";
			this.label3.Click += new System.EventHandler(Label3_Click);
			this.label3.MouseDown += new System.Windows.Forms.MouseEventHandler(Event_MouseDown);
			this.label3.MouseMove += new System.Windows.Forms.MouseEventHandler(Event_MouseMove);
			this.label3.MouseUp += new System.Windows.Forms.MouseEventHandler(Event_MouseUp);
			this.DeviceInfo.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.DeviceInfo.Controls.Add(this.deviceHistory1);
			this.DeviceInfo.Controls.Add(this.D_Status);
			this.DeviceInfo.Controls.Add(this.label4);
			this.DeviceInfo.Controls.Add(this.label2);
			this.DeviceInfo.Controls.Add(this.StatusDevice);
			this.DeviceInfo.Controls.Add(this.label8);
			this.DeviceInfo.Controls.Add(this.Avatar);
			this.DeviceInfo.Controls.Add(this.MAC);
			this.DeviceInfo.Controls.Add(this.DeviceName);
			this.DeviceInfo.Controls.Add(this.DeviceIp);
			this.DeviceInfo.Location = new System.Drawing.Point(11, 12);
			this.DeviceInfo.Name = "DeviceInfo";
			this.DeviceInfo.Size = new System.Drawing.Size(153, 425);
			this.DeviceInfo.TabIndex = 260;
			this.D_Status.BackColor = System.Drawing.Color.Transparent;
			this.D_Status.Image = NetMonitor.Properties.Resources.D_Online;
			this.D_Status.Location = new System.Drawing.Point(90, 89);
			this.D_Status.Name = "D_Status";
			this.D_Status.Size = new System.Drawing.Size(20, 20);
			this.D_Status.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
			this.D_Status.TabIndex = 263;
			this.D_Status.TabStop = false;
			this.label4.AutoSize = true;
			this.label4.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label4.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.label4.Location = new System.Drawing.Point(20, 246);
			this.label4.Name = "label4";
			this.label4.Size = new System.Drawing.Size(88, 16);
			this.label4.TabIndex = 262;
			this.label4.Text = "Dirección fisica";
			this.label2.AutoSize = true;
			this.label2.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label2.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.label2.Location = new System.Drawing.Point(20, 158);
			this.label2.Name = "label2";
			this.label2.Size = new System.Drawing.Size(110, 16);
			this.label2.TabIndex = 261;
			this.label2.Text = "Estado de conexión";
			this.StatusDevice.AutoSize = true;
			this.StatusDevice.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.StatusDevice.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.StatusDevice.Location = new System.Drawing.Point(20, 175);
			this.StatusDevice.Name = "StatusDevice";
			this.StatusDevice.Size = new System.Drawing.Size(43, 16);
			this.StatusDevice.TabIndex = 260;
			this.StatusDevice.Text = "Online";
			this.label8.AutoSize = true;
			this.label8.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label8.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.label8.Location = new System.Drawing.Point(20, 203);
			this.label8.Name = "label8";
			this.label8.Size = new System.Drawing.Size(58, 16);
			this.label8.TabIndex = 12;
			this.label8.Text = "Dirección";
			this.Avatar.Image = NetMonitor.Properties.Resources.NeutralPC;
			this.Avatar.Location = new System.Drawing.Point(21, 38);
			this.Avatar.Name = "Avatar";
			this.Avatar.Size = new System.Drawing.Size(110, 110);
			this.Avatar.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.Avatar.TabIndex = 29;
			this.Avatar.TabStop = false;
			this.MAC.AutoSize = true;
			this.MAC.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.MAC.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.MAC.Location = new System.Drawing.Point(20, 263);
			this.MAC.Name = "MAC";
			this.MAC.Size = new System.Drawing.Size(88, 16);
			this.MAC.TabIndex = 259;
			this.MAC.Text = "Dirección fisica";
			this.DeviceName.AutoSize = true;
			this.DeviceName.Font = new System.Drawing.Font("Segoe UI Emoji", 10f, System.Drawing.FontStyle.Bold);
			this.DeviceName.ForeColor = System.Drawing.Color.FromArgb(234, 234, 234);
			this.DeviceName.Location = new System.Drawing.Point(5, 12);
			this.DeviceName.Name = "DeviceName";
			this.DeviceName.Size = new System.Drawing.Size(144, 19);
			this.DeviceName.TabIndex = 257;
			this.DeviceName.Text = "Nombre del equipo";
			this.DeviceName.Click += new System.EventHandler(DeviceName_Click);
			this.DeviceIp.AutoSize = true;
			this.DeviceIp.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.DeviceIp.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.DeviceIp.Location = new System.Drawing.Point(20, 220);
			this.DeviceIp.Name = "DeviceIp";
			this.DeviceIp.Size = new System.Drawing.Size(58, 16);
			this.DeviceIp.TabIndex = 258;
			this.DeviceIp.Text = "Dirección";
			this.panel11.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel11.Controls.Add(this.CurrentResponseTime);
			this.panel11.Controls.Add(this.label27);
			this.panel11.Location = new System.Drawing.Point(178, 252);
			this.panel11.Name = "panel11";
			this.panel11.Size = new System.Drawing.Size(328, 18);
			this.panel11.TabIndex = 292;
			this.CurrentResponseTime.AutoSize = true;
			this.CurrentResponseTime.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.CurrentResponseTime.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.CurrentResponseTime.Location = new System.Drawing.Point(229, 1);
			this.CurrentResponseTime.Name = "CurrentResponseTime";
			this.CurrentResponseTime.Size = new System.Drawing.Size(84, 16);
			this.CurrentResponseTime.TabIndex = 10;
			this.CurrentResponseTime.Text = "Loading info...";
			this.label27.AutoSize = true;
			this.label27.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label27.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label27.Location = new System.Drawing.Point(3, 1);
			this.label27.Name = "label27";
			this.label27.Size = new System.Drawing.Size(153, 16);
			this.label27.TabIndex = 275;
			this.label27.Text = "Tiempo de respuesta actual";
			this.panel10.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel10.Controls.Add(this.AverageResponseTime);
			this.panel10.Controls.Add(this.label26);
			this.panel10.Location = new System.Drawing.Point(178, 276);
			this.panel10.Name = "panel10";
			this.panel10.Size = new System.Drawing.Size(328, 18);
			this.panel10.TabIndex = 293;
			this.AverageResponseTime.AutoSize = true;
			this.AverageResponseTime.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.AverageResponseTime.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.AverageResponseTime.Location = new System.Drawing.Point(229, 1);
			this.AverageResponseTime.Name = "AverageResponseTime";
			this.AverageResponseTime.Size = new System.Drawing.Size(84, 16);
			this.AverageResponseTime.TabIndex = 10;
			this.AverageResponseTime.Text = "Loading info...";
			this.label26.AutoSize = true;
			this.label26.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label26.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label26.Location = new System.Drawing.Point(3, 1);
			this.label26.Name = "label26";
			this.label26.Size = new System.Drawing.Size(173, 16);
			this.label26.TabIndex = 276;
			this.label26.Text = "Tiempo de respuesta promedio";
			this.panel9.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel9.Controls.Add(this.MinResponseTime);
			this.panel9.Controls.Add(this.label25);
			this.panel9.Location = new System.Drawing.Point(178, 300);
			this.panel9.Name = "panel9";
			this.panel9.Size = new System.Drawing.Size(328, 18);
			this.panel9.TabIndex = 294;
			this.MinResponseTime.AutoSize = true;
			this.MinResponseTime.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.MinResponseTime.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.MinResponseTime.Location = new System.Drawing.Point(229, 1);
			this.MinResponseTime.Name = "MinResponseTime";
			this.MinResponseTime.Size = new System.Drawing.Size(84, 16);
			this.MinResponseTime.TabIndex = 10;
			this.MinResponseTime.Text = "Loading info...";
			this.label25.AutoSize = true;
			this.label25.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label25.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label25.Location = new System.Drawing.Point(3, 1);
			this.label25.Name = "label25";
			this.label25.Size = new System.Drawing.Size(163, 16);
			this.label25.TabIndex = 277;
			this.label25.Text = "Tiempo mínimo de respuesta";
			this.panel26.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel26.Controls.Add(this.MaxResponseTime);
			this.panel26.Controls.Add(this.label24);
			this.panel26.Location = new System.Drawing.Point(178, 324);
			this.panel26.Name = "panel26";
			this.panel26.Size = new System.Drawing.Size(328, 18);
			this.panel26.TabIndex = 295;
			this.MaxResponseTime.AutoSize = true;
			this.MaxResponseTime.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.MaxResponseTime.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.MaxResponseTime.Location = new System.Drawing.Point(229, 1);
			this.MaxResponseTime.Name = "MaxResponseTime";
			this.MaxResponseTime.Size = new System.Drawing.Size(84, 16);
			this.MaxResponseTime.TabIndex = 10;
			this.MaxResponseTime.Text = "Loading info...";
			this.label24.AutoSize = true;
			this.label24.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label24.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label24.Location = new System.Drawing.Point(3, 1);
			this.label24.Name = "label24";
			this.label24.Size = new System.Drawing.Size(164, 16);
			this.label24.TabIndex = 278;
			this.label24.Text = "Tiempo máximo de respuesta";
			this.panel25.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel25.Controls.Add(this.StatusLabel);
			this.panel25.Controls.Add(this.StatusICON);
			this.panel25.Controls.Add(this.CurrentStatusDuration);
			this.panel25.Controls.Add(this.label23);
			this.panel25.Location = new System.Drawing.Point(178, 396);
			this.panel25.Name = "panel25";
			this.panel25.Size = new System.Drawing.Size(328, 18);
			this.panel25.TabIndex = 297;
			this.StatusLabel.AutoSize = true;
			this.StatusLabel.Font = new System.Drawing.Font("Segoe UI Symbol", 6f);
			this.StatusLabel.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.StatusLabel.Location = new System.Drawing.Point(161, 4);
			this.StatusLabel.Name = "StatusLabel";
			this.StatusLabel.Size = new System.Drawing.Size(29, 11);
			this.StatusLabel.TabIndex = 282;
			this.StatusLabel.Text = "Online";
			this.StatusICON.Location = new System.Drawing.Point(153, 7);
			this.StatusICON.Name = "StatusICON";
			this.StatusICON.Size = new System.Drawing.Size(7, 7);
			this.StatusICON.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.StatusICON.TabIndex = 281;
			this.StatusICON.TabStop = false;
			this.CurrentStatusDuration.AutoSize = true;
			this.CurrentStatusDuration.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.CurrentStatusDuration.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.CurrentStatusDuration.Location = new System.Drawing.Point(229, 1);
			this.CurrentStatusDuration.Name = "CurrentStatusDuration";
			this.CurrentStatusDuration.Size = new System.Drawing.Size(84, 16);
			this.CurrentStatusDuration.TabIndex = 10;
			this.CurrentStatusDuration.Text = "Loading info...";
			this.label23.AutoSize = true;
			this.label23.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label23.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label23.Location = new System.Drawing.Point(3, 1);
			this.label23.Name = "label23";
			this.label23.Size = new System.Drawing.Size(148, 16);
			this.label23.TabIndex = 279;
			this.label23.Text = "Duración del estado actual";
			this.panel19.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel19.Controls.Add(this.GetAliveDuration);
			this.panel19.Controls.Add(this.label22);
			this.panel19.Location = new System.Drawing.Point(178, 348);
			this.panel19.Name = "panel19";
			this.panel19.Size = new System.Drawing.Size(328, 18);
			this.panel19.TabIndex = 303;
			this.GetAliveDuration.AutoSize = true;
			this.GetAliveDuration.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.GetAliveDuration.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.GetAliveDuration.Location = new System.Drawing.Point(229, 1);
			this.GetAliveDuration.Name = "GetAliveDuration";
			this.GetAliveDuration.Size = new System.Drawing.Size(84, 16);
			this.GetAliveDuration.TabIndex = 10;
			this.GetAliveDuration.Text = "Loading info...";
			this.label22.AutoSize = true;
			this.label22.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label22.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label22.Location = new System.Drawing.Point(3, 1);
			this.label22.Name = "label22";
			this.label22.Size = new System.Drawing.Size(167, 16);
			this.label22.TabIndex = 280;
			this.label22.Text = "Tiempo del equipo conectado";
			this.panel18.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel18.Controls.Add(this.GetDeadDuration);
			this.panel18.Controls.Add(this.label21);
			this.panel18.Location = new System.Drawing.Point(178, 372);
			this.panel18.Name = "panel18";
			this.panel18.Size = new System.Drawing.Size(328, 18);
			this.panel18.TabIndex = 302;
			this.GetDeadDuration.AutoSize = true;
			this.GetDeadDuration.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.GetDeadDuration.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.GetDeadDuration.Location = new System.Drawing.Point(229, 1);
			this.GetDeadDuration.Name = "GetDeadDuration";
			this.GetDeadDuration.Size = new System.Drawing.Size(84, 16);
			this.GetDeadDuration.TabIndex = 10;
			this.GetDeadDuration.Text = "Loading info...";
			this.label21.AutoSize = true;
			this.label21.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label21.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label21.Location = new System.Drawing.Point(3, 1);
			this.label21.Name = "label21";
			this.label21.Size = new System.Drawing.Size(185, 16);
			this.label21.TabIndex = 281;
			this.label21.Text = "Tiempo del equipo desconectado";
			this.panel3.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.panel3.Controls.Add(this.panel15);
			this.panel3.Controls.Add(this.panel18);
			this.panel3.Controls.Add(this.panel19);
			this.panel3.Controls.Add(this.panel25);
			this.panel3.Controls.Add(this.panel2);
			this.panel3.Controls.Add(this.panel26);
			this.panel3.Controls.Add(this.panel9);
			this.panel3.Controls.Add(this.panel10);
			this.panel3.Controls.Add(this.panel11);
			this.panel3.Controls.Add(this.panel12);
			this.panel3.Controls.Add(this.panel13);
			this.panel3.Controls.Add(this.panel14);
			this.panel3.Controls.Add(this.panel6);
			this.panel3.Controls.Add(this.panel7);
			this.panel3.Controls.Add(this.panel8);
			this.panel3.Controls.Add(this.panel5);
			this.panel3.Controls.Add(this.panel4);
			this.panel3.Controls.Add(this.panel1);
			this.panel3.Controls.Add(this.DeviceInfo);
			this.panel3.Dock = System.Windows.Forms.DockStyle.Top;
			this.panel3.ForeColor = System.Drawing.Color.FromArgb(147, 157, 160);
			this.panel3.Location = new System.Drawing.Point(0, 26);
			this.panel3.Name = "panel3";
			this.panel3.Size = new System.Drawing.Size(520, 446);
			this.panel3.TabIndex = 8;
			this.panel15.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel15.Controls.Add(this.TotalTime);
			this.panel15.Controls.Add(this.label14);
			this.panel15.Location = new System.Drawing.Point(178, 420);
			this.panel15.Name = "panel15";
			this.panel15.Size = new System.Drawing.Size(328, 18);
			this.panel15.TabIndex = 304;
			this.TotalTime.AutoSize = true;
			this.TotalTime.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.TotalTime.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.TotalTime.Location = new System.Drawing.Point(229, 1);
			this.TotalTime.Name = "TotalTime";
			this.TotalTime.Size = new System.Drawing.Size(84, 16);
			this.TotalTime.TabIndex = 10;
			this.TotalTime.Text = "Loading info...";
			this.label14.AutoSize = true;
			this.label14.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label14.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label14.Location = new System.Drawing.Point(3, 1);
			this.label14.Name = "label14";
			this.label14.Size = new System.Drawing.Size(209, 16);
			this.label14.TabIndex = 281;
			this.label14.Text = "Tiempo desde que inició el monitoreo";
			this.panel2.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel2.Controls.Add(this.HostDescription);
			this.panel2.Controls.Add(this.label1);
			this.panel2.Location = new System.Drawing.Point(178, 12);
			this.panel2.Name = "panel2";
			this.panel2.Size = new System.Drawing.Size(328, 18);
			this.panel2.TabIndex = 284;
			this.HostDescription.AutoSize = true;
			this.HostDescription.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.HostDescription.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.HostDescription.Location = new System.Drawing.Point(229, 1);
			this.HostDescription.Name = "HostDescription";
			this.HostDescription.Size = new System.Drawing.Size(84, 16);
			this.HostDescription.TabIndex = 10;
			this.HostDescription.Text = "Loading info...";
			this.label1.AutoSize = true;
			this.label1.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label1.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label1.Location = new System.Drawing.Point(3, 1);
			this.label1.Name = "label1";
			this.label1.Size = new System.Drawing.Size(66, 16);
			this.label1.TabIndex = 261;
			this.label1.Text = "Dispositivo";
			this.panel12.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel12.Controls.Add(this.ConsecutivePacketsLost);
			this.panel12.Controls.Add(this.label19);
			this.panel12.Location = new System.Drawing.Point(178, 228);
			this.panel12.Name = "panel12";
			this.panel12.Size = new System.Drawing.Size(328, 18);
			this.panel12.TabIndex = 290;
			this.ConsecutivePacketsLost.AutoSize = true;
			this.ConsecutivePacketsLost.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.ConsecutivePacketsLost.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.ConsecutivePacketsLost.Location = new System.Drawing.Point(229, 1);
			this.ConsecutivePacketsLost.Name = "ConsecutivePacketsLost";
			this.ConsecutivePacketsLost.Size = new System.Drawing.Size(84, 16);
			this.ConsecutivePacketsLost.TabIndex = 10;
			this.ConsecutivePacketsLost.Text = "Loading info...";
			this.label19.AutoSize = true;
			this.label19.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label19.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label19.Location = new System.Drawing.Point(3, 1);
			this.label19.Name = "label19";
			this.label19.Size = new System.Drawing.Size(187, 16);
			this.label19.TabIndex = 269;
			this.label19.Text = "Paquetes perdidos (Consecutivos)";
			this.panel13.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel13.Controls.Add(this.LastPacketLost);
			this.panel13.Controls.Add(this.label11);
			this.panel13.Location = new System.Drawing.Point(178, 204);
			this.panel13.Name = "panel13";
			this.panel13.Size = new System.Drawing.Size(328, 18);
			this.panel13.TabIndex = 291;
			this.LastPacketLost.AutoSize = true;
			this.LastPacketLost.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.LastPacketLost.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.LastPacketLost.Location = new System.Drawing.Point(229, 1);
			this.LastPacketLost.Name = "LastPacketLost";
			this.LastPacketLost.Size = new System.Drawing.Size(84, 16);
			this.LastPacketLost.TabIndex = 10;
			this.LastPacketLost.Text = "Loading info...";
			this.label11.AutoSize = true;
			this.label11.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label11.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label11.Location = new System.Drawing.Point(3, 1);
			this.label11.Name = "label11";
			this.label11.Size = new System.Drawing.Size(134, 16);
			this.label11.TabIndex = 268;
			this.label11.Text = "Último paquete perdido";
			this.panel14.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel14.Controls.Add(this.LostPacketsPercent);
			this.panel14.Controls.Add(this.label12);
			this.panel14.Location = new System.Drawing.Point(178, 180);
			this.panel14.Name = "panel14";
			this.panel14.Size = new System.Drawing.Size(328, 18);
			this.panel14.TabIndex = 289;
			this.LostPacketsPercent.AutoSize = true;
			this.LostPacketsPercent.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.LostPacketsPercent.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.LostPacketsPercent.Location = new System.Drawing.Point(229, 1);
			this.LostPacketsPercent.Name = "LostPacketsPercent";
			this.LostPacketsPercent.Size = new System.Drawing.Size(84, 16);
			this.LostPacketsPercent.TabIndex = 10;
			this.LostPacketsPercent.Text = "Loading info...";
			this.label12.AutoSize = true;
			this.label12.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label12.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label12.Location = new System.Drawing.Point(3, 1);
			this.label12.Name = "label12";
			this.label12.Size = new System.Drawing.Size(175, 16);
			this.label12.TabIndex = 267;
			this.label12.Text = "Porciento de paquetes perdidos";
			this.panel6.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel6.Controls.Add(this.LostPackets);
			this.panel6.Controls.Add(this.label13);
			this.panel6.Location = new System.Drawing.Point(178, 156);
			this.panel6.Name = "panel6";
			this.panel6.Size = new System.Drawing.Size(328, 18);
			this.panel6.TabIndex = 288;
			this.LostPackets.AutoSize = true;
			this.LostPackets.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.LostPackets.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.LostPackets.Location = new System.Drawing.Point(229, 1);
			this.LostPackets.Name = "LostPackets";
			this.LostPackets.Size = new System.Drawing.Size(84, 16);
			this.LostPackets.TabIndex = 10;
			this.LostPackets.Text = "Loading info...";
			this.label13.AutoSize = true;
			this.label13.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label13.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label13.Location = new System.Drawing.Point(3, 1);
			this.label13.Name = "label13";
			this.label13.Size = new System.Drawing.Size(105, 16);
			this.label13.TabIndex = 266;
			this.label13.Text = "Paquetes perdidos";
			this.panel7.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel7.Controls.Add(this.ReceivedPacketsPercent);
			this.panel7.Controls.Add(this.label9);
			this.panel7.Location = new System.Drawing.Point(178, 132);
			this.panel7.Name = "panel7";
			this.panel7.Size = new System.Drawing.Size(328, 18);
			this.panel7.TabIndex = 287;
			this.ReceivedPacketsPercent.AutoSize = true;
			this.ReceivedPacketsPercent.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.ReceivedPacketsPercent.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.ReceivedPacketsPercent.Location = new System.Drawing.Point(229, 1);
			this.ReceivedPacketsPercent.Name = "ReceivedPacketsPercent";
			this.ReceivedPacketsPercent.Size = new System.Drawing.Size(84, 16);
			this.ReceivedPacketsPercent.TabIndex = 10;
			this.ReceivedPacketsPercent.Text = "Loading info...";
			this.label9.AutoSize = true;
			this.label9.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label9.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label9.Location = new System.Drawing.Point(3, 1);
			this.label9.Name = "label9";
			this.label9.Size = new System.Drawing.Size(172, 16);
			this.label9.TabIndex = 265;
			this.label9.Text = "Porciento de Packets Recibidos";
			this.panel8.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel8.Controls.Add(this.ReceivedPackets);
			this.panel8.Controls.Add(this.label7);
			this.panel8.Location = new System.Drawing.Point(178, 108);
			this.panel8.Name = "panel8";
			this.panel8.Size = new System.Drawing.Size(328, 18);
			this.panel8.TabIndex = 286;
			this.ReceivedPackets.AutoSize = true;
			this.ReceivedPackets.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.ReceivedPackets.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.ReceivedPackets.Location = new System.Drawing.Point(229, 1);
			this.ReceivedPackets.Name = "ReceivedPackets";
			this.ReceivedPackets.Size = new System.Drawing.Size(84, 16);
			this.ReceivedPackets.TabIndex = 10;
			this.ReceivedPackets.Text = "Loading info...";
			this.label7.AutoSize = true;
			this.label7.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label7.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label7.Location = new System.Drawing.Point(3, 1);
			this.label7.Name = "label7";
			this.label7.Size = new System.Drawing.Size(107, 16);
			this.label7.TabIndex = 264;
			this.label7.Text = "Paquetes recibidos";
			this.panel5.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel5.Controls.Add(this.SentPackets);
			this.panel5.Controls.Add(this.label6);
			this.panel5.Location = new System.Drawing.Point(178, 84);
			this.panel5.Name = "panel5";
			this.panel5.Size = new System.Drawing.Size(328, 18);
			this.panel5.TabIndex = 285;
			this.SentPackets.AutoSize = true;
			this.SentPackets.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.SentPackets.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.SentPackets.Location = new System.Drawing.Point(229, 1);
			this.SentPackets.Name = "SentPackets";
			this.SentPackets.Size = new System.Drawing.Size(84, 16);
			this.SentPackets.TabIndex = 10;
			this.SentPackets.Text = "Loading info...";
			this.label6.AutoSize = true;
			this.label6.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label6.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label6.Location = new System.Drawing.Point(3, 1);
			this.label6.Name = "label6";
			this.label6.Size = new System.Drawing.Size(106, 16);
			this.label6.TabIndex = 263;
			this.label6.Text = "Paquetes enviados";
			this.panel4.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel4.Controls.Add(this.Status);
			this.panel4.Controls.Add(this.label5);
			this.panel4.Location = new System.Drawing.Point(178, 60);
			this.panel4.Name = "panel4";
			this.panel4.Size = new System.Drawing.Size(328, 18);
			this.panel4.TabIndex = 285;
			this.Status.AutoSize = true;
			this.Status.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.Status.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.Status.Location = new System.Drawing.Point(229, 1);
			this.Status.Name = "Status";
			this.Status.Size = new System.Drawing.Size(84, 16);
			this.Status.TabIndex = 10;
			this.Status.Text = "Loading info...";
			this.label5.AutoSize = true;
			this.label5.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label5.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label5.Location = new System.Drawing.Point(3, 1);
			this.label5.Name = "label5";
			this.label5.Size = new System.Drawing.Size(43, 16);
			this.label5.TabIndex = 262;
			this.label5.Text = "Estado";
			this.panel1.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel1.Controls.Add(this.label28);
			this.panel1.Controls.Add(this.HostName);
			this.panel1.Location = new System.Drawing.Point(178, 36);
			this.panel1.Name = "panel1";
			this.panel1.Size = new System.Drawing.Size(328, 18);
			this.panel1.TabIndex = 283;
			this.label28.AutoSize = true;
			this.label28.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label28.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label28.Location = new System.Drawing.Point(3, 1);
			this.label28.Name = "label28";
			this.label28.Size = new System.Drawing.Size(71, 16);
			this.label28.TabIndex = 284;
			this.label28.Text = "Dirección IP";
			this.HostName.AutoSize = true;
			this.HostName.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.HostName.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.HostName.Location = new System.Drawing.Point(229, 1);
			this.HostName.Name = "HostName";
			this.HostName.Size = new System.Drawing.Size(84, 16);
			this.HostName.TabIndex = 10;
			this.HostName.Text = "Loading info...";
			this.deviceHistory1.BackColor = System.Drawing.Color.FromArgb(83, 94, 108);
			this.deviceHistory1.Location = new System.Drawing.Point(11, 292);
			this.deviceHistory1.Name = "deviceHistory1";
			this.deviceHistory1.Padding = new System.Windows.Forms.Padding(2);
			this.deviceHistory1.Size = new System.Drawing.Size(130, 120);
			this.deviceHistory1.TabIndex = 265;
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
			base.AutoScaleDimensions = new System.Drawing.SizeF(96f, 96f);
			this.BackColor = System.Drawing.Color.FromArgb(28, 29, 32);
			base.ClientSize = new System.Drawing.Size(520, 478);
			base.Controls.Add(this.panel3);
			base.Controls.Add(this.TopPanel);
			this.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
			base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
			base.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
			base.Name = "frmDeviceInfo";
			base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.Text = "NetMonitor";
			this.TopPanel.ResumeLayout(false);
			this.TopPanel.PerformLayout();
			this.panelClose.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)this.closeBtn).EndInit();
			this.DeviceInfo.ResumeLayout(false);
			this.DeviceInfo.PerformLayout();
			((System.ComponentModel.ISupportInitialize)this.D_Status).EndInit();
			((System.ComponentModel.ISupportInitialize)this.Avatar).EndInit();
			this.panel11.ResumeLayout(false);
			this.panel11.PerformLayout();
			this.panel10.ResumeLayout(false);
			this.panel10.PerformLayout();
			this.panel9.ResumeLayout(false);
			this.panel9.PerformLayout();
			this.panel26.ResumeLayout(false);
			this.panel26.PerformLayout();
			this.panel25.ResumeLayout(false);
			this.panel25.PerformLayout();
			((System.ComponentModel.ISupportInitialize)this.StatusICON).EndInit();
			this.panel19.ResumeLayout(false);
			this.panel19.PerformLayout();
			this.panel18.ResumeLayout(false);
			this.panel18.PerformLayout();
			this.panel3.ResumeLayout(false);
			this.panel15.ResumeLayout(false);
			this.panel15.PerformLayout();
			this.panel2.ResumeLayout(false);
			this.panel2.PerformLayout();
			this.panel12.ResumeLayout(false);
			this.panel12.PerformLayout();
			this.panel13.ResumeLayout(false);
			this.panel13.PerformLayout();
			this.panel14.ResumeLayout(false);
			this.panel14.PerformLayout();
			this.panel6.ResumeLayout(false);
			this.panel6.PerformLayout();
			this.panel7.ResumeLayout(false);
			this.panel7.PerformLayout();
			this.panel8.ResumeLayout(false);
			this.panel8.PerformLayout();
			this.panel5.ResumeLayout(false);
			this.panel5.PerformLayout();
			this.panel4.ResumeLayout(false);
			this.panel4.PerformLayout();
			this.panel1.ResumeLayout(false);
			this.panel1.PerformLayout();
			base.ResumeLayout(false);
		}
	}
}
