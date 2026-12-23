using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp
{
	public class DeviceHistory : UserControl
	{
		private Dictionary<int, int> Values;

		private int count = 0;

		private IContainer components = null;

		private Panel BarContainer;

		public DeviceHistory()
		{
			InitializeComponent();
			Values = new Dictionary<int, int>();
			InitializeValues();
		}

		private void InitializeValues()
		{
			for (int i = 1; i < 31; i++)
			{
				Values.Add(i, 0);
			}
		}

		internal void Add(int RoundTrip)
		{
			count++;
			Panel panel = new Panel();
			panel.Width = 5;
			panel.Name = "BackPanel_" + count;
			panel.Padding = new Padding(1, 0, 0, 0);
			Panel panel2 = new Panel();
			panel2.Dock = DockStyle.Bottom;
			panel2.Height = RoundTrip;
			panel2.Name = "PanelValue_" + count;
			panel2.BackColor = GetColor(RoundTrip);
			InvokeAddControl(panel, panel2);
			InvokeAddControl(BarContainer, panel);
			panel.Dock = DockStyle.Right;
			UpdatePanels();
		}

		private void InvokeAddControl(Control control, Control newPanel)
		{
			if (control.InvokeRequired)
			{
				control.Invoke((Action)delegate
				{
					control.Controls.Add(newPanel);
				});
			}
			else
			{
				control.Controls.Add(newPanel);
			}
		}

		private Color GetColor(int roundTrip)
		{
			Color color = Color.FromArgb(4, 252, 86);
			if (roundTrip >= 0 && roundTrip <= 5)
			{
				return Color.FromArgb(4, 252, 86);
			}
			if (roundTrip >= 6 && roundTrip <= 25)
			{
				return Color.FromArgb(208, 252, 5);
			}
			if (roundTrip >= 26 && roundTrip <= 55)
			{
				return Color.FromArgb(252, 162, 5);
			}
			if (roundTrip >= 56 && roundTrip <= 105)
			{
				return Color.FromArgb(252, 98, 5);
			}
			return Color.Red;
		}

		private void UpdatePanels()
		{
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
			this.BarContainer = new System.Windows.Forms.Panel();
			base.SuspendLayout();
			this.BarContainer.BackColor = System.Drawing.Color.FromArgb(53, 64, 78);
			this.BarContainer.Dock = System.Windows.Forms.DockStyle.Fill;
			this.BarContainer.Location = new System.Drawing.Point(2, 2);
			this.BarContainer.Margin = new System.Windows.Forms.Padding(0);
			this.BarContainer.Name = "BarContainer";
			this.BarContainer.Size = new System.Drawing.Size(136, 126);
			this.BarContainer.TabIndex = 0;
			base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
			base.AutoScaleDimensions = new System.Drawing.SizeF(96f, 96f);
			this.BackColor = System.Drawing.Color.FromArgb(83, 94, 108);
			base.Controls.Add(this.BarContainer);
			base.Name = "DeviceHistory";
			base.Padding = new System.Windows.Forms.Padding(2);
			base.Size = new System.Drawing.Size(140, 130);
			base.ResumeLayout(false);
		}
	}
}
