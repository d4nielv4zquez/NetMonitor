using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using NetMonitor.Properties;

namespace NetMonitor.Controls
{
	public class NmCheck : UserControl
	{
		private bool _checked;

		private IContainer components = null;

		private PictureBox pictureBox1;

		[Category("NetMonitor")]
		public bool Checked
		{
			get
			{
				return _checked;
			}
			set
			{
				_checked = value;
				this.CheckedChanged?.Invoke(this, _checked);
				pictureBox1.Image = (value ? Resources.b_On : Resources.b_Off);
			}
		}

		[Category("NetMonitor")]
		public event EventHandler<bool> CheckedChanged;

		public NmCheck()
		{
			InitializeComponent();
		}

		private void T_CHECK_MouseClick(object sender, MouseEventArgs e)
		{
			Checked = !_checked;
			this.CheckedChanged?.Invoke(this, Checked);
			base.OnMouseClick(e);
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
			this.pictureBox1 = new System.Windows.Forms.PictureBox();
			((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
			base.SuspendLayout();
			this.pictureBox1.Dock = System.Windows.Forms.DockStyle.Fill;
			this.pictureBox1.Image = NetMonitor.Properties.Resources.b_On;
			this.pictureBox1.Location = new System.Drawing.Point(0, 0);
			this.pictureBox1.Name = "pictureBox1";
			this.pictureBox1.Size = new System.Drawing.Size(34, 25);
			this.pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
			this.pictureBox1.TabIndex = 0;
			this.pictureBox1.TabStop = false;
			this.pictureBox1.MouseClick += new System.Windows.Forms.MouseEventHandler(T_CHECK_MouseClick);
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Inherit;
			this.BackColor = System.Drawing.Color.Transparent;
			base.Controls.Add(this.pictureBox1);
			base.Name = "T_CHECK";
			base.Size = new System.Drawing.Size(34, 25);
			((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
			base.ResumeLayout(false);
		}
	}
}
