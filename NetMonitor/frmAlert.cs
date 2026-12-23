using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NetMonitor.Properties;

namespace NetMonitor
{
	public class frmAlert : Form
	{
		public static frmAlert frm;

		private bool mouseDown;

		private Point lastLocation;

		public static string Win32;

		public bool Ready = false;

		public static readonly IntPtr HWND_TOPMOST = (IntPtr)(-1);

		public static readonly IntPtr HWND_BOTTOM = (IntPtr)1;

		private IContainer components = null;

		private Panel panelClose;

		private PictureBox closeBtn;

		private Label status;

		private PictureBox Avatar;

		private Label label1;

		private Label message;

		private Label Time;

		public frmAlert(DeviceBox BOX)
		{
			InitializeComponent();
			MoveToTopMost(base.Handle);
			base.TopMost = true;
			Control.CheckForIllegalCrossThreadCalls = false;
			frm = this;
			if (BOX.AlertOnConnect)
			{
				if (BOX.isWeb)
				{
					label1.Text = "EL EQUIPO ESTA ONLINE";
					Avatar.Image = Resources.glob_v2;
				}
				else
				{
					label1.Text = BOX.BoxName.ToUpper() + " ESTA ONLINE";
					Avatar.Image = Resources.My_Computer_lime_copia;
				}
				Time.Text = DateTime.Now.ToShortTimeString();
				message.Text = "El programa ha realizado ping con el" + Environment.NewLine + "ip " + BOX.IpName;
				if (frmMain.CustomSound)
				{
					if (File.Exists(frmMain.CustomSoundPatch))
					{
						try
						{
							SoundPlayer soundPlayer = new SoundPlayer(frmMain.CustomSoundPatch);
							soundPlayer.Play();
						}
						catch
						{
							SoundPlayer soundPlayer2 = new SoundPlayer(Resources.sound_start_record);
							soundPlayer2.Play();
						}
					}
					else
					{
						SoundPlayer soundPlayer3 = new SoundPlayer(Resources.sound_start_record);
						soundPlayer3.Play();
					}
				}
				else
				{
					SoundPlayer soundPlayer4 = new SoundPlayer(Resources.sound_start_record);
					soundPlayer4.Play();
				}
			}
			else if (BOX.AlertOnDisconnect)
			{
				if (BOX.isWeb)
				{
					label1.Text = "EL EQUIPO ESTA OFFLINE";
					Avatar.Image = Resources.glob_v2;
				}
				else
				{
					label1.Text = BOX.BoxName.ToUpper() + " ESTA OFFLINE";
					Avatar.Image = Resources.My_Computer_lime_copia;
				}
				Time.Text = DateTime.Now.ToShortTimeString();
				message.Text = "El programa ha dejado de dar ping" + Environment.NewLine + " con el ip " + BOX.IpName;
				if (frmMain.CustomSound)
				{
					if (File.Exists(frmMain.CustomSoundPatch))
					{
						try
						{
							SoundPlayer soundPlayer5 = new SoundPlayer(frmMain.CustomSoundPatch);
							soundPlayer5.Play();
						}
						catch
						{
							SoundPlayer soundPlayer6 = new SoundPlayer(Resources.sound_start_record);
							soundPlayer6.Play();
						}
					}
					else
					{
						SoundPlayer soundPlayer7 = new SoundPlayer(Resources.sound_start_record);
						soundPlayer7.Play();
					}
				}
				else
				{
					SoundPlayer soundPlayer8 = new SoundPlayer(Resources.sound_start_record);
					soundPlayer8.Play();
				}
			}
			BOX.ClearAlerts();
			if (BOX.CustomAvatar)
			{
				Avatar.Image = BOX.Avatar.Image;
			}
		}

		private void frmMain_Load(object sender, EventArgs e)
		{
		}

		[DllImport("user32.dll")]
		public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

		private void MoveToTopMost(IntPtr handle)
		{
			SetWindowPos(handle, HWND_TOPMOST, 0, 0, 0, 0, 1043u);
		}

		private void frmMain_MouseUp(object sender, MouseEventArgs e)
		{
			mouseDown = false;
			base.Opacity = 100.0;
		}

		private void frmMain_MouseDown(object sender, MouseEventArgs e)
		{
			mouseDown = true;
			lastLocation = e.Location;
		}

		private void frmMain_MouseMove(object sender, MouseEventArgs e)
		{
			if (mouseDown)
			{
				base.Location = new Point(base.Location.X - lastLocation.X + e.X, base.Location.Y - lastLocation.Y + e.Y);
				Update();
				base.Opacity = 0.93;
			}
		}

		private void panelClose_MouseMove(object sender, MouseEventArgs e)
		{
			panelClose.BackColor = Color.FromArgb(57, 62, 63);
		}

		private void panelClose_MouseLeave(object sender, EventArgs e)
		{
			panelClose.BackColor = Color.FromArgb(43, 47, 48);
		}

		private void closeBtn_Click(object sender, EventArgs e)
		{
			Close();
		}

		private void frmMain_FormClosing(object sender, FormClosingEventArgs e)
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
			try
			{
				if (disposing && components != null)
				{
					components.Dispose();
				}
				base.Dispose(disposing);
			}
			catch
			{
			}
		}

		private void InitializeComponent()
		{
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NetMonitor.frmAlert));
			this.panelClose = new System.Windows.Forms.Panel();
			this.closeBtn = new System.Windows.Forms.PictureBox();
			this.status = new System.Windows.Forms.Label();
			this.label1 = new System.Windows.Forms.Label();
			this.message = new System.Windows.Forms.Label();
			this.Avatar = new System.Windows.Forms.PictureBox();
			this.Time = new System.Windows.Forms.Label();
			this.panelClose.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.closeBtn).BeginInit();
			((System.ComponentModel.ISupportInitialize)this.Avatar).BeginInit();
			base.SuspendLayout();
			this.panelClose.BackColor = System.Drawing.Color.FromArgb(43, 47, 48);
			this.panelClose.Controls.Add(this.closeBtn);
			this.panelClose.Location = new System.Drawing.Point(332, 0);
			this.panelClose.Name = "panelClose";
			this.panelClose.Size = new System.Drawing.Size(45, 30);
			this.panelClose.TabIndex = 5;
			this.panelClose.Click += new System.EventHandler(closeBtn_Click);
			this.panelClose.MouseLeave += new System.EventHandler(panelClose_MouseLeave);
			this.panelClose.MouseMove += new System.Windows.Forms.MouseEventHandler(panelClose_MouseMove);
			this.closeBtn.Image = NetMonitor.Properties.Resources.close;
			this.closeBtn.Location = new System.Drawing.Point(12, 7);
			this.closeBtn.Name = "closeBtn";
			this.closeBtn.Size = new System.Drawing.Size(16, 16);
			this.closeBtn.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.closeBtn.TabIndex = 4;
			this.closeBtn.TabStop = false;
			this.closeBtn.Click += new System.EventHandler(closeBtn_Click);
			this.closeBtn.MouseLeave += new System.EventHandler(panelClose_MouseLeave);
			this.closeBtn.MouseMove += new System.Windows.Forms.MouseEventHandler(panelClose_MouseMove);
			this.status.AutoSize = true;
			this.status.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			this.status.Location = new System.Drawing.Point(14, 271);
			this.status.Name = "status";
			this.status.Size = new System.Drawing.Size(0, 15);
			this.status.TabIndex = 6;
			this.label1.AutoSize = true;
			this.label1.Font = new System.Drawing.Font("Segoe UI Symbol", 12f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
			this.label1.ForeColor = System.Drawing.Color.FromArgb(7, 164, 245);
			this.label1.Location = new System.Drawing.Point(131, 43);
			this.label1.Name = "label1";
			this.label1.Size = new System.Drawing.Size(146, 21);
			this.label1.TabIndex = 248;
			this.label1.Text = "PING REALIZADO";
			this.message.AutoSize = true;
			this.message.Font = new System.Drawing.Font("Segoe UI Symbol", 9.75f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.message.ForeColor = System.Drawing.Color.FromArgb(147, 157, 160);
			this.message.Location = new System.Drawing.Point(133, 64);
			this.message.Name = "message";
			this.message.Size = new System.Drawing.Size(191, 17);
			this.message.TabIndex = 249;
			this.message.Text = "El programa ha realizado ping ";
			this.Avatar.Image = NetMonitor.Properties.Resources.OnlinePC;
			this.Avatar.Location = new System.Drawing.Point(14, 24);
			this.Avatar.Name = "Avatar";
			this.Avatar.Size = new System.Drawing.Size(109, 109);
			this.Avatar.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.Avatar.TabIndex = 246;
			this.Avatar.TabStop = false;
			this.Time.AutoSize = true;
			this.Time.Font = new System.Drawing.Font("Segoe UI Symbol", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.Time.ForeColor = System.Drawing.Color.FromArgb(147, 157, 160);
			this.Time.Location = new System.Drawing.Point(330, 126);
			this.Time.Name = "Time";
			this.Time.Size = new System.Drawing.Size(37, 15);
			this.Time.TabIndex = 250;
			this.Time.Text = "10: 52";
			base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 15f);
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackColor = System.Drawing.Color.FromArgb(28, 29, 32);
			base.ClientSize = new System.Drawing.Size(373, 150);
			base.Controls.Add(this.Time);
			base.Controls.Add(this.message);
			base.Controls.Add(this.label1);
			base.Controls.Add(this.Avatar);
			base.Controls.Add(this.panelClose);
			base.Controls.Add(this.status);
			this.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
			base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
			base.Name = "frmAlert";
			base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.Text = "NetMonitor";
			base.TopMost = true;
			base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(frmMain_FormClosing);
			base.Load += new System.EventHandler(frmMain_Load);
			base.MouseDown += new System.Windows.Forms.MouseEventHandler(frmMain_MouseDown);
			base.MouseMove += new System.Windows.Forms.MouseEventHandler(frmMain_MouseMove);
			base.MouseUp += new System.Windows.Forms.MouseEventHandler(frmMain_MouseUp);
			this.panelClose.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)this.closeBtn).EndInit();
			((System.ComponentModel.ISupportInitialize)this.Avatar).EndInit();
			base.ResumeLayout(false);
			base.PerformLayout();
		}
	}
}
