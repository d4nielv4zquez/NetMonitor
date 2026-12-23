using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NetMonitor.Controls;
using NetMonitor.Properties;

namespace NetMonitor
{
	public class frmProfile : Form
	{
		public enum TypeMessage
		{
			Alert,
			Normal,
			YesNo
		}

		private bool mouseDown;

		private Point lastLocation;

		public TypeMessage typeMessage;

		public static string NewProfile;

		private IContainer components = null;

		private Panel panel1;

		private Button acceptBtn;

		private WebBrowser Browser;

		private Panel panel3;

		private Label label10;

		private NmButton SetProfile;

		private FlatComboBox profileBox;

		private NmButton DeleteProfile;

		private NmButton AddProfile;

		private Panel panelClose;

		private PictureBox closeBtn;

		public frmProfile()
		{
			InitializeComponent();
			Control.CheckForIllegalCrossThreadCalls = false;
			if (!Directory.Exists(modCommon.CurrentDirectory + "/Data"))
			{
				Directory.CreateDirectory(modCommon.CurrentDirectory + "/Data");
			}
			string[] files = Directory.GetFiles(modCommon.CurrentDirectory + "/Data", "*.json");
			string[] array = files;
			foreach (string path in array)
			{
				profileBox.Items.Add(Path.GetFileNameWithoutExtension(path));
			}
			SelectIndex(frmMain.CurrentSection);
		}

		private void SelectIndex(string Section)
		{
			for (int i = 0; i < profileBox.Items.Count; i++)
			{
				profileBox.SelectedIndex = i;
				if (profileBox.Text == Section)
				{
					break;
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

		private void cancelBtn_Click(object sender, EventArgs e)
		{
			Close();
		}

		private void FrmManager_Load(object sender, EventArgs e)
		{
		}

		private void SetProfile_Click(object sender, EventArgs e)
		{
			if (string.IsNullOrEmpty(profileBox.Text))
			{
				modCommon.Show("Seleccione un perfil para continuar");
				return;
			}
			frmMain.frm.LoadProfile(profileBox.Text);
			frmMain.CurrentSection = profileBox.Text;
		}

		private void AddProfile_Click(object sender, EventArgs e)
		{
			frmAddProfile frmAddProfile2 = new frmAddProfile();
			DialogResult dialogResult = frmAddProfile2.ShowDialog();
			if (dialogResult != DialogResult.OK)
			{
				return;
			}
			if (!File.Exists(modCommon.CurrentDirectory + "/Data/" + NewProfile + ".json"))
			{
				using (new FileStream(modCommon.CurrentDirectory + "/Data/" + NewProfile + ".json", FileMode.OpenOrCreate))
				{
				}
			}
			profileBox.Items.Add(NewProfile);
			SelectIndex(NewProfile);
		}

		private void Close_Click(object sender, EventArgs e)
		{
			Close();
		}

		private void Close_MouseMove(object sender, MouseEventArgs e)
		{
			panelClose.BackColor = Color.FromArgb(53, 64, 78);
		}

		private void Close_MouseLeave(object sender, EventArgs e)
		{
			panelClose.BackColor = Color.FromArgb(43, 54, 68);
		}

		private void DeleteProfile_Click(object sender, EventArgs e)
		{
			if (profileBox.Text == "Device")
			{
				frmMessage frmMessage2 = new frmMessage("El perfil que intenta eliminar es el perfil por defecto del programa." + Environment.NewLine + "Operación no válida.", frmMessage.TypeMessage.Normal);
				frmMessage2.ShowDialog();
				return;
			}
			frmMessage frmMessage3 = new frmMessage("Esta a punto de eliminar el perfil " + profileBox.Text + ". Esta acción no se podrá deshacer." + Environment.NewLine + "Desea continuar?", frmMessage.TypeMessage.YesNo);
			DialogResult dialogResult = frmMessage3.ShowDialog();
			if (dialogResult != DialogResult.OK)
			{
				return;
			}
			string profile = profileBox.Text;
			string data = Path.Combine(modCommon.CurrentDirectory, "Data");
			try
			{
				// Primero se cambia de perfil para no vaciar ni volver a guardar el eliminado.
				if (frmMain.CurrentSection == profile)
				{
					frmMain.frm.LoadProfile("Device");
				}
				File.Delete(Path.Combine(data, profile + ".json"));
				File.Delete(Path.Combine(data, profile + ".json.bak"));
				foreach (string image in Directory.GetFiles(Path.Combine(data, "Images"), "*.png"))
				{
					string file = Path.GetFileNameWithoutExtension(image);
					int cut = file.LastIndexOf('_');
					if (cut > 0 && file.Substring(0, cut) == profile)
					{
						File.Delete(image);
					}
				}
				profileBox.Items.Remove(profile);
				SelectIndex(frmMain.CurrentSection);
			}
			catch (IOException ex)
			{
				modCommon.Show("No se pudo eliminar el perfil: " + ex.Message);
			}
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
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NetMonitor.frmProfile));
			this.panel1 = new System.Windows.Forms.Panel();
			this.panelClose = new System.Windows.Forms.Panel();
			this.closeBtn = new System.Windows.Forms.PictureBox();
			this.acceptBtn = new System.Windows.Forms.Button();
			this.panel3 = new System.Windows.Forms.Panel();
			this.DeleteProfile = new NetMonitor.Controls.NmButton();
			this.AddProfile = new NetMonitor.Controls.NmButton();
			this.SetProfile = new NetMonitor.Controls.NmButton();
			this.profileBox = new FlatComboBox();
			this.label10 = new System.Windows.Forms.Label();
			this.Browser = new System.Windows.Forms.WebBrowser();
			this.panel1.SuspendLayout();
			this.panelClose.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.closeBtn).BeginInit();
			this.panel3.SuspendLayout();
			base.SuspendLayout();
			this.panel1.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel1.Controls.Add(this.panelClose);
			this.panel1.Dock = System.Windows.Forms.DockStyle.Top;
			this.panel1.ForeColor = System.Drawing.Color.White;
			this.panel1.Location = new System.Drawing.Point(0, 0);
			this.panel1.Name = "panel1";
			this.panel1.Size = new System.Drawing.Size(287, 26);
			this.panel1.TabIndex = 5;
			this.panel1.MouseDown += new System.Windows.Forms.MouseEventHandler(Event_MouseDown);
			this.panel1.MouseMove += new System.Windows.Forms.MouseEventHandler(Event_MouseMove);
			this.panel1.MouseUp += new System.Windows.Forms.MouseEventHandler(Event_MouseUp);
			this.panelClose.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panelClose.Controls.Add(this.closeBtn);
			this.panelClose.Dock = System.Windows.Forms.DockStyle.Right;
			this.panelClose.Location = new System.Drawing.Point(249, 0);
			this.panelClose.Name = "panelClose";
			this.panelClose.Size = new System.Drawing.Size(38, 26);
			this.panelClose.TabIndex = 23;
			this.panelClose.Click += new System.EventHandler(Close_Click);
			this.panelClose.MouseLeave += new System.EventHandler(Close_MouseLeave);
			this.panelClose.MouseMove += new System.Windows.Forms.MouseEventHandler(Close_MouseMove);
			this.closeBtn.Image = NetMonitor.Properties.Resources.close;
			this.closeBtn.Location = new System.Drawing.Point(11, 5);
			this.closeBtn.Name = "closeBtn";
			this.closeBtn.Size = new System.Drawing.Size(16, 16);
			this.closeBtn.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.closeBtn.TabIndex = 4;
			this.closeBtn.TabStop = false;
			this.closeBtn.Click += new System.EventHandler(Close_Click);
			this.closeBtn.MouseLeave += new System.EventHandler(Close_MouseLeave);
			this.closeBtn.MouseMove += new System.Windows.Forms.MouseEventHandler(Close_MouseMove);
			this.acceptBtn.DialogResult = System.Windows.Forms.DialogResult.OK;
			this.acceptBtn.Location = new System.Drawing.Point(485, 375);
			this.acceptBtn.Name = "acceptBtn";
			this.acceptBtn.Size = new System.Drawing.Size(75, 23);
			this.acceptBtn.TabIndex = 16;
			this.acceptBtn.Text = "button1";
			this.acceptBtn.UseVisualStyleBackColor = true;
			this.panel3.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.panel3.Controls.Add(this.DeleteProfile);
			this.panel3.Controls.Add(this.AddProfile);
			this.panel3.Controls.Add(this.SetProfile);
			this.panel3.Controls.Add(this.profileBox);
			this.panel3.Controls.Add(this.label10);
			this.panel3.Dock = System.Windows.Forms.DockStyle.Top;
			this.panel3.ForeColor = System.Drawing.Color.FromArgb(147, 157, 160);
			this.panel3.Location = new System.Drawing.Point(0, 26);
			this.panel3.Name = "panel3";
			this.panel3.Size = new System.Drawing.Size(287, 103);
			this.panel3.TabIndex = 8;
			this.DeleteProfile.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.DeleteProfile.BackColorMouseOver = System.Drawing.Color.FromArgb(57, 62, 63);
			this.DeleteProfile.Cursor = System.Windows.Forms.Cursors.Hand;
			this.DeleteProfile.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.DeleteProfile.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.DeleteProfile.ForeColorMouseOver = System.Drawing.Color.Empty;
			this.DeleteProfile.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.DeleteProfile.ImageIcon = null;
			this.DeleteProfile.Location = new System.Drawing.Point(192, 75);
			this.DeleteProfile.MenuMode = false;
			this.DeleteProfile.Name = "DeleteProfile";
			this.DeleteProfile.Rounded = false;
			this.DeleteProfile.Size = new System.Drawing.Size(84, 24);
			this.DeleteProfile.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.DeleteProfile.TabIndex = 24;
			this.DeleteProfile.Text = "Delete";
			this.DeleteProfile.Click += new System.EventHandler(DeleteProfile_Click);
			this.AddProfile.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.AddProfile.BackColorMouseOver = System.Drawing.Color.FromArgb(57, 62, 63);
			this.AddProfile.Cursor = System.Windows.Forms.Cursors.Hand;
			this.AddProfile.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.AddProfile.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.AddProfile.ForeColorMouseOver = System.Drawing.Color.Empty;
			this.AddProfile.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.AddProfile.ImageIcon = null;
			this.AddProfile.Location = new System.Drawing.Point(102, 75);
			this.AddProfile.MenuMode = false;
			this.AddProfile.Name = "AddProfile";
			this.AddProfile.Rounded = false;
			this.AddProfile.Size = new System.Drawing.Size(84, 24);
			this.AddProfile.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.AddProfile.TabIndex = 23;
			this.AddProfile.Text = "Create";
			this.AddProfile.Click += new System.EventHandler(AddProfile_Click);
			this.SetProfile.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.SetProfile.BackColorMouseOver = System.Drawing.Color.FromArgb(57, 62, 63);
			this.SetProfile.Cursor = System.Windows.Forms.Cursors.Hand;
			this.SetProfile.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.SetProfile.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.SetProfile.ForeColorMouseOver = System.Drawing.Color.Empty;
			this.SetProfile.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.SetProfile.ImageIcon = null;
			this.SetProfile.Location = new System.Drawing.Point(12, 75);
			this.SetProfile.MenuMode = false;
			this.SetProfile.Name = "SetProfile";
			this.SetProfile.Rounded = false;
			this.SetProfile.Size = new System.Drawing.Size(84, 24);
			this.SetProfile.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.SetProfile.TabIndex = 22;
			this.SetProfile.Text = "Load";
			this.SetProfile.Click += new System.EventHandler(SetProfile_Click);
			this.profileBox.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.profileBox.BackColorMouseOver = System.Drawing.Color.Empty;
			this.profileBox.Cursor = System.Windows.Forms.Cursors.Arrow;
			this.profileBox.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
			this.profileBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.profileBox.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.profileBox.ForeColor = System.Drawing.Color.White;
			this.profileBox.FormattingEnabled = true;
			this.profileBox.ItemHeight = 18;
			this.profileBox.Location = new System.Drawing.Point(12, 35);
			this.profileBox.Name = "profileBox";
			this.profileBox.Size = new System.Drawing.Size(263, 24);
			this.profileBox.TabIndex = 12;
			this.label10.AutoSize = true;
			this.label10.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label10.ForeColor = System.Drawing.Color.FromArgb(222, 222, 222);
			this.label10.Location = new System.Drawing.Point(9, 12);
			this.label10.Name = "label10";
			this.label10.Size = new System.Drawing.Size(118, 16);
			this.label10.TabIndex = 11;
			this.label10.Text = "Current profile name";
			this.Browser.Location = new System.Drawing.Point(0, 325);
			this.Browser.Name = "Browser";
			this.Browser.Size = new System.Drawing.Size(31, 41);
			this.Browser.TabIndex = 19;
			base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 16f);
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			base.ClientSize = new System.Drawing.Size(287, 140);
			base.Controls.Add(this.Browser);
			base.Controls.Add(this.acceptBtn);
			base.Controls.Add(this.panel3);
			base.Controls.Add(this.panel1);
			this.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
			base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
			base.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
			base.Name = "frmProfile";
			base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.Text = "NetMonitor";
			base.Load += new System.EventHandler(FrmManager_Load);
			this.panel1.ResumeLayout(false);
			this.panelClose.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)this.closeBtn).EndInit();
			this.panel3.ResumeLayout(false);
			this.panel3.PerformLayout();
			base.ResumeLayout(false);
		}
	}
}
