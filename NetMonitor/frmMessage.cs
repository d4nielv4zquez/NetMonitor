using System;
using System.ComponentModel;
using System.Drawing;
using System.Net;
using System.Windows.Forms;
using NetMonitor.Controls;

namespace NetMonitor
{
	public class frmMessage : Form
	{
		public enum TypeMessage
		{
			Alert,
			Normal,
			YesNo,
			UserMessage
		}

		private bool mouseDown;

		private Point lastLocation;

		public TypeMessage typeMessage;

		private IPAddress IPAddress;

		private IContainer components = null;

		private Button ok;

		private Panel panel1;

		private NmButton btn_Accept;

		private NmButton btn_Cancel;

		private Panel panel15;

		private Button _Cancel;

		private Panel panel2;

		private Label Header;

		private TextBox txtMessage;

		public frmMessage(string message, TypeMessage type, string header = "", IPAddress ipaddress = null)
		{
			InitializeComponent();
			Control.CheckForIllegalCrossThreadCalls = false;
			typeMessage = type;
			IPAddress = ipaddress;
			switch (typeMessage)
			{
			case TypeMessage.Normal:
				btn_Accept.Visible = false;
				btn_Cancel.Text = "Cerrar";
				txtMessage.MouseClick += TxtMessage_MouseClick;
				SetMouseMove(txtMessage);
				break;
			case TypeMessage.UserMessage:
			{
				Device deviceFromIP = DeviceManager.GetDeviceFromIP(IPAddress);
				if (deviceFromIP == null)
				{
					btn_Accept.Visible = false;
				}
				btn_Accept.Text = "Responder";
				btn_Cancel.Text = "Cerrar";
				txtMessage.Cursor = Cursors.IBeam;
				break;
			}
			default:
				SetMouseMove(txtMessage);
				txtMessage.MouseClick += TxtMessage_MouseClick;
				break;
			}
			txtMessage.Text = message;
			if (!string.IsNullOrEmpty(header))
			{
				Header.Text = header;
			}
		}

		private void SetMouseMove(Control control)
		{
			control.MouseDown += Event_MouseDown;
			control.MouseMove += Event_MouseMove;
			control.MouseUp += Event_MouseUp;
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

		private void cancelBtn_Click(object sender, EventArgs e)
		{
			_Cancel.PerformClick();
			Close();
		}

		private void acepctBtn_Click(object sender, EventArgs e)
		{
			if (typeMessage == TypeMessage.UserMessage)
			{
				DeviceBox boxFromIP = DeviceManager.GetBoxFromIP(IPAddress);
				if (boxFromIP != null)
				{
					frmSendMessage frmSendMessage2 = new frmSendMessage(boxFromIP);
					frmSendMessage2.ShowDialog();
				}
				else
				{
					frmSendMessage frmSendMessage3 = new frmSendMessage(IPAddress);
					frmSendMessage3.ShowDialog();
				}
			}
			ok.PerformClick();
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

		private void TxtMessage_KeyDown(object sender, KeyEventArgs e)
		{
			e.SuppressKeyPress = true;
		}

		private void TxtMessage_MouseClick(object sender, MouseEventArgs e)
		{
			btn_Accept.Focus();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing && components != null)
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		private void InitializeComponent()
		{
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NetMonitor.frmMessage));
			this.ok = new System.Windows.Forms.Button();
			this.panel1 = new System.Windows.Forms.Panel();
			this.btn_Accept = new NetMonitor.Controls.NmButton();
			this.btn_Cancel = new NetMonitor.Controls.NmButton();
			this.panel15 = new System.Windows.Forms.Panel();
			this.txtMessage = new System.Windows.Forms.TextBox();
			this._Cancel = new System.Windows.Forms.Button();
			this.panel2 = new System.Windows.Forms.Panel();
			this.Header = new System.Windows.Forms.Label();
			this.panel1.SuspendLayout();
			this.panel15.SuspendLayout();
			this.panel2.SuspendLayout();
			base.SuspendLayout();
			this.ok.DialogResult = System.Windows.Forms.DialogResult.OK;
			this.ok.Location = new System.Drawing.Point(483, 145);
			this.ok.Name = "ok";
			this.ok.Size = new System.Drawing.Size(18, 23);
			this.ok.TabIndex = 24;
			this.ok.Text = "ok";
			this.ok.UseVisualStyleBackColor = true;
			this.panel1.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.panel1.Controls.Add(this.btn_Accept);
			this.panel1.Controls.Add(this.btn_Cancel);
			this.panel1.Controls.Add(this.panel15);
			this.panel1.Controls.Add(this.panel2);
			this.panel1.Dock = System.Windows.Forms.DockStyle.Fill;
			this.panel1.Location = new System.Drawing.Point(0, 0);
			this.panel1.Name = "panel1";
			this.panel1.Size = new System.Drawing.Size(477, 195);
			this.panel1.TabIndex = 25;
			this.panel1.MouseDown += new System.Windows.Forms.MouseEventHandler(Event_MouseDown);
			this.panel1.MouseMove += new System.Windows.Forms.MouseEventHandler(Event_MouseMove);
			this.panel1.MouseUp += new System.Windows.Forms.MouseEventHandler(Event_MouseUp);
			this.btn_Accept.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.btn_Accept.BackColorMouseOver = System.Drawing.Color.FromArgb(57, 62, 63);
			this.btn_Accept.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btn_Accept.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.btn_Accept.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			this.btn_Accept.ForeColorMouseOver = System.Drawing.Color.Empty;
			this.btn_Accept.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.btn_Accept.ImageIcon = null;
			this.btn_Accept.Location = new System.Drawing.Point(273, 152);
			this.btn_Accept.Name = "btn_Accept";
			this.btn_Accept.Rounded = false;
			this.btn_Accept.Size = new System.Drawing.Size(93, 29);
			this.btn_Accept.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.btn_Accept.TabIndex = 27;
			this.btn_Accept.Text = "Aceptar";
			this.btn_Accept.Click += new System.EventHandler(acepctBtn_Click);
			this.btn_Cancel.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.btn_Cancel.BackColorMouseOver = System.Drawing.Color.FromArgb(57, 62, 63);
			this.btn_Cancel.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btn_Cancel.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.btn_Cancel.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			this.btn_Cancel.ForeColorMouseOver = System.Drawing.Color.Empty;
			this.btn_Cancel.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.btn_Cancel.ImageIcon = null;
			this.btn_Cancel.Location = new System.Drawing.Point(372, 152);
			this.btn_Cancel.Name = "btn_Cancel";
			this.btn_Cancel.Rounded = false;
			this.btn_Cancel.Size = new System.Drawing.Size(93, 29);
			this.btn_Cancel.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.btn_Cancel.TabIndex = 26;
			this.btn_Cancel.Text = "Cancelar";
			this.btn_Cancel.Click += new System.EventHandler(cancelBtn_Click);
			this.panel15.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.panel15.Controls.Add(this.txtMessage);
			this.panel15.Controls.Add(this._Cancel);
			this.panel15.Dock = System.Windows.Forms.DockStyle.Top;
			this.panel15.ForeColor = System.Drawing.Color.FromArgb(147, 157, 160);
			this.panel15.Location = new System.Drawing.Point(0, 26);
			this.panel15.Name = "panel15";
			this.panel15.Padding = new System.Windows.Forms.Padding(10);
			this.panel15.Size = new System.Drawing.Size(477, 120);
			this.panel15.TabIndex = 25;
			this.txtMessage.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.txtMessage.BorderStyle = System.Windows.Forms.BorderStyle.None;
			this.txtMessage.Cursor = System.Windows.Forms.Cursors.Default;
			this.txtMessage.Dock = System.Windows.Forms.DockStyle.Fill;
			this.txtMessage.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			this.txtMessage.Location = new System.Drawing.Point(10, 10);
			this.txtMessage.Multiline = true;
			this.txtMessage.Name = "txtMessage";
			this.txtMessage.Size = new System.Drawing.Size(457, 100);
			this.txtMessage.TabIndex = 26;
			this.txtMessage.KeyDown += new System.Windows.Forms.KeyEventHandler(TxtMessage_KeyDown);
			this._Cancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
			this._Cancel.Location = new System.Drawing.Point(484, 90);
			this._Cancel.Name = "Cancel";
			this._Cancel.Size = new System.Drawing.Size(16, 23);
			this._Cancel.TabIndex = 25;
			this._Cancel.Text = "cancel";
			this._Cancel.UseVisualStyleBackColor = true;
			this.panel2.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel2.Controls.Add(this.Header);
			this.panel2.Dock = System.Windows.Forms.DockStyle.Top;
			this.panel2.ForeColor = System.Drawing.Color.White;
			this.panel2.Location = new System.Drawing.Point(0, 0);
			this.panel2.Name = "panel2";
			this.panel2.Size = new System.Drawing.Size(477, 26);
			this.panel2.TabIndex = 24;
			this.panel2.MouseDown += new System.Windows.Forms.MouseEventHandler(Event_MouseDown);
			this.panel2.MouseMove += new System.Windows.Forms.MouseEventHandler(Event_MouseMove);
			this.panel2.MouseUp += new System.Windows.Forms.MouseEventHandler(Event_MouseUp);
			this.Header.AutoSize = true;
			this.Header.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			this.Header.Location = new System.Drawing.Point(9, 4);
			this.Header.Name = "Header";
			this.Header.Size = new System.Drawing.Size(52, 16);
			this.Header.TabIndex = 0;
			this.Header.Text = "Mensaje";
			base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 16f);
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackColor = System.Drawing.Color.FromArgb(7, 164, 245);
			base.ClientSize = new System.Drawing.Size(477, 195);
			base.Controls.Add(this.panel1);
			base.Controls.Add(this.ok);
			this.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
			base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
			base.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
			base.Name = "frmMessage";
			base.ShowInTaskbar = false;
			base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.panel1.ResumeLayout(false);
			this.panel15.ResumeLayout(false);
			this.panel15.PerformLayout();
			this.panel2.ResumeLayout(false);
			this.panel2.PerformLayout();
			base.ResumeLayout(false);
		}
	}
}
