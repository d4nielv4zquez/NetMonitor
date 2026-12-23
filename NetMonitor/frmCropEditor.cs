using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.VisualBasic.CompilerServices;
using NetMonitor.Common;
using NetMonitor.Controls;
using NetMonitor.Properties;

namespace NetMonitor
{
	[ComVisible(true)]
	public class frmCropEditor : Form
	{
		private bool mouseDown;

		private Point lastLocation;

		private readonly Dictionary<string, string> UsersAndIds = new Dictionary<string, string>();

		public static frmCropEditor frm;

		private Rectangle rScreen;

		private Bitmap bitmap;

		public new Button DialogResult;

		private int r_l = 0;

		private IContainer components = null;

		private Panel panelTop;

		private Button acceptBtn;

		private WebBrowser Browser;

		private Panel panelBody;

		private PictureBox Logo;

		private Label label6;

		private Panel panelLogo;

		private Panel CloseBox;

		private PictureBox ClosePic;

		private ImageCropControl ImageCrop;

		private NmButton btn_Apply;

		private NmCheck ShowLine;

		private Label _showlines;

		private NmCheck Redondear;

		private Label _circled;

		private NmButton Rotate_L;

		private Panel panel16;

		private Panel panel2;

		private Panel panel3;

		private Label l_Preview;

		private Panel panel1;

		private PictureBox p_Preview;

		public byte[] ImageBytes { get; set; }

		public float AspectRatio { get; set; }

		private string SectionName { get; set; }

		public frmCropEditor(string filepatch, string sectionName)
		{
			InitializeComponent();
			frm = this;
			Control.CheckForIllegalCrossThreadCalls = false;
			LoadLanguage();
			DialogResult = new Button();
			base.Controls.Add(DialogResult);
			DialogResult.DialogResult = System.Windows.Forms.DialogResult.OK;
			bitmap = (Bitmap)modCommon.ImageFromFile(filepatch);
			SectionName = sectionName;
			ImageCrop.Bitmap = bitmap;
			Rectangle rectangle = new Rectangle(Point.Empty, bitmap.Size);
			rectangle = EnforceAspectRatio(rectangle, 10f);
			ImageCrop.CropRectangle = rectangle;
			AspectRatio = 1f;
			ImageCrop.AspectRatio = AspectRatio;
			rScreen = Screen.GetWorkingArea(Screen.PrimaryScreen.Bounds);
			ChangeWindowTop();
		}

		private void LoadLanguage()
		{
			CenterLabel(l_Preview);
		}

		public static void CenterLabel(Label label)
		{
			Control control = label.Parent;
			int num = control.Width / 2;
			int num2 = Convert.ToInt32(modCommon.GetTextSize(label.Text.ToString(), label.Font).Width) / 2;
			int x = num - num2;
			int y = label.Location.Y;
			label.Location = new Point(x, y);
		}

		public void ChangeWindowTop()
		{
			checked
			{
				try
				{
					SetWindowPos(base.Handle, -1, rScreen.Width - base.Width, rScreen.Height - base.Height, base.Width, base.Height, 16u);
				}
				catch (Exception projectError)
				{
					ProjectData.SetProjectError(projectError);
					ProjectData.ClearProjectError();
				}
			}
		}

		[DllImport("user32.dll")]
		protected static extern bool ShowWindow(IntPtr hWnd, int flags);

		[DllImport("user32.dll")]
		protected static extern bool SetWindowPos(IntPtr hWnd, int hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

		private void FrmMain_Shown(object sender, EventArgs e)
		{
		}

		private void frmMain_Load(object sender, EventArgs e)
		{
		}

		private void Event_MouseMove(object sender, MouseEventArgs e)
		{
			if (mouseDown)
			{
				base.Location = new Point(base.Location.X - lastLocation.X + e.X, base.Location.Y - lastLocation.Y + e.Y);
				Update();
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
		}

		private void Logo_Click(object sender, EventArgs e)
		{
		}

		private void FrmProfileEdit_Deactivate(object sender, EventArgs e)
		{
		}

		private void PanelBody_Click(object sender, EventArgs e)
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

		private void Control_MouseMove(object sender, MouseEventArgs e)
		{
			try
			{
				Control control = (Control)sender;
				if (control is PictureBox)
				{
					Control control2 = control.Parent;
					control2.BackColor = Color.FromArgb(50, 61, 75);
				}
				if (control is Panel)
				{
					control.BackColor = Color.FromArgb(50, 61, 75);
				}
			}
			catch
			{
			}
		}

		private void Control_MouseLeave(object sender, EventArgs e)
		{
			CloseBox.BackColor = Color.FromArgb(43, 54, 68);
		}

		private void CloseBox_MouseClick(object sender, MouseEventArgs e)
		{
			Close();
		}

		private void ImageCrop_AspectRatioChanged(object sender, EventArgs e)
		{
		}

		private void ImageCrop_CropRectangleChanged(object sender, EventArgs e)
		{
			UpdatePreview();
		}

		protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
		{
			if (((uint)(keyData - 65573) <= 3u || (uint)(keyData - 131109) <= 3u) && ImageCrop.ProcessCommandKey(ref msg, keyData))
			{
				ImageCrop.Select();
				return true;
			}
			return base.ProcessCmdKey(ref msg, keyData);
		}

		private void UpdatePreview()
		{
			Image image = ImageCrop.PreviewBitmap();
			if (Redondear.Checked)
			{
				panel1.BackColor = BackColor;
				p_Preview.Image = CropToCircle(image);
			}
			else
			{
				panel1.BackColor = Color.FromArgb(45, 56, 70);
				p_Preview.Image = image;
			}
		}

		private void ShowLine_MouseClick(object sender, MouseEventArgs e)
		{
			ImageCrop.GridLines = ShowLine.Checked;
		}

		private void Btn_Apply_Click(object sender, EventArgs e)
		{
			if (!Directory.Exists(modCommon.CurrentDirectory + "/Data/Images/"))
			{
				Directory.CreateDirectory(modCommon.CurrentDirectory + "/Data/Images/");
			}
			Image image = ImageCrop.PreviewBitmap();
			Bitmap image2 = ImageHelper.ImageResizer.ResizeBitmap((Bitmap)image, 1000, 1000, ImageFormat.Png);
			string destPath = Path.Combine(modCommon.CurrentDirectory, "Data", "Images", frmMain.CurrentSection + "_" + SectionName + ".png");
			modCommon.Resize(image2, 1000, 1000, destPath);
			Close();
		}

		private void Redondear_MouseClick(object sender, MouseEventArgs e)
		{
			Image image = ImageCrop.PreviewBitmap();
			if (Redondear.Checked)
			{
				panel1.BackColor = BackColor;
				p_Preview.Image = CropToCircle(image);
			}
			else
			{
				panel1.BackColor = Color.FromArgb(45, 56, 70);
				p_Preview.Image = image;
			}
		}

		public static Image CropToCircle(Image image)
		{
			if (image == null)
			{
				return null;
			}
			if (image.Width < 1000)
			{
				image = ResizeImage((Bitmap)image, 1000, 1000);
			}
			Bitmap bitmap = (Bitmap)image;
			Bitmap bitmap2 = new Bitmap(bitmap.Width, bitmap.Height);
			Graphics graphics = Graphics.FromImage(bitmap2);
			GraphicsPath graphicsPath = new GraphicsPath();
			graphicsPath.AddEllipse(10, 10, bitmap.Width - 20, bitmap.Height - 20);
			graphics.Clear(Color.Magenta);
			graphics.SetClip(graphicsPath);
			graphics.DrawImage(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height), 0, 0, bitmap.Width, bitmap.Height, GraphicsUnit.Pixel);
			graphics.Dispose();
			bitmap2.MakeTransparent(Color.Magenta);
			return bitmap2;
		}

		public static Bitmap ResizeImage(Bitmap image, int maxWidth, int maxHeight)
		{
			Bitmap bitmap = null;
			checked
			{
				try
				{
					int width = image.Width;
					int height = image.Height;
					float val = (float)maxWidth / (float)width;
					float val2 = (float)maxHeight / (float)height;
					float num = Math.Min(val, val2);
					int width2 = (int)Math.Round((float)width * num);
					int height2 = (int)Math.Round((float)height * num);
					bitmap = new Bitmap(width2, height2, PixelFormat.Format24bppRgb);
					using (Graphics graphics = Graphics.FromImage(bitmap))
					{
						graphics.CompositingQuality = CompositingQuality.HighQuality;
						graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
						graphics.SmoothingMode = SmoothingMode.HighQuality;
						graphics.DrawImage(image, 0, 0, width2, height2);
					}
					ImageCodecInfo encoderInfo = GetEncoderInfo(ImageFormat.Jpeg);
					Encoder quality = Encoder.Quality;
					EncoderParameters encoderParameters = new EncoderParameters(1);
					EncoderParameter encoderParameter = new EncoderParameter(quality, 75L);
					encoderParameters.Param[0] = encoderParameter;
					return bitmap;
				}
				catch (Exception projectError)
				{
					ProjectData.SetProjectError(projectError);
					ProjectData.ClearProjectError();
				}
				return bitmap;
			}
		}

		private static ImageCodecInfo GetEncoderInfo(ImageFormat format)
		{
			return ImageCodecInfo.GetImageDecoders().SingleOrDefault((ImageCodecInfo c) => c.FormatID == format.Guid);
		}

		private void FlatButton1_Click(object sender, EventArgs e)
		{
		}

		private void Rotate_L_Click(object sender, EventArgs e)
		{
			r_l += 90;
			Bitmap bitmap = ImageHelper.RotateBitmap_NoPadding(this.bitmap, r_l, Color.Transparent);
			ImageCrop.Bitmap = bitmap;
			Rectangle rectangle = new Rectangle(Point.Empty, bitmap.Size);
			rectangle = EnforceAspectRatio(rectangle, 10f);
			ImageCrop.CropRectangle = rectangle;
			ImageCrop.AspectRatio = AspectRatio;
		}

		public static Rectangle EnforceAspectRatio(Rectangle bounds, float aspectRatio)
		{
			Size size = bounds.Size;
			float num = (float)size.Width / (float)size.Height;
			Rectangle result = new Rectangle(Point.Empty, size);
			if (num < aspectRatio)
			{
				result.Height = Convert.ToInt32((float)size.Width / aspectRatio);
				result.Y = Math.Max(0, (size.Height - result.Height) / 2);
				result.Height = Math.Min(result.Height, size.Height - result.Y);
			}
			else
			{
				result.Width = Convert.ToInt32((float)size.Height * aspectRatio);
				result.X = Math.Max(0, (size.Width - result.Width) / 2);
				result.Width = Math.Min(result.Width, size.Width - result.X);
			}
			result.Offset(bounds.Location);
			return result;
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
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NetMonitor.frmCropEditor));
			this.panelTop = new System.Windows.Forms.Panel();
			this.CloseBox = new System.Windows.Forms.Panel();
			this.ClosePic = new System.Windows.Forms.PictureBox();
			this.acceptBtn = new System.Windows.Forms.Button();
			this.Browser = new System.Windows.Forms.WebBrowser();
			this.panelBody = new System.Windows.Forms.Panel();
			this.panel3 = new System.Windows.Forms.Panel();
			this.l_Preview = new System.Windows.Forms.Label();
			this.panel2 = new System.Windows.Forms.Panel();
			this.panel16 = new System.Windows.Forms.Panel();
			this.Rotate_L = new NetMonitor.Controls.NmButton();
			this.Redondear = new NetMonitor.Controls.NmCheck();
			this._circled = new System.Windows.Forms.Label();
			this.ShowLine = new NetMonitor.Controls.NmCheck();
			this._showlines = new System.Windows.Forms.Label();
			this.panel1 = new System.Windows.Forms.Panel();
			this.p_Preview = new System.Windows.Forms.PictureBox();
			this.btn_Apply = new NetMonitor.Controls.NmButton();
			this.ImageCrop = new NetMonitor.ImageCropControl();
			this.label6 = new System.Windows.Forms.Label();
			this.panelLogo = new System.Windows.Forms.Panel();
			this.Logo = new System.Windows.Forms.PictureBox();
			this.panelTop.SuspendLayout();
			this.CloseBox.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.ClosePic).BeginInit();
			this.panelBody.SuspendLayout();
			this.panel3.SuspendLayout();
			this.panel1.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.p_Preview).BeginInit();
			this.panelLogo.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.Logo).BeginInit();
			base.SuspendLayout();
			this.panelTop.BackColor = System.Drawing.Color.FromArgb(35, 46, 60);
			this.panelTop.Controls.Add(this.CloseBox);
			this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
			this.panelTop.ForeColor = System.Drawing.Color.White;
			this.panelTop.Location = new System.Drawing.Point(0, 0);
			this.panelTop.Name = "panelTop";
			this.panelTop.Size = new System.Drawing.Size(725, 26);
			this.panelTop.TabIndex = 5;
			this.panelTop.MouseDown += new System.Windows.Forms.MouseEventHandler(Event_MouseDown);
			this.panelTop.MouseMove += new System.Windows.Forms.MouseEventHandler(Event_MouseMove);
			this.panelTop.MouseUp += new System.Windows.Forms.MouseEventHandler(Event_MouseUp);
			this.CloseBox.BackColor = System.Drawing.Color.FromArgb(36, 47, 61);
			this.CloseBox.Controls.Add(this.ClosePic);
			this.CloseBox.Dock = System.Windows.Forms.DockStyle.Right;
			this.CloseBox.Location = new System.Drawing.Point(691, 0);
			this.CloseBox.Name = "CloseBox";
			this.CloseBox.Size = new System.Drawing.Size(34, 26);
			this.CloseBox.TabIndex = 12;
			this.CloseBox.MouseClick += new System.Windows.Forms.MouseEventHandler(CloseBox_MouseClick);
			this.CloseBox.MouseLeave += new System.EventHandler(Control_MouseLeave);
			this.CloseBox.MouseMove += new System.Windows.Forms.MouseEventHandler(Control_MouseMove);
			this.ClosePic.Image = NetMonitor.Properties.Resources.close;
			this.ClosePic.Location = new System.Drawing.Point(9, 5);
			this.ClosePic.Name = "ClosePic";
			this.ClosePic.Size = new System.Drawing.Size(16, 16);
			this.ClosePic.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.ClosePic.TabIndex = 4;
			this.ClosePic.TabStop = false;
			this.ClosePic.MouseClick += new System.Windows.Forms.MouseEventHandler(CloseBox_MouseClick);
			this.ClosePic.MouseLeave += new System.EventHandler(Control_MouseLeave);
			this.ClosePic.MouseMove += new System.Windows.Forms.MouseEventHandler(Control_MouseMove);
			this.acceptBtn.DialogResult = System.Windows.Forms.DialogResult.OK;
			this.acceptBtn.Location = new System.Drawing.Point(819, 372);
			this.acceptBtn.Name = "acceptBtn";
			this.acceptBtn.Size = new System.Drawing.Size(75, 23);
			this.acceptBtn.TabIndex = 16;
			this.acceptBtn.Text = "button1";
			this.acceptBtn.UseVisualStyleBackColor = true;
			this.Browser.Location = new System.Drawing.Point(-21, -2);
			this.Browser.Name = "Browser";
			this.Browser.Size = new System.Drawing.Size(16, 20);
			this.Browser.TabIndex = 18;
			this.panelBody.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.panelBody.Controls.Add(this.panel3);
			this.panelBody.Controls.Add(this.panel2);
			this.panelBody.Controls.Add(this.panel16);
			this.panelBody.Controls.Add(this.Rotate_L);
			this.panelBody.Controls.Add(this.Redondear);
			this.panelBody.Controls.Add(this._circled);
			this.panelBody.Controls.Add(this.ShowLine);
			this.panelBody.Controls.Add(this._showlines);
			this.panelBody.Controls.Add(this.panel1);
			this.panelBody.Controls.Add(this.btn_Apply);
			this.panelBody.Controls.Add(this.ImageCrop);
			this.panelBody.Dock = System.Windows.Forms.DockStyle.Top;
			this.panelBody.ForeColor = System.Drawing.Color.FromArgb(23, 33, 43);
			this.panelBody.Location = new System.Drawing.Point(0, 26);
			this.panelBody.Name = "panelBody";
			this.panelBody.Padding = new System.Windows.Forms.Padding(8);
			this.panelBody.Size = new System.Drawing.Size(725, 361);
			this.panelBody.TabIndex = 34;
			this.panelBody.Click += new System.EventHandler(PanelBody_Click);
			this.panel3.BackColor = System.Drawing.Color.FromArgb(45, 56, 70);
			this.panel3.Controls.Add(this.l_Preview);
			this.panel3.Location = new System.Drawing.Point(560, 11);
			this.panel3.Name = "panel3";
			this.panel3.Size = new System.Drawing.Size(145, 25);
			this.panel3.TabIndex = 100;
			this.l_Preview.AutoSize = true;
			this.l_Preview.Font = new System.Drawing.Font("Malgun Gothic", 9f, System.Drawing.FontStyle.Bold);
			this.l_Preview.ForeColor = System.Drawing.Color.FromArgb(220, 220, 240);
			this.l_Preview.Location = new System.Drawing.Point(35, 5);
			this.l_Preview.Name = "l_Preview";
			this.l_Preview.Size = new System.Drawing.Size(76, 15);
			this.l_Preview.TabIndex = 96;
			this.l_Preview.Text = "Vista previa";
			this.panel2.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.panel2.ForeColor = System.Drawing.Color.FromArgb(22, 27, 32);
			this.panel2.Location = new System.Drawing.Point(543, 13);
			this.panel2.Name = "panel2";
			this.panel2.Size = new System.Drawing.Size(1, 338);
			this.panel2.TabIndex = 99;
			this.panel16.BackColor = System.Drawing.Color.FromArgb(50, 61, 75);
			this.panel16.ForeColor = System.Drawing.Color.FromArgb(22, 27, 32);
			this.panel16.Location = new System.Drawing.Point(562, 224);
			this.panel16.Name = "panel16";
			this.panel16.Size = new System.Drawing.Size(145, 1);
			this.panel16.TabIndex = 98;
			this.Rotate_L.BackColor = System.Drawing.Color.FromArgb(45, 56, 70);
			this.Rotate_L.BackColorMouseOver = System.Drawing.Color.FromArgb(50, 61, 75);
			this.Rotate_L.Cursor = System.Windows.Forms.Cursors.Hand;
			this.Rotate_L.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.Rotate_L.ForeColor = System.Drawing.Color.FromArgb(200, 220, 240);
			this.Rotate_L.ForeColorMouseOver = System.Drawing.Color.White;
			this.Rotate_L.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.Rotate_L.ImageIcon = null;
			this.Rotate_L.Location = new System.Drawing.Point(560, 294);
			this.Rotate_L.Name = "Rotate_L";
			this.Rotate_L.Rounded = true;
			this.Rotate_L.Size = new System.Drawing.Size(145, 25);
			this.Rotate_L.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.Rotate_L.TabIndex = 97;
			this.Rotate_L.Text = "Rotar Imagen";
			this.Rotate_L.Click += new System.EventHandler(Rotate_L_Click);
			this.Redondear.BackColor = System.Drawing.Color.Transparent;
			this.Redondear.Checked = false;
			this.Redondear.Cursor = System.Windows.Forms.Cursors.Hand;
			this.Redondear.Location = new System.Drawing.Point(671, 230);
			this.Redondear.Name = "Redondear";
			this.Redondear.Size = new System.Drawing.Size(34, 25);
			this.Redondear.TabIndex = 96;
			this.Redondear.MouseClick += new System.Windows.Forms.MouseEventHandler(Redondear_MouseClick);
			this._circled.AutoSize = true;
			this._circled.Font = new System.Drawing.Font("Malgun Gothic", 9f, System.Drawing.FontStyle.Bold);
			this._circled.ForeColor = System.Drawing.Color.White;
			this._circled.Location = new System.Drawing.Point(559, 235);
			this._circled.Name = "_circled";
			this._circled.Size = new System.Drawing.Size(71, 15);
			this._circled.TabIndex = 95;
			this._circled.Text = "Redondear";
			this.ShowLine.BackColor = System.Drawing.Color.Transparent;
			this.ShowLine.Checked = false;
			this.ShowLine.Cursor = System.Windows.Forms.Cursors.Hand;
			this.ShowLine.Location = new System.Drawing.Point(671, 193);
			this.ShowLine.Name = "ShowLine";
			this.ShowLine.Size = new System.Drawing.Size(34, 25);
			this.ShowLine.TabIndex = 92;
			this.ShowLine.MouseClick += new System.Windows.Forms.MouseEventHandler(ShowLine_MouseClick);
			this._showlines.AutoSize = true;
			this._showlines.Font = new System.Drawing.Font("Malgun Gothic", 9f, System.Drawing.FontStyle.Bold);
			this._showlines.ForeColor = System.Drawing.Color.White;
			this._showlines.Location = new System.Drawing.Point(559, 198);
			this._showlines.Name = "_showlines";
			this._showlines.Size = new System.Drawing.Size(91, 15);
			this._showlines.TabIndex = 91;
			this._showlines.Text = "Mostrar lineas";
			this.panel1.BackColor = System.Drawing.Color.FromArgb(45, 56, 70);
			this.panel1.Controls.Add(this.p_Preview);
			this.panel1.Location = new System.Drawing.Point(560, 42);
			this.panel1.Name = "panel1";
			this.panel1.Padding = new System.Windows.Forms.Padding(2);
			this.panel1.Size = new System.Drawing.Size(145, 145);
			this.panel1.TabIndex = 38;
			this.p_Preview.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			this.p_Preview.Dock = System.Windows.Forms.DockStyle.Fill;
			this.p_Preview.Location = new System.Drawing.Point(2, 2);
			this.p_Preview.Name = "p_Preview";
			this.p_Preview.Size = new System.Drawing.Size(141, 141);
			this.p_Preview.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.p_Preview.TabIndex = 1;
			this.p_Preview.TabStop = false;
			this.btn_Apply.BackColor = System.Drawing.Color.FromArgb(45, 56, 70);
			this.btn_Apply.BackColorMouseOver = System.Drawing.Color.FromArgb(50, 61, 75);
			this.btn_Apply.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btn_Apply.Font = new System.Drawing.Font("Segoe UI", 9f);
			this.btn_Apply.ForeColor = System.Drawing.Color.FromArgb(200, 220, 240);
			this.btn_Apply.ForeColorMouseOver = System.Drawing.Color.White;
			this.btn_Apply.ImageAlignment = NetMonitor.Controls.NmButton._ImgAlign.Left;
			this.btn_Apply.ImageIcon = null;
			this.btn_Apply.Location = new System.Drawing.Point(560, 325);
			this.btn_Apply.Name = "btn_Apply";
			this.btn_Apply.Rounded = true;
			this.btn_Apply.Size = new System.Drawing.Size(145, 25);
			this.btn_Apply.Style = NetMonitor.Controls.NmButton._Style.TextOnly;
			this.btn_Apply.TabIndex = 37;
			this.btn_Apply.Text = "Guardar cambios";
			this.btn_Apply.Click += new System.EventHandler(Btn_Apply_Click);
			this.ImageCrop.AccessibleName = "Image crop pane";
			this.ImageCrop.AccessibleRole = System.Windows.Forms.AccessibleRole.Pane;
			this.ImageCrop.AspectRatio = 1.0;
			this.ImageCrop.Bitmap = null;
			this.ImageCrop.GridLines = false;
			this.ImageCrop.Location = new System.Drawing.Point(11, 12);
			this.ImageCrop.Name = "ImageCrop";
			this.ImageCrop.Size = new System.Drawing.Size(526, 339);
			this.ImageCrop.TabIndex = 0;
			this.ImageCrop.CropRectangleChanged += new System.EventHandler(ImageCrop_CropRectangleChanged);
			this.ImageCrop.AspectRatioChanged += new System.EventHandler(ImageCrop_AspectRatioChanged);
			this.label6.AutoSize = true;
			this.label6.Font = new System.Drawing.Font("Segoe UI Emoji", 9.75f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
			this.label6.Location = new System.Drawing.Point(101, 111);
			this.label6.Name = "label6";
			this.label6.Size = new System.Drawing.Size(176, 17);
			this.label6.TabIndex = 37;
			this.label6.Text = "Game Coordinator Client";
			this.panelLogo.BackColor = System.Drawing.Color.FromArgb(7, 164, 245);
			this.panelLogo.Controls.Add(this.label6);
			this.panelLogo.Controls.Add(this.Logo);
			this.panelLogo.Dock = System.Windows.Forms.DockStyle.Top;
			this.panelLogo.ForeColor = System.Drawing.Color.White;
			this.panelLogo.Location = new System.Drawing.Point(0, 26);
			this.panelLogo.Margin = new System.Windows.Forms.Padding(0);
			this.panelLogo.Name = "panelLogo";
			this.panelLogo.Size = new System.Drawing.Size(725, 0);
			this.panelLogo.TabIndex = 33;
			this.Logo.Location = new System.Drawing.Point(136, 7);
			this.Logo.Name = "Logo";
			this.Logo.Size = new System.Drawing.Size(105, 105);
			this.Logo.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
			this.Logo.TabIndex = 1;
			this.Logo.TabStop = false;
			this.Logo.Click += new System.EventHandler(Logo_Click);
			base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 16f);
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackColor = System.Drawing.Color.FromArgb(29, 39, 51);
			base.ClientSize = new System.Drawing.Size(725, 406);
			base.Controls.Add(this.panelBody);
			base.Controls.Add(this.panelLogo);
			base.Controls.Add(this.Browser);
			base.Controls.Add(this.acceptBtn);
			base.Controls.Add(this.panelTop);
			this.Font = new System.Drawing.Font("Segoe UI Emoji", 9f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
			this.ForeColor = System.Drawing.Color.FromArgb(12, 17, 22);
			base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
			base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
			base.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
			base.Name = "frmCropEditor";
			base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.Text = "NetMonitor";
			base.Deactivate += new System.EventHandler(FrmProfileEdit_Deactivate);
			base.Load += new System.EventHandler(frmMain_Load);
			base.Shown += new System.EventHandler(FrmMain_Shown);
			this.panelTop.ResumeLayout(false);
			this.CloseBox.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)this.ClosePic).EndInit();
			this.panelBody.ResumeLayout(false);
			this.panelBody.PerformLayout();
			this.panel3.ResumeLayout(false);
			this.panel3.PerformLayout();
			this.panel1.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)this.p_Preview).EndInit();
			this.panelLogo.ResumeLayout(false);
			this.panelLogo.PerformLayout();
			((System.ComponentModel.ISupportInitialize)this.Logo).EndInit();
			base.ResumeLayout(false);
		}
	}
}
