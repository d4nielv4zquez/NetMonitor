using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Windows.Forms;
using NetMonitor.Common;
using NetMonitor.Controls;
using NetMonitor.Properties;

namespace NetMonitor
{
	public class frmManager : Form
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

		private DeviceBox Box;

		private string SectionName;

		private int sectionNumber;

		private IContainer components = null;

		private Panel panel1;

		private Button acceptBtn;

		private WebBrowser Browser;

		private NmButton Save;

		private Label label10;

		private Label label8;

		private new Panel Container;

		private PictureBox Avatar;

		private NmCheck DeviceWeb;

		private PictureBox DeleteAvatar;

		public NmTextBox Port;

		private NmTextBox MAC;

		private Label label1;

		private NmTextBox DeviceName;

		private NmTextBox DeviceIp;

		private NmButton SearchPorts;

		private Panel panelClose;

		private PictureBox closeBtn;

		private NmTextBox Interval;

		private Label label2;

		private NmTextBox OpcionalLocation;

		private Label label4;

		private Panel PanelDeviceIp;

		private Panel PanelInterval;

		private NmCheck CircularAvatar;

		private Label label5;

		private Label label6;

		private static readonly string[] OpenModes = { "", "web", "smb", "rdp", "winbox", "app", "none" };

		private static readonly string[] OpenTexts = { "Predeterminado del tipo", "Navegador web", "Explorador (SMB)", "Escritorio remoto (RDP)", "Winbox (MikroTik)", "Mi programa", "No hacer nada" };

		private ComboBox OpenWith;

		// Qué hace el doble clic en este equipo. Por defecto depende de su tipo (Configuración > Dispositivos).
		private void BuildOpenWith(string current)
		{
			// Si el formulario ya se escaló al construirse, estos controles se colocan con el mismo factor.
			float k = Math.Max(1f, ClientSize.Height / 334f);
			Func<int, int> sc = v => (int)Math.Round(v * k);
			Label caption = new Label { Text = "Doble clic abre", AutoSize = true, Font = label4.Font, ForeColor = label4.ForeColor, Location = new Point(label4.Left, sc(209)) };
			OpenWith = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(50, 61, 75), ForeColor = Color.WhiteSmoke, Font = new Font("Segoe UI", 8.5f), Location = new Point(OpcionalLocation.Left, sc(205)), Size = new Size(OpcionalLocation.Width, sc(24)) };
			OpenWith.Items.AddRange(OpenTexts);
			OpenWith.SelectedIndex = Math.Max(0, Array.IndexOf(OpenModes, current ?? ""));
			Container.Controls.Add(caption);
			Container.Controls.Add(OpenWith);
			new ToolTip { AutoPopDelay = 12000 }.SetToolTip(OpcionalLocation, "Doble clic para elegir un programa (por ejemplo winbox.exe).\nPuede añadir argumentos: \"C:\\ruta\\winbox.exe\" {ip}");
		}

		private string OpenModeValue()
		{
			return OpenWith == null || OpenWith.SelectedIndex < 0 ? "" : OpenModes[OpenWith.SelectedIndex];
		}

		public frmManager(DeviceBox tool = null)
		{
			InitializeComponent();
			BuildOpenWith(tool == null ? "" : tool.OpenMode);
			Control.CheckForIllegalCrossThreadCalls = false;
			if (tool != null)
			{
				Box = tool;
				if (Box.isWeb && string.IsNullOrEmpty(Box.Port))
				{
					Box.Port = "80";
				}
				DeviceName.Text = Box.BoxName;
				DeviceIp.Text = Box.IpName;
				DeviceWeb.Checked = Box.isWeb;
				Avatar.Image = Box.Avatar.Image;
				SectionName = Box.Name;
				MAC.Text = Box.MAC;
				Port.Visible = DeviceWeb.Checked;
				Port.Text = Box.Port;
				Interval.Text = Box.Interval.ToString();
				OpcionalLocation.Text = Box.OpcionalLocation;
				CircularAvatar.Checked = Box.CircularAvatar;
			}
			if (tool == null)
			{
				SectionName = (DeviceManager.GetDeviceCount() + 1).ToString();
			}
			Check(DeviceWeb.Checked);
		}

		public frmManager(Host host)
		{
			InitializeComponent();
			BuildOpenWith("");
			Control.CheckForIllegalCrossThreadCalls = false;
			SectionName = (DeviceManager.GetDeviceCount() + 1).ToString();
			if (host != null)
			{
				DeviceName.Text = host.HostName;
				DeviceIp.Text = host.IP;
				MAC.Text = host.MAC;
				Interval.Text = host.Interval.ToString();
				if (int.TryParse(host.Port, out var result) && result != 0)
				{
					Port.Text = host.Port;
					DeviceWeb.Checked = true;
					Port.Visible = true;
				}
			}
			else
			{
				Close();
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

		private void panelClose_MouseMove(object sender, MouseEventArgs e)
		{
			panelClose.BackColor = Color.FromArgb(53, 64, 78);
		}

		private void panelClose_MouseLeave(object sender, EventArgs e)
		{
			panelClose.BackColor = Color.FromArgb(43, 54, 68);
		}

		private void Save_Click(object sender, EventArgs e)
		{
			if (!modCommon.IsValidIp(DeviceIp.Text))
			{
				modCommon.Show("El número IP no es válido... por favor verifíquelo");
				return;
			}
			if (Interval.Text == "0")
			{
				modCommon.Show("El intervalo debe ser al menos cada 1 segundo");
				return;
			}
			if (Interval.Text.Length == 0)
			{
				modCommon.Show("Introduzca el intervalo de monitoreo");
				return;
			}
			if (DeviceName.Text.Length == 0)
			{
				modCommon.Show("Introduzca el nombre para identificar el equipo");
				return;
			}
			if (Box != null)
			{
				if (Box.Device == null)
				{
					Box.Device = new Device();
				}
				Box.BoxName = DeviceName.Text;
				Box.Device.Name = DeviceName.Text;
				Box.IpName = DeviceIp.Text;
				Box.Device.Ip = DeviceIp.Text;
				Box.isWeb = DeviceWeb.Checked;
				Box.SetAvatar(Avatar.Image);
				if (int.TryParse(Interval.Text, out var result))
				{
					Box.Interval = result;
					Box.Device.Interval = result;
				}
				else
				{
					Box.Interval = 1;
					Box.Device.Interval = 1;
				}
				Box.Port = Port.Text;
				if (int.TryParse(Port.Text, out var result2))
				{
					Box.Device.Port = result2;
				}
				Box.OpcionalLocation = OpcionalLocation.Text;
				Box.Device.OpcionalLocation = OpcionalLocation.Text;
				Box.OpenMode = OpenModeValue();
				Box.Device.Abrir = OpenModeValue();
				frmMain.frm.UpdateAndSave();
			}
			else
			{
				Device device = new Device();
				device.Name = DeviceName.Text;
				device.Ip = DeviceIp.Text;
				device.TCP = DeviceWeb.Checked;
				if (int.TryParse(Interval.Text, out var result3))
				{
					device.Interval = result3;
				}
				else
				{
					device.Interval = 1;
				}
				if (int.TryParse(Port.Text, out var result4))
				{
					device.Port = result4;
				}
				else
				{
					device.Port = 0;
				}
				device.OpcionalLocation = OpcionalLocation.Text;
				device.Abrir = OpenModeValue();
				device.Orden = frmMain.frm.NextOrder();
				device.Mac = DeviceTracker.Normalize(MAC.Text);
				frmMain.frm.AddBox(device);
				frmMain.frm.UpdateAndSave();
			}
			frmMain.frm.SaveDevices();
			Close();
		}

		private void DeviceWeb_Click(object sender, EventArgs e)
		{
		}

		private void Check(bool _checked)
		{
			Port.Visible = DeviceWeb.Checked;
		}

		// Carpeta de fotos junto al programa. Se crea aquí por si aún no existe (instalación nueva).
		private static string ImagesDirectory()
		{
			string dir = Path.Combine(modCommon.CurrentDirectory, "Data", "Images");
			Directory.CreateDirectory(dir);
			return dir;
		}

		private void Avatar_Click(object sender, EventArgs e)
		{
			bool hidden = false;
			try
			{
				// Antes se creaba una carpeta "Devices" relativa al directorio de trabajo: fallaba si ese
				// directorio no era escribible (Archivos de programa, inicio con Windows...). Ya no se usa.
				string dir = ImagesDirectory();
				string selected;
				using (OpenFileDialog openFileDialog = new OpenFileDialog())
				{
					openFileDialog.FileName = string.Empty;
					openFileDialog.Filter = "Imágenes|*.jpg;*.jpeg;*.bmp;*.png;*.gif;*.ico|Todos los archivos|*.*";
					openFileDialog.Title = "Seleccionar foto";
					openFileDialog.RestoreDirectory = true;
					if (openFileDialog.ShowDialog(this) != DialogResult.OK) return;
					selected = openFileDialog.FileName;
				}
				string filename = Path.Combine(dir, frmMain.CurrentSection + "_" + SectionName + ".png");
				base.Visible = false;
				base.WindowState = FormWindowState.Minimized;
				hidden = true;
				ImageType imageType = DeviceManager.GetImageType(selected);
				if (imageType == ImageType.ICO)
				{
					Bitmap bitmap = null;
					try
					{
						bitmap = new Icon(selected, 256, 256).ToBitmap();
					}
					catch (Exception)
					{
						using (Icon icon = new Icon(selected)) bitmap = icon.ToBitmap();
					}
					bitmap = ImageHelper.CreateResizedBitmap(bitmap, 1000, 1000, ImageFormat.Png);
					bitmap.Save(filename, ImageFormat.Png);
					LoadImage();
				}
				else
				{
					Image image = modCommon.ImageFromFile(selected);
					if (image == null)
					{
						modCommon.Show("No se pudo abrir esa imagen. Pruebe con un archivo PNG o JPG.");
					}
					else if (image.Width < 250)
					{
						Bitmap bitmap2 = ImageHelper.CreateResizedBitmap((Bitmap)image, 1000, 1000, ImageFormat.Png);
						bitmap2.Save(filename, ImageFormat.Png);
						LoadImage();
					}
					else
					{
						using (frmCropEditor frmCropEditor2 = new frmCropEditor(selected, SectionName))
						{
							frmCropEditor2.ShowDialog();
						}
						LoadImage();
					}
				}
			}
			catch (Exception ex)
			{
				ErrorLog.Write("Cambiar foto del dispositivo", ex);
				modCommon.Show("No se pudo cambiar la foto: " + ex.Message);
			}
			finally
			{
				if (hidden && !IsDisposed)
				{
					base.Visible = true;
					base.WindowState = FormWindowState.Normal;
					Activate();
				}
			}
		}

		private void LoadImage()
		{
			Image loaded = modCommon.ImageFromFile(Path.Combine(modCommon.CurrentDirectory, "Data", "Images", frmMain.CurrentSection + "_" + SectionName + ".png"));
			if (loaded == null) return;
			Avatar.Image = loaded;
			if (Box != null)
			{
				Box.SetAvatar(Avatar.Image, Custom: true);
			}
		}

		private void FrmManager_Load(object sender, EventArgs e)
		{
			DeleteAvatar.Parent = Avatar;
		}

		private void DeleteAvatar_Click(object sender, EventArgs e)
		{
			Avatar.Image = modCommon.ImageFromFile(modCommon.CurrentDirectory + "/Data/Images/" + frmMain.CurrentSection + "_" + SectionName + ".png");
			if (Box != null && File.Exists(modCommon.CurrentDirectory + "/Data/Images/" + frmMain.CurrentSection + "_" + Box.Name + ".png"))
			{
				try
				{
					File.Delete(modCommon.CurrentDirectory + "/Data/Images/" + frmMain.CurrentSection + "_" + Box.Name + ".png");
				}
				catch
				{
				}
				Box.CustomAvatar = false;
				if (Box.Status == ConnectionStatus.Online)
				{
					Avatar.Image = Resources.OnlinePC;
					Box.SetAvatar(Resources.OnlinePC);
				}
				else
				{
					Avatar.Image = Resources.OfflinePC;
					Box.SetAvatar(Resources.OfflinePC);
				}
			}
		}

		private void MAC_KeyDown(object sender, KeyEventArgs e)
		{
			e.SuppressKeyPress = true;
		}

		private void SearchPorts_Click(object sender, EventArgs e)
		{
			new frmPortScan(DeviceIp.Text).ShowDialog();
		}

		private void Label3_Click(object sender, EventArgs e)
		{
			if (Environment.UserName == "Hackerprod")
			{
				DeviceName.Text = "Hackerprod";
				DeviceIp.Text = "10.31.0.2";
				DeviceWeb.Checked = false;
			}
		}

		private void DeviceIp_TextChanged(object sender, EventArgs e)
		{
			if (modCommon.IsValidIp(DeviceIp.Text))
			{
				PanelDeviceIp.BackColor = DeviceIp.BackColor;
			}
			else
			{
				PanelDeviceIp.BackColor = Color.Red;
			}
			try
			{
				IPAddress iPAddress = IPAddress.Parse(DeviceIp.Text);
			}
			catch (Exception)
			{
				PanelDeviceIp.BackColor = Color.Red;
			}
		}

		private void Interval_TextChanged(object sender, EventArgs e)
		{
			string text = Interval.Text;
			Interval.Text = string.Join("", text.ToCharArray().Where(char.IsDigit));
			if (Interval.Text == "0")
			{
				PanelInterval.BackColor = Color.Red;
			}
			else
			{
				PanelInterval.BackColor = Interval.BackColor;
			}
		}

		private void OpcionalLocation_DoubleClick(object sender, EventArgs e)
		{
			OpenFileDialog openFileDialog = new OpenFileDialog();
			openFileDialog.FileName = string.Empty;
			openFileDialog.Filter = "All Files|*.*";
			openFileDialog.Title = "Select File";
			openFileDialog.RestoreDirectory = true;
			DialogResult dialogResult = openFileDialog.ShowDialog();
			base.Visible = false;
			base.WindowState = FormWindowState.Minimized;
			if (dialogResult == DialogResult.OK)
			{
				OpcionalLocation.Text = openFileDialog.FileName;
			}
			base.Visible = true;
			base.WindowState = FormWindowState.Normal;
			Activate();
		}

		private void CircularAvatar_Click(object sender, EventArgs e)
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

		private void CircularAvatar_CheckedChanged(object sender, bool e)
		{
			Box.CircularAvatar = e;
			if (Box.CustomAvatar)
			{
				if (e)
				{
					Avatar.Image = modCommon.CropToCircle(Box.BoxImage);
				}
				else
				{
					Avatar.Image = Box.BoxImage;
				}
			}
		}

		private void DeviceWeb_Click(object sender, MouseEventArgs e)
		{
			Check(DeviceWeb.Checked);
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
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NetMonitor.frmManager));
			this.panel1 = new System.Windows.Forms.Panel();
			this.panelClose = new System.Windows.Forms.Panel();
			this.closeBtn = new System.Windows.Forms.PictureBox();
			this.acceptBtn = new System.Windows.Forms.Button();
			this.label10 = new System.Windows.Forms.Label();
			this.label8 = new System.Windows.Forms.Label();
			this.Container = new System.Windows.Forms.Panel();
			this.label6 = new System.Windows.Forms.Label();
			this.label5 = new System.Windows.Forms.Label();
			this.CircularAvatar = new NetMonitor.Controls.NmCheck();
			this.PanelInterval = new System.Windows.Forms.Panel();
			this.Interval = new NetMonitor.Controls.NmTextBox();
			this.PanelDeviceIp = new System.Windows.Forms.Panel();
			this.DeviceIp = new NetMonitor.Controls.NmTextBox();
			this.Save = new NetMonitor.Controls.NmButton();
			this.OpcionalLocation = new NetMonitor.Controls.NmTextBox();
			this.label4 = new System.Windows.Forms.Label();
			this.label2 = new System.Windows.Forms.Label();
			this.SearchPorts = new NetMonitor.Controls.NmButton();
			this.DeviceName = new NetMonitor.Controls.NmTextBox();
			this.MAC = new NetMonitor.Controls.NmTextBox();
			this.label1 = new System.Windows.Forms.Label();
			this.Port = new NetMonitor.Controls.NmTextBox();
			this.DeleteAvatar = new System.Windows.Forms.PictureBox();
			this.DeviceWeb = new NetMonitor.Controls.NmCheck();
			this.Avatar = new System.Windows.Forms.PictureBox();
			this.Browser = new System.Windows.Forms.WebBrowser();
			this.panel1.SuspendLayout();
			this.panelClose.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.closeBtn).BeginInit();
			this.Container.SuspendLayout();
			this.PanelInterval.SuspendLayout();
			this.PanelDeviceIp.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.DeleteAvatar).BeginInit();
			((System.ComponentModel.ISupportInitialize)this.Avatar).BeginInit();
			base.SuspendLayout();
			this.panel1.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panel1.Controls.Add(this.panelClose);
			this.panel1.Dock = System.Windows.Forms.DockStyle.Top;
			this.panel1.ForeColor = System.Drawing.Color.White;
			this.panel1.Location = new System.Drawing.Point(0, 0);
			this.panel1.Name = "panel1";
			this.panel1.Size = new System.Drawing.Size(470, 26);
			this.panel1.TabIndex = 5;
			this.panel1.MouseDown += new System.Windows.Forms.MouseEventHandler(Event_MouseDown);
			this.panel1.MouseMove += new System.Windows.Forms.MouseEventHandler(Event_MouseMove);
			this.panel1.MouseUp += new System.Windows.Forms.MouseEventHandler(Event_MouseUp);
			this.panelClose.BackColor = System.Drawing.Color.FromArgb(43, 54, 68);
			this.panelClose.Controls.Add(this.closeBtn);
			this.panelClose.Dock = System.Windows.Forms.DockStyle.Right;
			this.panelClose.Location = new System.Drawing.Point(434, 0);
			this.panelClose.Name = "panelClose";
			this.panelClose.Size = new System.Drawing.Size(36, 26);
			this.panelClose.TabIndex = 9;
			this.panelClose.Click += new System.EventHandler(cancelBtn_Click);
			this.panelClose.MouseLeave += new System.EventHandler(panelClose_MouseLeave);
			this.panelClose.MouseMove += new System.Windows.Forms.MouseEventHandler(panelClose_MouseMove);
			this.closeBtn.Image = NetMonitor.Properties.Resources.close;
			this.closeBtn.Location = new System.Drawing.Point(10, 5);
			this.closeBtn.Name = "closeBtn";
			this.closeBtn.Size = new System.Drawing.Size(16, 16);
			this.closeBtn.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.closeBtn.TabIndex = 4;
			this.closeBtn.TabStop = false;
			this.closeBtn.Click += new System.EventHandler(cancelBtn_Click);
			this.closeBtn.MouseLeave += new System.EventHandler(panelClose_MouseLeave);
			this.closeBtn.MouseMove += new System.Windows.Forms.MouseEventHandler(panelClose_MouseMove);
			this.acceptBtn.DialogResult = System.Windows.Forms.DialogResult.OK;
			this.acceptBtn.Location = new System.Drawing.Point(485, 375);
			this.acceptBtn.Name = "acceptBtn";
			this.acceptBtn.Size = new System.Drawing.Size(75, 23);
			this.acceptBtn.TabIndex = 16;
			this.acceptBtn.Text = "button1";
			this.acceptBtn.UseVisualStyleBackColor = true;
			this.label10.AutoSize = true;
			this.label10.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label10.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.label10.Location = new System.Drawing.Point(181, 18);
			this.label10.Name = "label10";
			this.label10.Size = new System.Drawing.Size(87, 16);
			this.label10.TabIndex = 10;
			this.label10.Text = "Nombre del equipo";
			this.label8.AutoSize = true;
			this.label8.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label8.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.label8.Location = new System.Drawing.Point(181, 56);
			this.label8.Name = "label8";
			this.label8.Size = new System.Drawing.Size(68, 16);
			this.label8.TabIndex = 12;
			this.label8.Text = "Dirección IP";
			this.Container.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.Container.Controls.Add(this.label6);
			this.Container.Controls.Add(this.label5);
			this.Container.Controls.Add(this.CircularAvatar);
			this.Container.Controls.Add(this.PanelInterval);
			this.Container.Controls.Add(this.PanelDeviceIp);
			this.Container.Controls.Add(this.Save);
			this.Container.Controls.Add(this.OpcionalLocation);
			this.Container.Controls.Add(this.label4);
			this.Container.Controls.Add(this.label2);
			this.Container.Controls.Add(this.SearchPorts);
			this.Container.Controls.Add(this.DeviceName);
			this.Container.Controls.Add(this.MAC);
			this.Container.Controls.Add(this.label1);
			this.Container.Controls.Add(this.Port);
			this.Container.Controls.Add(this.DeleteAvatar);
			this.Container.Controls.Add(this.DeviceWeb);
			this.Container.Controls.Add(this.Avatar);
			this.Container.Controls.Add(this.label8);
			this.Container.Controls.Add(this.label10);
			this.Container.Dock = System.Windows.Forms.DockStyle.Top;
			this.Container.ForeColor = System.Drawing.Color.FromArgb(147, 157, 160);
			this.Container.Location = new System.Drawing.Point(0, 26);
			this.Container.Name = "Container";
			this.Container.Size = new System.Drawing.Size(470, 296);
			this.Container.TabIndex = 8;
			this.label6.AutoSize = true;
			this.label6.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label6.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.label6.Location = new System.Drawing.Point(12, 195);
			this.label6.Name = "label6";
			this.label6.Size = new System.Drawing.Size(71, 16);
			this.label6.TabIndex = 268;
			this.label6.Text = "Ping a un puerto";
			this.label5.AutoSize = true;
			this.label5.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label5.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.label5.Location = new System.Drawing.Point(12, 168);
			this.label5.Name = "label5";
			this.label5.Size = new System.Drawing.Size(91, 16);
			this.label5.TabIndex = 267;
			this.label5.Text = "Imagen circular";
			this.CircularAvatar.BackColor = System.Drawing.Color.Transparent;
			this.CircularAvatar.Checked = false;
			this.CircularAvatar.Cursor = System.Windows.Forms.Cursors.Hand;
			this.CircularAvatar.Font = new System.Drawing.Font("Segoe UI", 10f);
			this.CircularAvatar.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.CircularAvatar.Location = new System.Drawing.Point(123, 166);
			this.CircularAvatar.Name = "CircularAvatar";
			this.CircularAvatar.Size = new System.Drawing.Size(39, 22);
			this.CircularAvatar.TabIndex = 266;
			this.CircularAvatar.CheckedChanged += new System.EventHandler<bool>(CircularAvatar_CheckedChanged);
			this.PanelInterval.Controls.Add(this.Interval);
			this.PanelInterval.Location = new System.Drawing.Point(297, 128);
			this.PanelInterval.Name = "PanelInterval";
			this.PanelInterval.Padding = new System.Windows.Forms.Padding(0, 0, 0, 1);
			this.PanelInterval.Size = new System.Drawing.Size(153, 27);
			this.PanelInterval.TabIndex = 265;
			this.Interval.ActivatedBackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.Interval.BorderColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.Interval.Color = System.Drawing.Color.FromArgb(50, 61, 75);
			this.Interval.Dock = System.Windows.Forms.DockStyle.Fill;
			this.Interval.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.Interval.IsPassword = false;
			this.Interval.Location = new System.Drawing.Point(0, 0);
			this.Interval.Logo = null;
			this.Interval.LogoCursor = System.Windows.Forms.Cursors.Default;
			this.Interval.Name = "Interval";
			this.Interval.OnlyNumbers = false;
			this.Interval.ShowLogo = false;
			this.Interval.Size = new System.Drawing.Size(153, 26);
			this.Interval.TabIndex = 261;
			this.Interval.TopSeparator = 2;
			this.Interval.TextChanged += new System.EventHandler(Interval_TextChanged);
			this.PanelDeviceIp.Controls.Add(this.DeviceIp);
			this.PanelDeviceIp.Location = new System.Drawing.Point(297, 53);
			this.PanelDeviceIp.Name = "PanelDeviceIp";
			this.PanelDeviceIp.Padding = new System.Windows.Forms.Padding(0, 0, 0, 1);
			this.PanelDeviceIp.Size = new System.Drawing.Size(153, 27);
			this.PanelDeviceIp.TabIndex = 264;
			this.DeviceIp.ActivatedBackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.DeviceIp.BorderColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.DeviceIp.Color = System.Drawing.Color.FromArgb(50, 61, 75);
			this.DeviceIp.Dock = System.Windows.Forms.DockStyle.Fill;
			this.DeviceIp.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.DeviceIp.IsPassword = false;
			this.DeviceIp.Location = new System.Drawing.Point(0, 0);
			this.DeviceIp.Logo = null;
			this.DeviceIp.LogoCursor = System.Windows.Forms.Cursors.Default;
			this.DeviceIp.Name = "DeviceIp";
			this.DeviceIp.OnlyNumbers = false;
			this.DeviceIp.ShowLogo = false;
			this.DeviceIp.Size = new System.Drawing.Size(153, 26);
			this.DeviceIp.TabIndex = 259;
			this.DeviceIp.TopSeparator = 2;
			this.DeviceIp.TextChanged += new System.EventHandler(DeviceIp_TextChanged);
			this.Save.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.Save.BackColorMouseOver = System.Drawing.Color.FromArgb(57, 62, 63);
			this.Save.Cursor = System.Windows.Forms.Cursors.Hand;
			this.Save.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.Save.ForeColor = System.Drawing.Color.White;
			this.Save.ForeColorMouseOver = System.Drawing.Color.Empty;
			this.Save.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.Save.ImageIcon = null;
			this.Save.Location = new System.Drawing.Point(338, 256);
			this.Save.MenuMode = false;
			this.Save.Name = "Save";
			this.Save.Rounded = false;
			this.Save.Size = new System.Drawing.Size(112, 29);
			this.Save.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.Save.TabIndex = 21;
			this.Save.Text = "Guardar";
			this.Save.Click += new System.EventHandler(Save_Click);
			this.OpcionalLocation.ActivatedBackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.OpcionalLocation.BorderColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.OpcionalLocation.Color = System.Drawing.Color.FromArgb(50, 61, 75);
			this.OpcionalLocation.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.OpcionalLocation.IsPassword = false;
			this.OpcionalLocation.Location = new System.Drawing.Point(297, 166);
			this.OpcionalLocation.Logo = null;
			this.OpcionalLocation.LogoCursor = System.Windows.Forms.Cursors.Default;
			this.OpcionalLocation.Name = "OpcionalLocation";
			this.OpcionalLocation.OnlyNumbers = false;
			this.OpcionalLocation.ShowLogo = false;
			this.OpcionalLocation.Size = new System.Drawing.Size(153, 26);
			this.OpcionalLocation.TabIndex = 263;
			this.OpcionalLocation.TopSeparator = 2;
			this.OpcionalLocation.DoubleClick += new System.EventHandler(OpcionalLocation_DoubleClick);
			this.label4.AutoSize = true;
			this.label4.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label4.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.label4.Location = new System.Drawing.Point(181, 169);
			this.label4.Name = "label4";
			this.label4.Size = new System.Drawing.Size(67, 16);
			this.label4.TabIndex = 262;
			this.label4.Text = "Ejecutar archivo";
			this.label2.AutoSize = true;
			this.label2.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label2.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.label2.Location = new System.Drawing.Point(181, 131);
			this.label2.Name = "label2";
			this.label2.Size = new System.Drawing.Size(47, 16);
			this.label2.TabIndex = 260;
			this.label2.Text = "Intervalo";
			this.SearchPorts.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.SearchPorts.BackColorMouseOver = System.Drawing.Color.FromArgb(57, 62, 63);
			this.SearchPorts.Cursor = System.Windows.Forms.Cursors.Hand;
			this.SearchPorts.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.SearchPorts.ForeColor = System.Drawing.Color.White;
			this.SearchPorts.ForeColorMouseOver = System.Drawing.Color.Empty;
			this.SearchPorts.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.SearchPorts.ImageIcon = null;
			this.SearchPorts.Location = new System.Drawing.Point(12, 256);
			this.SearchPorts.MenuMode = false;
			this.SearchPorts.Name = "SearchPorts";
			this.SearchPorts.Rounded = false;
			this.SearchPorts.Size = new System.Drawing.Size(148, 29);
			this.SearchPorts.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.SearchPorts.TabIndex = 254;
			this.SearchPorts.Text = "Buscar puertos";
			this.SearchPorts.Click += new System.EventHandler(SearchPorts_Click);
			this.DeviceName.ActivatedBackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.DeviceName.BorderColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.DeviceName.Color = System.Drawing.Color.FromArgb(50, 61, 75);
			this.DeviceName.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.DeviceName.IsPassword = false;
			this.DeviceName.Location = new System.Drawing.Point(297, 15);
			this.DeviceName.Logo = null;
			this.DeviceName.LogoCursor = System.Windows.Forms.Cursors.Default;
			this.DeviceName.Name = "DeviceName";
			this.DeviceName.OnlyNumbers = false;
			this.DeviceName.ShowLogo = false;
			this.DeviceName.Size = new System.Drawing.Size(153, 26);
			this.DeviceName.TabIndex = 258;
			this.DeviceName.TopSeparator = 2;
			this.MAC.ActivatedBackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.MAC.BorderColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.MAC.Color = System.Drawing.Color.FromArgb(50, 61, 75);
			this.MAC.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.MAC.IsPassword = false;
			this.MAC.Location = new System.Drawing.Point(297, 91);
			this.MAC.Logo = null;
			this.MAC.LogoCursor = System.Windows.Forms.Cursors.Default;
			this.MAC.Name = "MAC";
			this.MAC.OnlyNumbers = false;
			this.MAC.ShowLogo = false;
			this.MAC.Size = new System.Drawing.Size(153, 26);
			this.MAC.TabIndex = 257;
			this.MAC.TopSeparator = 2;
			this.MAC.KeyDown += new System.Windows.Forms.KeyEventHandler(MAC_KeyDown);
			this.label1.AutoSize = true;
			this.label1.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.label1.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.label1.Location = new System.Drawing.Point(181, 94);
			this.label1.Name = "label1";
			this.label1.Size = new System.Drawing.Size(80, 16);
			this.label1.TabIndex = 256;
			this.label1.Text = "Dirección MAC";
			this.Port.ActivatedBackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.Port.BorderColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.Port.Color = System.Drawing.Color.FromArgb(50, 61, 75);
			this.Port.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.Port.IsPassword = false;
			this.Port.Location = new System.Drawing.Point(12, 222);
			this.Port.Logo = null;
			this.Port.LogoCursor = System.Windows.Forms.Cursors.Default;
			this.Port.Name = "Port";
			this.Port.OnlyNumbers = false;
			this.Port.ShowLogo = false;
			this.Port.Size = new System.Drawing.Size(148, 26);
			this.Port.TabIndex = 24;
			this.Port.TopSeparator = 2;
			this.Port.Visible = false;
			this.DeleteAvatar.BackColor = System.Drawing.Color.Transparent;
			this.DeleteAvatar.Image = NetMonitor.Properties.Resources._1__154_;
			this.DeleteAvatar.Location = new System.Drawing.Point(105, 105);
			this.DeleteAvatar.Name = "DeleteAvatar";
			this.DeleteAvatar.Size = new System.Drawing.Size(26, 28);
			this.DeleteAvatar.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.DeleteAvatar.TabIndex = 253;
			this.DeleteAvatar.TabStop = false;
			this.DeleteAvatar.Click += new System.EventHandler(DeleteAvatar_Click);
			this.DeviceWeb.BackColor = System.Drawing.Color.Transparent;
			this.DeviceWeb.Checked = false;
			this.DeviceWeb.Cursor = System.Windows.Forms.Cursors.Hand;
			this.DeviceWeb.Font = new System.Drawing.Font("Segoe UI", 10f);
			this.DeviceWeb.ForeColor = System.Drawing.Color.WhiteSmoke;
			this.DeviceWeb.Location = new System.Drawing.Point(123, 194);
			this.DeviceWeb.Name = "DeviceWeb";
			this.DeviceWeb.Size = new System.Drawing.Size(37, 22);
			this.DeviceWeb.TabIndex = 252;
			this.DeviceWeb.MouseClick += new System.Windows.Forms.MouseEventHandler(DeviceWeb_Click);
			this.Avatar.Image = NetMonitor.Properties.Resources.NeutralPC;
			this.Avatar.Location = new System.Drawing.Point(29, 14);
			this.Avatar.Name = "Avatar";
			this.Avatar.Size = new System.Drawing.Size(133, 133);
			this.Avatar.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.Avatar.TabIndex = 29;
			this.Avatar.TabStop = false;
			this.Avatar.Click += new System.EventHandler(Avatar_Click);
			this.Browser.Location = new System.Drawing.Point(0, 348);
			this.Browser.Name = "Browser";
			this.Browser.Size = new System.Drawing.Size(31, 41);
			this.Browser.TabIndex = 19;
			base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 16f);
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			base.ClientSize = new System.Drawing.Size(470, 334);
			base.Controls.Add(this.Browser);
			base.Controls.Add(this.acceptBtn);
			base.Controls.Add(this.Container);
			base.Controls.Add(this.panel1);
			this.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
			base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
			base.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
			base.Name = "frmManager";
			base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.Text = "NetMonitor";
			base.Load += new System.EventHandler(FrmManager_Load);
			this.panel1.ResumeLayout(false);
			this.panelClose.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)this.closeBtn).EndInit();
			this.Container.ResumeLayout(false);
			this.Container.PerformLayout();
			this.PanelInterval.ResumeLayout(false);
			this.PanelDeviceIp.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)this.DeleteAvatar).EndInit();
			((System.ComponentModel.ISupportInitialize)this.Avatar).EndInit();
			base.ResumeLayout(false);
		}
	}
}
