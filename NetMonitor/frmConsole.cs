using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NetMonitor.Properties;

namespace NetMonitor
{
	public class frmConsole : Form
	{
		public static frmConsole frm;

		private bool mouseDown;

		private Point lastLocation;

		public static string Win32;

		public bool Ready = false;

		public DeviceBox BOXmenu;

		private string Command;

		private const int WM_VSCROLL = 277;

		private const int SB_PAGEBOTTOM = 7;

		private IContainer components = null;

		private Panel panelMin;

		private PictureBox minBtn;

		private Panel panelClose;

		private PictureBox closeBtn;

		private Label status;

		private Panel pnlButtom;

		private Panel PanelPing;

		private Label label1;

		private RichTextBox txtConsole;

		private TextBox textBox;

		private Panel panel1;

		public frmConsole(string command)
		{
		}

		public frmConsole(DeviceBox menuBOX, bool constante = false)
		{
			InitializeComponent();
			base.TopMost = true;
			Control.CheckForIllegalCrossThreadCalls = false;
			frm = this;
			BOXmenu = menuBOX;
			if (constante)
			{
				Command = "ping " + menuBOX.IpName + " /t";
			}
			else
			{
				Command = "ping " + menuBOX.IpName;
			}
		}

		private void frmMain_Load(object sender, EventArgs e)
		{
			ThreadManager.RunThread(delegate
			{
				txtConsole.Clear();
				textBox.Focus();
				Process process = new Process
				{
					StartInfo = new ProcessStartInfo
					{
						FileName = "cmd.exe",
						Arguments = "/c " + Command,
						UseShellExecute = false,
						RedirectStandardOutput = true,
						CreateNoWindow = true
					}
				};
				process.Start();
				while (!process.StandardOutput.EndOfStream)
				{
					string text = process.StandardOutput.ReadLine();
					RichTextBox richTextBox = txtConsole;
					richTextBox.Text = richTextBox.Text + text + Environment.NewLine;
				}
			});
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

		private void panelMin_MouseMove(object sender, MouseEventArgs e)
		{
			panelMin.BackColor = Color.FromArgb(53, 64, 78);
		}

		private void panelMin_MouseLeave(object sender, EventArgs e)
		{
			panelMin.BackColor = Color.FromArgb(43, 54, 68);
		}

		private void panelClose_MouseMove(object sender, MouseEventArgs e)
		{
			panelClose.BackColor = Color.FromArgb(53, 64, 78);
		}

		private void panelClose_MouseLeave(object sender, EventArgs e)
		{
			panelClose.BackColor = Color.FromArgb(43, 54, 68);
		}

		private void closeBtn_Click(object sender, EventArgs e)
		{
			Close();
		}

		private void minBtn_Click(object sender, EventArgs e)
		{
			base.WindowState = FormWindowState.Minimized;
		}

		private void frmMain_FormClosing(object sender, FormClosingEventArgs e)
		{
		}

		private void backgroundWorker1_DoWork(object sender, DoWorkEventArgs e)
		{
		}

		private void txtConsole_KeyDown(object sender, KeyEventArgs e)
		{
			e.SuppressKeyPress = true;
		}

		private void txtConsole_TextChanged(object sender, EventArgs e)
		{
			if (txtConsole.Text.Contains("Media = "))
			{
				try
				{
					for (int i = 0; i < txtConsole.Lines.Count(); i++)
					{
						if (txtConsole.Lines[i].Contains("Media = "))
						{
							BOXmenu.Ping = txtConsole.Lines[i].Split(new char[1] { '=' })[3].Replace("ms", " ms");
							BOXmenu.Status = ConnectionStatus.Online;
						}
					}
				}
				catch
				{
					BOXmenu.Ping = "3 ms";
					BOXmenu.Status = ConnectionStatus.Online;
					BOXmenu.Status = ConnectionStatus.Online;
				}
			}
			ScrollToBottom(txtConsole);
		}

		[DllImport("user32.dll", CharSet = CharSet.Auto)]
		private static extern int SendMessage(IntPtr hWnd, int wMsg, IntPtr wParam, IntPtr lParam);

		public static void ScrollToBottom(RichTextBox MyRichTextBox)
		{
			SendMessage(MyRichTextBox.Handle, 277, (IntPtr)7, IntPtr.Zero);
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
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NetMonitor.frmConsole));
			this.panelMin = new System.Windows.Forms.Panel();
			this.minBtn = new System.Windows.Forms.PictureBox();
			this.panelClose = new System.Windows.Forms.Panel();
			this.closeBtn = new System.Windows.Forms.PictureBox();
			this.status = new System.Windows.Forms.Label();
			this.pnlButtom = new System.Windows.Forms.Panel();
			this.PanelPing = new System.Windows.Forms.Panel();
			this.textBox = new System.Windows.Forms.TextBox();
			this.txtConsole = new System.Windows.Forms.RichTextBox();
			this.label1 = new System.Windows.Forms.Label();
			this.panel1 = new System.Windows.Forms.Panel();
			this.panelMin.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.minBtn).BeginInit();
			this.panelClose.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.closeBtn).BeginInit();
			this.PanelPing.SuspendLayout();
			this.panel1.SuspendLayout();
			base.SuspendLayout();
			this.panelMin.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panelMin.Controls.Add(this.minBtn);
			this.panelMin.Dock = System.Windows.Forms.DockStyle.Right;
			this.panelMin.Location = new System.Drawing.Point(449, 0);
			this.panelMin.Name = "panelMin";
			this.panelMin.Size = new System.Drawing.Size(38, 26);
			this.panelMin.TabIndex = 6;
			this.panelMin.Click += new System.EventHandler(minBtn_Click);
			this.panelMin.MouseLeave += new System.EventHandler(panelMin_MouseLeave);
			this.panelMin.MouseMove += new System.Windows.Forms.MouseEventHandler(panelMin_MouseMove);
			this.minBtn.Image = NetMonitor.Properties.Resources.minimise;
			this.minBtn.Location = new System.Drawing.Point(14, 8);
			this.minBtn.Name = "minBtn";
			this.minBtn.Size = new System.Drawing.Size(13, 12);
			this.minBtn.TabIndex = 4;
			this.minBtn.TabStop = false;
			this.minBtn.Click += new System.EventHandler(minBtn_Click);
			this.minBtn.MouseLeave += new System.EventHandler(panelMin_MouseLeave);
			this.minBtn.MouseMove += new System.Windows.Forms.MouseEventHandler(panelMin_MouseMove);
			this.panelClose.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panelClose.Controls.Add(this.closeBtn);
			this.panelClose.Dock = System.Windows.Forms.DockStyle.Right;
			this.panelClose.Location = new System.Drawing.Point(487, 0);
			this.panelClose.Name = "panelClose";
			this.panelClose.Size = new System.Drawing.Size(39, 26);
			this.panelClose.TabIndex = 5;
			this.panelClose.Click += new System.EventHandler(closeBtn_Click);
			this.panelClose.MouseLeave += new System.EventHandler(panelClose_MouseLeave);
			this.panelClose.MouseMove += new System.Windows.Forms.MouseEventHandler(panelClose_MouseMove);
			this.closeBtn.Image = NetMonitor.Properties.Resources.close;
			this.closeBtn.Location = new System.Drawing.Point(13, 5);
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
			this.pnlButtom.BackColor = System.Drawing.Color.FromArgb(33, 37, 43);
			this.pnlButtom.Location = new System.Drawing.Point(0, 305);
			this.pnlButtom.Name = "pnlButtom";
			this.pnlButtom.Size = new System.Drawing.Size(533, 22);
			this.pnlButtom.TabIndex = 234;
			this.PanelPing.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.PanelPing.Controls.Add(this.textBox);
			this.PanelPing.Controls.Add(this.txtConsole);
			this.PanelPing.Location = new System.Drawing.Point(3, 31);
			this.PanelPing.Name = "PanelPing";
			this.PanelPing.Size = new System.Drawing.Size(521, 273);
			this.PanelPing.TabIndex = 245;
			this.textBox.Location = new System.Drawing.Point(535, 193);
			this.textBox.Name = "textBox";
			this.textBox.Size = new System.Drawing.Size(14, 23);
			this.textBox.TabIndex = 1;
			this.txtConsole.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.txtConsole.BorderStyle = System.Windows.Forms.BorderStyle.None;
			this.txtConsole.ForeColor = System.Drawing.SystemColors.ScrollBar;
			this.txtConsole.Location = new System.Drawing.Point(6, 0);
			this.txtConsole.Name = "txtConsole";
			this.txtConsole.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.Vertical;
			this.txtConsole.Size = new System.Drawing.Size(509, 273);
			this.txtConsole.TabIndex = 25;
			this.txtConsole.Text = "";
			this.txtConsole.TextChanged += new System.EventHandler(txtConsole_TextChanged);
			this.txtConsole.KeyDown += new System.Windows.Forms.KeyEventHandler(txtConsole_KeyDown);
			this.label1.AutoSize = true;
			this.label1.Font = new System.Drawing.Font("Segoe UI Symbol", 8.5f, System.Drawing.FontStyle.Bold);
			this.label1.ForeColor = System.Drawing.Color.FromArgb(147, 157, 160);
			this.label1.Location = new System.Drawing.Point(3, 5);
			this.label1.Name = "label1";
			this.label1.Size = new System.Drawing.Size(57, 15);
			this.label1.TabIndex = 247;
			this.label1.Text = "Consola";
			this.label1.MouseDown += new System.Windows.Forms.MouseEventHandler(frmMain_MouseDown);
			this.label1.MouseMove += new System.Windows.Forms.MouseEventHandler(frmMain_MouseMove);
			this.label1.MouseUp += new System.Windows.Forms.MouseEventHandler(frmMain_MouseUp);
			this.panel1.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel1.Controls.Add(this.label1);
			this.panel1.Controls.Add(this.panelMin);
			this.panel1.Controls.Add(this.panelClose);
			this.panel1.Dock = System.Windows.Forms.DockStyle.Top;
			this.panel1.Location = new System.Drawing.Point(0, 0);
			this.panel1.Name = "panel1";
			this.panel1.Size = new System.Drawing.Size(526, 26);
			this.panel1.TabIndex = 26;
			this.panel1.MouseDown += new System.Windows.Forms.MouseEventHandler(frmMain_MouseDown);
			this.panel1.MouseMove += new System.Windows.Forms.MouseEventHandler(frmMain_MouseMove);
			this.panel1.MouseUp += new System.Windows.Forms.MouseEventHandler(frmMain_MouseUp);
			base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 15f);
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			base.ClientSize = new System.Drawing.Size(526, 325);
			base.Controls.Add(this.panel1);
			base.Controls.Add(this.PanelPing);
			base.Controls.Add(this.pnlButtom);
			base.Controls.Add(this.status);
			this.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
			base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
			base.Name = "frmConsole";
			base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.Text = "NetMonitor";
			base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(frmMain_FormClosing);
			base.Load += new System.EventHandler(frmMain_Load);
			base.MouseDown += new System.Windows.Forms.MouseEventHandler(frmMain_MouseDown);
			base.MouseMove += new System.Windows.Forms.MouseEventHandler(frmMain_MouseMove);
			base.MouseUp += new System.Windows.Forms.MouseEventHandler(frmMain_MouseUp);
			this.panelMin.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)this.minBtn).EndInit();
			this.panelClose.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)this.closeBtn).EndInit();
			this.PanelPing.ResumeLayout(false);
			this.PanelPing.PerformLayout();
			this.panel1.ResumeLayout(false);
			this.panel1.PerformLayout();
			base.ResumeLayout(false);
			base.PerformLayout();
		}
	}
}
