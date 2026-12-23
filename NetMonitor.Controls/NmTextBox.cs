using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace NetMonitor.Controls
{
	public class NmTextBox : UserControl
	{
		private Color borderColor;

		private bool _OnlyNumbers;

		private Color backColor;

		private Color color;

		private Color focused_BackColor;

		[Category("NetMonitor")]
		public EventHandler OnReturnPressed;

		private bool _ShowLogo = true;

		private bool isPassword;

		private IContainer components = null;

		private Panel P_Container;

		private Panel PN_Top;

		private Panel panel3;

		private Panel panel2;

		private Panel panel4;

		private PictureBox logo_box;

		public TextBox textBox;

		private new Panel Container;

		[Category("NetMonitor")]
		public int TopSeparator
		{
			get
			{
				return PN_Top.Height;
			}
			set
			{
				PN_Top.Height = value;
			}
		}

		[Category("NetMonitor")]
		public bool OnlyNumbers
		{
			get
			{
				return _OnlyNumbers;
			}
			set
			{
				_OnlyNumbers = value;
			}
		}

		[Category("NetMonitor")]
		public override string Text
		{
			get
			{
				return textBox.Text;
			}
			set
			{
				textBox.Text = value;
			}
		}

		[Category("NetMonitor")]
		public override Color BackColor
		{
			get
			{
				return backColor;
			}
			set
			{
				backColor = value;
				PN_Top.BackColor = value;
				panel2.BackColor = value;
				panel3.BackColor = value;
				panel4.BackColor = value;
				P_Container.BackColor = value;
				textBox.BackColor = backColor;
				textBox.Refresh();
			}
		}

		[Category("NetMonitor")]
		public Color Color
		{
			get
			{
				return color;
			}
			set
			{
				color = value;
			}
		}

		[Category("NetMonitor")]
		public override Color ForeColor
		{
			get
			{
				return textBox.ForeColor;
			}
			set
			{
				textBox.ForeColor = value;
			}
		}

		[Category("NetMonitor")]
		public bool ShowLogo
		{
			get
			{
				return _ShowLogo;
			}
			set
			{
				_ShowLogo = value;
				logo_box.Visible = value;
			}
		}

		[Category("NetMonitor")]
		public Image Logo
		{
			get
			{
				return logo_box.Image;
			}
			set
			{
				logo_box.Image = value;
			}
		}

		[Category("NetMonitor")]
		public Cursor LogoCursor
		{
			get
			{
				return logo_box.Cursor;
			}
			set
			{
				logo_box.Cursor = value;
			}
		}

		[Category("NetMonitor")]
		public Color ActivatedBackColor
		{
			get
			{
				return focused_BackColor;
			}
			set
			{
				focused_BackColor = value;
			}
		}

		[Category("NetMonitor")]
		public Color BorderColor
		{
			get
			{
				return borderColor;
			}
			set
			{
				borderColor = value;
				Container.BackColor = value;
			}
		}

		[Category("NetMonitor")]
		public bool IsPassword
		{
			get
			{
				return isPassword;
			}
			set
			{
				isPassword = value;
				if (value)
				{
					textBox.PasswordChar = '*';
					textBox.UseSystemPasswordChar = true;
				}
				else
				{
					textBox.UseSystemPasswordChar = false;
				}
			}
		}

		[Category("NetMonitor")]
		public event EventHandler OnLogoClicked;

		public NmTextBox()
		{
			InitializeComponent();
			textBox.BackColor = BackColor;
			textBox.GotFocus += TextBox_GotFocus;
			textBox.LostFocus += TextBox_LostFocus;
			textBox.KeyDown += TextBox_KeyDown;
			textBox.KeyUp += TextBox_KeyUp;
			textBox.KeyPress += TextBox_KeyPress;
			BackColor = Color;
		}

		private void OnMouseClick(object sender, MouseEventArgs e)
		{
			textBox.Focus();
		}

		private void LogoClick(object sender, MouseEventArgs e)
		{
			this.OnLogoClicked?.Invoke(this, e);
		}

		private void TextBox_GotFocus(object sender, EventArgs e)
		{
			BackColor = ActivatedBackColor;
			base.OnGotFocus(e);
		}

		private void TextBox_LostFocus(object sender, EventArgs e)
		{
			BackColor = Color;
			base.OnLostFocus(e);
		}

		private void TextBox_KeyPress(object sender, KeyPressEventArgs e)
		{
			base.OnKeyPress(e);
		}

		private void TextBox_KeyUp(object sender, KeyEventArgs e)
		{
			base.OnKeyUp(e);
		}

		private void TextBox_KeyDown(object sender, KeyEventArgs e)
		{
			base.OnKeyDown(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			BackColor = Color;
			base.OnPaint(e);
		}

		private void textBox_KeyDown_1(object sender, KeyEventArgs e)
		{
			if (_OnlyNumbers)
			{
				switch (e.KeyData.ToString())
				{
				case "D0":
					base.OnKeyDown(e);
					break;
				case "D1":
					base.OnKeyDown(e);
					break;
				case "D2":
					base.OnKeyDown(e);
					break;
				case "D3":
					base.OnKeyDown(e);
					break;
				case "D4":
					base.OnKeyDown(e);
					break;
				case "D5":
					base.OnKeyDown(e);
					break;
				case "D6":
					base.OnKeyDown(e);
					break;
				case "D7":
					base.OnKeyDown(e);
					break;
				case "D8":
					base.OnKeyDown(e);
					break;
				case "D9":
					base.OnKeyDown(e);
					break;
				case "NumPad0":
					base.OnKeyDown(e);
					break;
				case "NumPad1":
					base.OnKeyDown(e);
					break;
				case "NumPad2":
					base.OnKeyDown(e);
					break;
				case "NumPad3":
					base.OnKeyDown(e);
					break;
				case "NumPad4":
					base.OnKeyDown(e);
					break;
				case "NumPad5":
					base.OnKeyDown(e);
					break;
				case "NumPad6":
					base.OnKeyDown(e);
					break;
				case "NumPad7":
					base.OnKeyDown(e);
					break;
				case "NumPad8":
					base.OnKeyDown(e);
					break;
				case "NumPad9":
					base.OnKeyDown(e);
					break;
				case "Delete":
					base.OnKeyDown(e);
					break;
				case "Back":
					base.OnKeyDown(e);
					break;
				case "Left":
					base.OnKeyDown(e);
					break;
				case "Up":
					base.OnKeyDown(e);
					break;
				case "Right":
					base.OnKeyDown(e);
					break;
				case "Down":
					base.OnKeyDown(e);
					break;
				default:
					e.SuppressKeyPress = true;
					break;
				}
			}
			else
			{
				base.OnKeyDown(e);
			}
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
			this.P_Container = new System.Windows.Forms.Panel();
			this.textBox = new System.Windows.Forms.TextBox();
			this.logo_box = new System.Windows.Forms.PictureBox();
			this.panel4 = new System.Windows.Forms.Panel();
			this.panel3 = new System.Windows.Forms.Panel();
			this.panel2 = new System.Windows.Forms.Panel();
			this.PN_Top = new System.Windows.Forms.Panel();
			this.Container = new System.Windows.Forms.Panel();
			this.P_Container.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)this.logo_box).BeginInit();
			this.Container.SuspendLayout();
			base.SuspendLayout();
			this.P_Container.BackColor = System.Drawing.Color.FromArgb(240, 240, 240);
			this.P_Container.Controls.Add(this.textBox);
			this.P_Container.Controls.Add(this.logo_box);
			this.P_Container.Controls.Add(this.panel4);
			this.P_Container.Controls.Add(this.panel3);
			this.P_Container.Controls.Add(this.panel2);
			this.P_Container.Controls.Add(this.PN_Top);
			this.P_Container.Dock = System.Windows.Forms.DockStyle.Fill;
			this.P_Container.Location = new System.Drawing.Point(1, 1);
			this.P_Container.Name = "P_Container";
			this.P_Container.Size = new System.Drawing.Size(218, 33);
			this.P_Container.TabIndex = 0;
			this.textBox.BackColor = System.Drawing.Color.FromArgb(240, 240, 240);
			this.textBox.BorderStyle = System.Windows.Forms.BorderStyle.None;
			this.textBox.Dock = System.Windows.Forms.DockStyle.Fill;
			this.textBox.Font = new System.Drawing.Font("Segoe UI Emoji", 9.75f);
			this.textBox.ForeColor = System.Drawing.Color.FromArgb(153, 153, 153);
			this.textBox.Location = new System.Drawing.Point(10, 6);
			this.textBox.Name = "textBox";
			this.textBox.Size = new System.Drawing.Size(177, 18);
			this.textBox.TabIndex = 93;
			this.textBox.MouseClick += new System.Windows.Forms.MouseEventHandler(OnMouseClick);
			this.logo_box.BackColor = System.Drawing.Color.Transparent;
			this.logo_box.Dock = System.Windows.Forms.DockStyle.Right;
			this.logo_box.Location = new System.Drawing.Point(187, 6);
			this.logo_box.Name = "logo_box";
			this.logo_box.Size = new System.Drawing.Size(21, 21);
			this.logo_box.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
			this.logo_box.TabIndex = 5;
			this.logo_box.TabStop = false;
			this.logo_box.MouseClick += new System.Windows.Forms.MouseEventHandler(LogoClick);
			this.panel4.BackColor = System.Drawing.Color.FromArgb(240, 240, 240);
			this.panel4.Dock = System.Windows.Forms.DockStyle.Right;
			this.panel4.Location = new System.Drawing.Point(208, 6);
			this.panel4.Name = "panel4";
			this.panel4.Size = new System.Drawing.Size(10, 21);
			this.panel4.TabIndex = 4;
			this.panel4.MouseClick += new System.Windows.Forms.MouseEventHandler(OnMouseClick);
			this.panel3.BackColor = System.Drawing.Color.FromArgb(240, 240, 240);
			this.panel3.Dock = System.Windows.Forms.DockStyle.Left;
			this.panel3.Location = new System.Drawing.Point(0, 6);
			this.panel3.Name = "panel3";
			this.panel3.Size = new System.Drawing.Size(10, 21);
			this.panel3.TabIndex = 3;
			this.panel3.MouseClick += new System.Windows.Forms.MouseEventHandler(OnMouseClick);
			this.panel2.BackColor = System.Drawing.Color.FromArgb(240, 240, 240);
			this.panel2.Dock = System.Windows.Forms.DockStyle.Bottom;
			this.panel2.Location = new System.Drawing.Point(0, 27);
			this.panel2.Name = "panel2";
			this.panel2.Size = new System.Drawing.Size(218, 6);
			this.panel2.TabIndex = 2;
			this.panel2.MouseClick += new System.Windows.Forms.MouseEventHandler(OnMouseClick);
			this.PN_Top.BackColor = System.Drawing.Color.FromArgb(240, 240, 240);
			this.PN_Top.Dock = System.Windows.Forms.DockStyle.Top;
			this.PN_Top.Location = new System.Drawing.Point(0, 0);
			this.PN_Top.Name = "PN_Top";
			this.PN_Top.Size = new System.Drawing.Size(218, 6);
			this.PN_Top.TabIndex = 1;
			this.PN_Top.MouseClick += new System.Windows.Forms.MouseEventHandler(OnMouseClick);
			this.Container.Controls.Add(this.P_Container);
			this.Container.Dock = System.Windows.Forms.DockStyle.Fill;
			this.Container.Location = new System.Drawing.Point(0, 0);
			this.Container.Name = "Container";
			this.Container.Padding = new System.Windows.Forms.Padding(1);
			this.Container.Size = new System.Drawing.Size(220, 35);
			this.Container.TabIndex = 94;
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
			base.AutoScaleDimensions = new System.Drawing.SizeF(96f, 96f);
			base.Controls.Add(this.Container);
			base.Name = "NmTextBox";
			base.Size = new System.Drawing.Size(220, 35);
			this.P_Container.ResumeLayout(false);
			this.P_Container.PerformLayout();
			((System.ComponentModel.ISupportInitialize)this.logo_box).EndInit();
			this.Container.ResumeLayout(false);
			base.ResumeLayout(false);
		}
	}
}
