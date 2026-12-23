using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using NetMonitor.Controls;

namespace NetMonitor
{
	public class frmSendMessage : Form
	{
		private bool mouseDown;

		private Point lastLocation;

		private DeviceBox box;

		private IPAddress iPAddress;

		private IContainer components = null;

		private Button _accept;

		private Button ok;

		private Panel panel1;

		private NmButton BT_Accept;

		private NmButton BT_Cancel;

		private Panel panel2;

		private Label label2;

		private TextBox txtMessage;

		private Panel panel3;

		private Label Info;

		public frmSendMessage(DeviceBox box)
		{
			InitializeComponent();
			Control.CheckForIllegalCrossThreadCalls = false;
			this.box = box;
			if (box == null)
			{
				Close();
			}
			label2.Text = "Message to " + box.BoxName;
		}

		public frmSendMessage(IPAddress iPAddress)
		{
			InitializeComponent();
			Control.CheckForIllegalCrossThreadCalls = false;
			this.iPAddress = iPAddress;
			label2.Text = "Message to " + iPAddress.ToString();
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
			Close();
		}

		private void SendMsg_Click(object sender, EventArgs e)
		{
			Task.Run(delegate
			{
				try
				{
					byte[] bytes = Encoding.Default.GetBytes(txtMessage.Text);
					string text = ((box != null) ? box.IpName : iPAddress.ToString());
					HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("http://" + text + ":28082/onMessage");
					httpWebRequest.Method = "POST";
					using (Stream stream = httpWebRequest.GetRequestStream())
					{
						stream.Write(bytes, 0, bytes.Length);
					}
					Stream responseStream = httpWebRequest.GetResponse().GetResponseStream();
					Info.Text = "Done";
					Info.ForeColor = Color.Green;
					txtMessage.Clear();
				}
				catch (Exception)
				{
					Info.Text = "Error sending";
					Info.ForeColor = Color.Red;
				}
			});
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
			base.Dispose(disposing);
		}

		private void InitializeComponent()
		{
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NetMonitor.frmSendMessage));
			this._accept = new System.Windows.Forms.Button();
			this.ok = new System.Windows.Forms.Button();
			this.panel1 = new System.Windows.Forms.Panel();
			this.Info = new System.Windows.Forms.Label();
			this.panel3 = new System.Windows.Forms.Panel();
			this.txtMessage = new System.Windows.Forms.TextBox();
			this.BT_Accept = new NetMonitor.Controls.NmButton();
			this.BT_Cancel = new NetMonitor.Controls.NmButton();
			this.panel2 = new System.Windows.Forms.Panel();
			this.label2 = new System.Windows.Forms.Label();
			this.panel1.SuspendLayout();
			this.panel3.SuspendLayout();
			this.panel2.SuspendLayout();
			base.SuspendLayout();
			this._accept.DialogResult = System.Windows.Forms.DialogResult.OK;
			this._accept.Location = new System.Drawing.Point(485, 375);
			this._accept.Name = "acceptBtn";
			this._accept.Size = new System.Drawing.Size(75, 23);
			this._accept.TabIndex = 16;
			this._accept.Text = "button1";
			this._accept.UseVisualStyleBackColor = true;
			this.ok.DialogResult = System.Windows.Forms.DialogResult.OK;
			this.ok.Location = new System.Drawing.Point(483, 145);
			this.ok.Name = "ok";
			this.ok.Size = new System.Drawing.Size(18, 23);
			this.ok.TabIndex = 24;
			this.ok.Text = "ok";
			this.ok.UseVisualStyleBackColor = true;
			this.panel1.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel1.Controls.Add(this.Info);
			this.panel1.Controls.Add(this.panel3);
			this.panel1.Controls.Add(this.BT_Accept);
			this.panel1.Controls.Add(this.BT_Cancel);
			this.panel1.Controls.Add(this.panel2);
			this.panel1.Dock = System.Windows.Forms.DockStyle.Fill;
			this.panel1.Location = new System.Drawing.Point(0, 0);
			this.panel1.Name = "panel1";
			this.panel1.Size = new System.Drawing.Size(418, 306);
			this.panel1.TabIndex = 25;
			this.panel1.MouseDown += new System.Windows.Forms.MouseEventHandler(Event_MouseDown);
			this.panel1.MouseMove += new System.Windows.Forms.MouseEventHandler(Event_MouseMove);
			this.panel1.MouseUp += new System.Windows.Forms.MouseEventHandler(Event_MouseUp);
			this.Info.AutoSize = true;
			this.Info.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			this.Info.Location = new System.Drawing.Point(12, 265);
			this.Info.Name = "Info";
			this.Info.Size = new System.Drawing.Size(0, 16);
			this.Info.TabIndex = 30;
			this.panel3.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.panel3.Controls.Add(this.txtMessage);
			this.panel3.Location = new System.Drawing.Point(10, 32);
			this.panel3.Name = "panel3";
			this.panel3.Padding = new System.Windows.Forms.Padding(5);
			this.panel3.Size = new System.Drawing.Size(394, 216);
			this.panel3.TabIndex = 28;
			this.txtMessage.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.txtMessage.BorderStyle = System.Windows.Forms.BorderStyle.None;
			this.txtMessage.Cursor = System.Windows.Forms.Cursors.Default;
			this.txtMessage.Dock = System.Windows.Forms.DockStyle.Fill;
			this.txtMessage.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			this.txtMessage.Location = new System.Drawing.Point(5, 5);
			this.txtMessage.Multiline = true;
			this.txtMessage.Name = "txtMessage";
			this.txtMessage.Size = new System.Drawing.Size(384, 206);
			this.txtMessage.TabIndex = 26;
			this.BT_Accept.BackColor = System.Drawing.Color.FromArgb(60, 71, 85);
			this.BT_Accept.BackColorMouseOver = System.Drawing.Color.FromArgb(57, 62, 63);
			this.BT_Accept.Cursor = System.Windows.Forms.Cursors.Hand;
			this.BT_Accept.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.BT_Accept.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			this.BT_Accept.ForeColorMouseOver = System.Drawing.Color.Empty;
			this.BT_Accept.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.BT_Accept.ImageIcon = null;
			this.BT_Accept.Location = new System.Drawing.Point(212, 265);
			this.BT_Accept.Name = "acepctBtn";
			this.BT_Accept.Rounded = false;
			this.BT_Accept.Size = new System.Drawing.Size(93, 29);
			this.BT_Accept.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.BT_Accept.TabIndex = 27;
			this.BT_Accept.Text = "Enviar";
			this.BT_Accept.Click += new System.EventHandler(SendMsg_Click);
			this.BT_Cancel.BackColor = System.Drawing.Color.FromArgb(60, 71, 85);
			this.BT_Cancel.BackColorMouseOver = System.Drawing.Color.FromArgb(57, 62, 63);
			this.BT_Cancel.Cursor = System.Windows.Forms.Cursors.Hand;
			this.BT_Cancel.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.BT_Cancel.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			this.BT_Cancel.ForeColorMouseOver = System.Drawing.Color.Empty;
			this.BT_Cancel.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.BT_Cancel.ImageIcon = null;
			this.BT_Cancel.Location = new System.Drawing.Point(311, 265);
			this.BT_Cancel.Name = "cancelBtn";
			this.BT_Cancel.Rounded = false;
			this.BT_Cancel.Size = new System.Drawing.Size(93, 29);
			this.BT_Cancel.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.BT_Cancel.TabIndex = 26;
			this.BT_Cancel.Text = "Cancelar";
			this.BT_Cancel.Click += new System.EventHandler(cancelBtn_Click);
			this.panel2.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel2.Controls.Add(this.label2);
			this.panel2.Dock = System.Windows.Forms.DockStyle.Top;
			this.panel2.ForeColor = System.Drawing.Color.White;
			this.panel2.Location = new System.Drawing.Point(0, 0);
			this.panel2.Name = "panel2";
			this.panel2.Size = new System.Drawing.Size(418, 26);
			this.panel2.TabIndex = 24;
			this.panel2.MouseDown += new System.Windows.Forms.MouseEventHandler(Event_MouseDown);
			this.panel2.MouseMove += new System.Windows.Forms.MouseEventHandler(Event_MouseMove);
			this.panel2.MouseUp += new System.Windows.Forms.MouseEventHandler(Event_MouseUp);
			this.label2.AutoSize = true;
			this.label2.ForeColor = System.Drawing.Color.FromArgb(224, 224, 224);
			this.label2.Location = new System.Drawing.Point(7, 8);
			this.label2.Name = "label2";
			this.label2.Size = new System.Drawing.Size(71, 16);
			this.label2.TabIndex = 29;
			this.label2.Text = "Message to ";
			base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 16f);
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackColor = System.Drawing.Color.FromArgb(7, 164, 245);
			base.ClientSize = new System.Drawing.Size(418, 306);
			base.Controls.Add(this.panel1);
			base.Controls.Add(this.ok);
			base.Controls.Add(this._accept);
			this.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
			base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
			base.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
			base.Name = "frmSendMessage";
			base.ShowInTaskbar = false;
			base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.Text = "NetMonitor";
			this.panel1.ResumeLayout(false);
			this.panel1.PerformLayout();
			this.panel3.ResumeLayout(false);
			this.panel3.PerformLayout();
			this.panel2.ResumeLayout(false);
			this.panel2.PerformLayout();
			base.ResumeLayout(false);
		}
	}
}
