using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using NetMonitor.Controls;
using NetMonitor.Properties;

namespace NetMonitor
{
	public class frmAddProfile : Form
	{
		public static frmAddProfile frm;

		private bool mouseDown;

		private Point lastLocation;

		public bool Ready = false;

		public DeviceBox menuBOX;

		private IContainer components = null;

		private Panel panelClose;

		private PictureBox closeBtn;

		private Label status;

		private TextBox textBox1;

		private NmButton BT_Create;

		private Button button1;

		private NmTextBox NewProfile;

		private Label label10;

		private Panel panel1;

		public frmAddProfile()
		{
			InitializeComponent();
			base.TopMost = true;
			Control.CheckForIllegalCrossThreadCalls = false;
			frm = this;
		}

		private void FrmMain_Load(object sender, EventArgs e)
		{
		}

		private void FrmMain_MouseUp(object sender, MouseEventArgs e)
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
			base.Visible = false;
		}

		private void AceptarBtn_Click(object sender, EventArgs e)
		{
			if (!string.IsNullOrEmpty(NewProfile.Text))
			{
				frmProfile.NewProfile = NewProfile.Text;
				button1.PerformClick();
			}
		}

		private void AceptarBtn_MouseMove(object sender, MouseEventArgs e)
		{
			BT_Create.ForeColor = Color.FromArgb(255, 255, 255);
		}

		private void AceptarBtn_MouseLeave(object sender, EventArgs e)
		{
			BT_Create.ForeColor = Color.FromArgb(147, 157, 160);
		}

		private void DeviceName_KeyDown(object sender, KeyEventArgs e)
		{
			Keys keyData = e.KeyData;
			Keys keys = keyData;
			if (keys <= Keys.KeyCode)
			{
				if (keys == Keys.Modifiers)
				{
					return;
				}
				switch (keys)
				{
				default:
					if (keys != Keys.KeyCode)
					{
						break;
					}
					return;
				case Keys.None:
					return;
				case Keys.LButton:
					return;
				case Keys.RButton:
					return;
				case Keys.Cancel:
					return;
				case Keys.MButton:
					return;
				case Keys.XButton1:
					return;
				case Keys.XButton2:
					return;
				case Keys.Back:
					return;
				case Keys.Tab:
					return;
				case Keys.LineFeed:
					return;
				case Keys.Clear:
					return;
				case Keys.Return:
					return;
				case Keys.ShiftKey:
					return;
				case Keys.ControlKey:
					return;
				case Keys.Menu:
					return;
				case Keys.Pause:
					return;
				case Keys.CapsLock:
					return;
				case Keys.KanaMode:
					return;
				case Keys.JunjaMode:
					return;
				case Keys.FinalMode:
					return;
				case Keys.KanjiMode:
					return;
				case Keys.Escape:
					return;
				case Keys.IMEConvert:
					return;
				case Keys.IMENonconvert:
					return;
				case Keys.IMEAceept:
					return;
				case Keys.IMEModeChange:
					return;
				case Keys.Space:
					return;
				case Keys.PageUp:
					return;
				case Keys.PageDown:
					return;
				case Keys.End:
					return;
				case Keys.Home:
					return;
				case Keys.Left:
					return;
				case Keys.Up:
					return;
				case Keys.Right:
					return;
				case Keys.Down:
					return;
				case Keys.Select:
					return;
				case Keys.Print:
					return;
				case Keys.Execute:
					return;
				case Keys.PrintScreen:
					return;
				case Keys.Insert:
					return;
				case Keys.Delete:
					return;
				case Keys.Help:
					return;
				case Keys.A:
					return;
				case Keys.B:
					return;
				case Keys.C:
					return;
				case Keys.D:
					return;
				case Keys.E:
					return;
				case Keys.F:
					return;
				case Keys.G:
					return;
				case Keys.H:
					return;
				case Keys.I:
					return;
				case Keys.J:
					return;
				case Keys.K:
					return;
				case Keys.L:
					return;
				case Keys.M:
					return;
				case Keys.N:
					return;
				case Keys.O:
					return;
				case Keys.P:
					return;
				case Keys.Q:
					return;
				case Keys.R:
					return;
				case Keys.S:
					return;
				case Keys.T:
					return;
				case Keys.U:
					return;
				case Keys.V:
					return;
				case Keys.W:
					return;
				case Keys.X:
					return;
				case Keys.Y:
					return;
				case Keys.Z:
					return;
				case Keys.LWin:
					return;
				case Keys.RWin:
					return;
				case Keys.Apps:
					return;
				case Keys.Sleep:
					return;
				case Keys.Multiply:
					return;
				case Keys.Add:
					return;
				case Keys.Separator:
					return;
				case Keys.Subtract:
					return;
				case Keys.Decimal:
					return;
				case Keys.Divide:
					return;
				case Keys.F1:
					return;
				case Keys.F2:
					return;
				case Keys.F3:
					return;
				case Keys.F4:
					return;
				case Keys.F5:
					return;
				case Keys.F6:
					return;
				case Keys.F7:
					return;
				case Keys.F8:
					return;
				case Keys.F9:
					return;
				case Keys.F10:
					return;
				case Keys.F11:
					return;
				case Keys.F12:
					return;
				case Keys.F13:
					return;
				case Keys.F14:
					return;
				case Keys.F15:
					return;
				case Keys.F16:
					return;
				case Keys.F17:
					return;
				case Keys.F18:
					return;
				case Keys.F19:
					return;
				case Keys.F20:
					return;
				case Keys.F21:
					return;
				case Keys.F22:
					return;
				case Keys.F23:
					return;
				case Keys.F24:
					return;
				case Keys.NumLock:
					return;
				case Keys.Scroll:
					return;
				case Keys.LShiftKey:
					return;
				case Keys.RShiftKey:
					return;
				case Keys.LControlKey:
					return;
				case Keys.RControlKey:
					return;
				case Keys.LMenu:
					return;
				case Keys.RMenu:
					return;
				case Keys.BrowserBack:
					return;
				case Keys.BrowserForward:
					return;
				case Keys.BrowserRefresh:
					return;
				case Keys.BrowserStop:
					return;
				case Keys.BrowserSearch:
					return;
				case Keys.BrowserFavorites:
					return;
				case Keys.BrowserHome:
					return;
				case Keys.VolumeMute:
					return;
				case Keys.VolumeDown:
					return;
				case Keys.VolumeUp:
					return;
				case Keys.MediaNextTrack:
					return;
				case Keys.MediaPreviousTrack:
					return;
				case Keys.MediaStop:
					return;
				case Keys.MediaPlayPause:
					return;
				case Keys.LaunchMail:
					return;
				case Keys.SelectMedia:
					return;
				case Keys.LaunchApplication1:
					return;
				case Keys.LaunchApplication2:
					return;
				case Keys.OemSemicolon:
					return;
				case Keys.Oemplus:
					return;
				case Keys.Oemcomma:
					return;
				case Keys.OemMinus:
					return;
				case Keys.OemPeriod:
					return;
				case Keys.OemQuestion:
					return;
				case Keys.Oemtilde:
					return;
				case Keys.OemOpenBrackets:
					return;
				case Keys.OemPipe:
					return;
				case Keys.ProcessKey:
					return;
				case Keys.Packet:
					return;
				case Keys.Attn:
					return;
				case Keys.Crsel:
					return;
				case Keys.Exsel:
					return;
				case Keys.EraseEof:
					return;
				case Keys.Play:
					return;
				case Keys.Zoom:
					return;
				case Keys.NoName:
					return;
				case Keys.Pa1:
					return;
				case Keys.OemClear:
					return;
				case Keys.Cancel | Keys.MButton:
				case Keys.Cancel | Keys.Back:
				case Keys.XButton2 | Keys.Back:
				case Keys.Return | Keys.RButton:
				case Keys.XButton2 | Keys.ShiftKey:
				case Keys.LineFeed | Keys.ShiftKey:
				case Keys.D0:
				case Keys.D1:
				case Keys.D2:
				case Keys.D3:
				case Keys.D4:
				case Keys.D5:
				case Keys.D6:
				case Keys.D7:
				case Keys.D8:
				case Keys.D9:
				case Keys.Print | Keys.ShiftKey:
				case Keys.Escape | Keys.Space:
				case Keys.IMEConvert | Keys.Space:
				case Keys.IMENonconvert | Keys.Space:
				case Keys.IMEAceept | Keys.Space:
				case Keys.IMEModeChange | Keys.Space:
				case (Keys)64:
				case (Keys)94:
				case Keys.NumPad0:
				case Keys.NumPad1:
				case Keys.NumPad2:
				case Keys.NumPad3:
				case Keys.NumPad4:
				case Keys.NumPad5:
				case Keys.NumPad6:
				case Keys.NumPad7:
				case Keys.NumPad8:
				case Keys.NumPad9:
				case Keys.Back | Keys.F17:
				case Keys.Tab | Keys.F17:
				case Keys.LineFeed | Keys.F17:
				case Keys.F20 | Keys.Back:
				case Keys.Clear | Keys.F17:
				case Keys.Return | Keys.F17:
				case Keys.F23 | Keys.Back:
				case Keys.F24 | Keys.Back:
				case Keys.Menu | Keys.F17:
				case Keys.Pause | Keys.F17:
				case Keys.CapsLock | Keys.F17:
				case Keys.KanaMode | Keys.F17:
				case Keys.F23 | Keys.ShiftKey:
				case Keys.JunjaMode | Keys.F17:
				case Keys.FinalMode | Keys.F17:
				case Keys.KanjiMode | Keys.F17:
				case Keys.LineFeed | Keys.NumLock:
				case Keys.Escape | Keys.F17:
				case Keys.IMEConvert | Keys.F17:
				case Keys.IMENonconvert | Keys.F17:
				case Keys.IMEAceept | Keys.F17:
				case Keys.IMEModeChange | Keys.F17:
				case Keys.D8 | Keys.F17:
				case Keys.D9 | Keys.F17:
				case Keys.A | Keys.F17:
				case Keys.B | Keys.F17:
				case Keys.C | Keys.F17:
				case Keys.D | Keys.F17:
				case Keys.E | Keys.F17:
				case Keys.F | Keys.F17:
				case Keys.G | Keys.F17:
				case Keys.H | Keys.F17:
				case Keys.I | Keys.F17:
				case Keys.J | Keys.F17:
				case Keys.K | Keys.F17:
				case Keys.L | Keys.F17:
				case Keys.M | Keys.F17:
				case Keys.N | Keys.F17:
				case Keys.O | Keys.F17:
				case Keys.P | Keys.F17:
				case Keys.Q | Keys.F17:
				case Keys.R | Keys.F17:
				case Keys.S | Keys.F17:
				case Keys.T | Keys.F17:
				case Keys.U | Keys.F17:
				case Keys.V | Keys.F17:
				case Keys.W | Keys.F17:
				case Keys.X | Keys.F17:
				case Keys.Y | Keys.F17:
				case Keys.Z | Keys.F17:
				case Keys.OemCloseBrackets:
				case Keys.OemQuotes:
				case Keys.Oem8:
				case Keys.NumPad0 | Keys.F17:
				case Keys.NumPad1 | Keys.F17:
				case Keys.OemBackslash:
				case Keys.NumPad3 | Keys.F17:
				case Keys.NumPad4 | Keys.F17:
				case Keys.NumPad6 | Keys.F17:
				case Keys.NumPad8 | Keys.F17:
				case Keys.NumPad9 | Keys.F17:
				case Keys.Multiply | Keys.F17:
				case Keys.Add | Keys.F17:
				case Keys.Separator | Keys.F17:
				case Keys.Subtract | Keys.F17:
				case Keys.Decimal | Keys.F17:
				case Keys.Divide | Keys.F17:
				case Keys.F1 | Keys.F17:
				case Keys.F2 | Keys.F17:
				case Keys.F3 | Keys.F17:
				case Keys.F4 | Keys.F17:
				case Keys.F5 | Keys.F17:
				case Keys.F6 | Keys.F17:
					break;
				}
			}
			else if (keys == Keys.Shift || keys == Keys.Control || keys == Keys.Alt)
			{
				return;
			}
			e.SuppressKeyPress = true;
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
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NetMonitor.frmAddProfile));
			this.panelClose = new System.Windows.Forms.Panel();
			this.closeBtn = new System.Windows.Forms.PictureBox();
			this.status = new System.Windows.Forms.Label();
			this.textBox1 = new System.Windows.Forms.TextBox();
			this.button1 = new System.Windows.Forms.Button();
			this.label10 = new System.Windows.Forms.Label();
			this.panel1 = new System.Windows.Forms.Panel();
			this.NewProfile = new NetMonitor.Controls.NmTextBox();
			this.BT_Create = new NetMonitor.Controls.NmButton();
			this.panelClose.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.closeBtn).BeginInit();
			this.panel1.SuspendLayout();
			base.SuspendLayout();
			this.panelClose.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panelClose.Controls.Add(this.closeBtn);
			this.panelClose.Dock = System.Windows.Forms.DockStyle.Right;
			this.panelClose.Location = new System.Drawing.Point(295, 0);
			this.panelClose.Name = "panelClose";
			this.panelClose.Size = new System.Drawing.Size(38, 28);
			this.panelClose.TabIndex = 5;
			this.panelClose.Click += new System.EventHandler(closeBtn_Click);
			this.panelClose.MouseLeave += new System.EventHandler(panelClose_MouseLeave);
			this.panelClose.MouseMove += new System.Windows.Forms.MouseEventHandler(panelClose_MouseMove);
			this.closeBtn.Image = NetMonitor.Properties.Resources.close;
			this.closeBtn.Location = new System.Drawing.Point(11, 6);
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
			this.textBox1.Location = new System.Drawing.Point(378, 34);
			this.textBox1.Name = "textBox1";
			this.textBox1.Size = new System.Drawing.Size(17, 23);
			this.textBox1.TabIndex = 1;
			this.button1.DialogResult = System.Windows.Forms.DialogResult.OK;
			this.button1.Location = new System.Drawing.Point(361, 123);
			this.button1.Name = "button1";
			this.button1.Size = new System.Drawing.Size(75, 23);
			this.button1.TabIndex = 250;
			this.button1.Text = "button1";
			this.button1.UseVisualStyleBackColor = true;
			this.label10.AutoSize = true;
			this.label10.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label10.ForeColor = System.Drawing.Color.White;
			this.label10.Location = new System.Drawing.Point(12, 34);
			this.label10.Name = "label10";
			this.label10.Size = new System.Drawing.Size(75, 16);
			this.label10.TabIndex = 251;
			this.label10.Text = "Profile name";
			this.panel1.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel1.Controls.Add(this.panelClose);
			this.panel1.Dock = System.Windows.Forms.DockStyle.Top;
			this.panel1.Location = new System.Drawing.Point(0, 0);
			this.panel1.Name = "panel1";
			this.panel1.Size = new System.Drawing.Size(333, 28);
			this.panel1.TabIndex = 253;
			this.NewProfile.ActivatedBackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.NewProfile.BorderColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.NewProfile.Color = System.Drawing.Color.FromArgb(50, 61, 75);
			this.NewProfile.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.NewProfile.IsPassword = false;
			this.NewProfile.Location = new System.Drawing.Point(15, 56);
			this.NewProfile.Logo = null;
			this.NewProfile.LogoCursor = System.Windows.Forms.Cursors.Default;
			this.NewProfile.Name = "NewProfile";
			this.NewProfile.OnlyNumbers = false;
			this.NewProfile.ShowLogo = true;
			this.NewProfile.Size = new System.Drawing.Size(196, 35);
			this.NewProfile.TabIndex = 252;
			this.NewProfile.KeyDown += new System.Windows.Forms.KeyEventHandler(DeviceName_KeyDown);
			this.BT_Create.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.BT_Create.BackColorMouseOver = System.Drawing.Color.FromArgb(57, 62, 63);
			this.BT_Create.Cursor = System.Windows.Forms.Cursors.Hand;
			this.BT_Create.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.BT_Create.ForeColor = System.Drawing.Color.White;
			this.BT_Create.ForeColorMouseOver = System.Drawing.Color.White;
			this.BT_Create.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.BT_Create.ImageIcon = null;
			this.BT_Create.Location = new System.Drawing.Point(217, 56);
			this.BT_Create.MenuMode = false;
			this.BT_Create.Name = "BT_Create";
			this.BT_Create.Rounded = false;
			this.BT_Create.Size = new System.Drawing.Size(100, 34);
			this.BT_Create.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.BT_Create.TabIndex = 249;
			this.BT_Create.Text = "Create";
			this.BT_Create.Click += new System.EventHandler(AceptarBtn_Click);
			this.BT_Create.MouseLeave += new System.EventHandler(AceptarBtn_MouseLeave);
			this.BT_Create.MouseMove += new System.Windows.Forms.MouseEventHandler(AceptarBtn_MouseMove);
			base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 15f);
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			base.ClientSize = new System.Drawing.Size(333, 109);
			base.Controls.Add(this.panel1);
			base.Controls.Add(this.NewProfile);
			base.Controls.Add(this.label10);
			base.Controls.Add(this.button1);
			base.Controls.Add(this.BT_Create);
			base.Controls.Add(this.textBox1);
			base.Controls.Add(this.status);
			this.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
			base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
			base.Name = "frmAddProfile";
			base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.Text = "NetMonitor";
			base.Load += new System.EventHandler(FrmMain_Load);
			base.MouseDown += new System.Windows.Forms.MouseEventHandler(frmMain_MouseDown);
			base.MouseMove += new System.Windows.Forms.MouseEventHandler(frmMain_MouseMove);
			base.MouseUp += new System.Windows.Forms.MouseEventHandler(FrmMain_MouseUp);
			this.panelClose.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)this.closeBtn).EndInit();
			this.panel1.ResumeLayout(false);
			base.ResumeLayout(false);
			base.PerformLayout();
		}
	}
}
