using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace NetMonitor.Controls
{
	[Designer(typeof(ControlDesigner))]
	public class NmShadowBox : UserControl
	{
		private int opacity = 100;

		private int alpha;

		private Color _color;

		private IContainer components = null;

		[Category("NetMonitor")]
		public int Opacity
		{
			get
			{
				if (opacity > 100)
				{
					opacity = 100;
				}
				else if (opacity < 1)
				{
					opacity = 1;
				}
				return opacity;
			}
			set
			{
				opacity = value;
				if (base.Parent != null)
				{
					base.Parent.Invalidate(base.Bounds, invalidateChildren: true);
				}
			}
		}

		[Category("NetMonitor")]
		public Color Color
		{
			get
			{
				return _color;
			}
			set
			{
				_color = value;
			}
		}

		public NmShadowBox()
		{
			InitializeComponent();
			SetStyle(ControlStyles.SupportsTransparentBackColor, value: true);
			SetStyle(ControlStyles.Opaque, value: true);
			BackColor = Color.Transparent;
			_color = Color.FromArgb(3, 155, 229);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			Rectangle rectangle = new Rectangle(0, 0, base.Width - 1, base.Height - 1);
			alpha = opacity * 255 / 100;
			Brush brush = new SolidBrush(Color.FromArgb(alpha, _color));
			Pen pen = new Pen(Color.FromArgb(alpha, _color));
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			GraphicsPath graphicsPath = new GraphicsPath();
			graphicsPath.AddRectangle(new RectangleF(0f, 0f, base.Width, base.Height));
			graphics.FillPath(brush, graphicsPath);
			graphics.DrawPath(pen, graphicsPath);
			base.OnPaint(e);
		}

		protected override void OnBackColorChanged(EventArgs e)
		{
			if (base.Parent != null)
			{
				base.Parent.Invalidate(base.Bounds, invalidateChildren: true);
			}
			base.OnBackColorChanged(e);
		}

		protected override void OnParentBackColorChanged(EventArgs e)
		{
			Invalidate();
			base.OnParentBackColorChanged(e);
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
			base.SuspendLayout();
			base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			base.Name = "ButtonBox";
			base.Size = new System.Drawing.Size(75, 75);
			base.ResumeLayout(false);
		}
	}
}
