#define DEBUG
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using NetMonitor.Helpers;

namespace NetMonitor
{
	public class ImageCropControl : UserControl
	{
		public class CachedResizedBitmap : IDisposable
		{
			private readonly Bitmap original;

			private bool originalIsOwned;

			private Bitmap resized;

			private Size? currentSize;

			public Size CurrentSize => currentSize ?? original.Size;

			public Bitmap ResizedBitmap => resized ?? original;

			public CachedResizedBitmap(Bitmap original, bool takeOwnership)
			{
				this.original = original;
				originalIsOwned = takeOwnership;
			}

			public void Dispose()
			{
				Reset();
				if (originalIsOwned)
				{
					originalIsOwned = false;
					original.Dispose();
				}
			}

			public void Reset()
			{
				Bitmap bitmap = resized;
				resized = null;
				currentSize = null;
				bitmap?.Dispose();
			}

			public void Resize(Size size)
			{
				size = new Size(Math.Max(size.Width, 1), Math.Max(size.Height, 1));
				Reset();
				Bitmap bitmap = new Bitmap(original, size);
				using (Graphics graphics = Graphics.FromImage(bitmap))
				{
					graphics.DrawImage(original, 0, 0, bitmap.Width, bitmap.Height);
				}
				resized = bitmap;
				currentSize = size;
			}
		}

		public abstract class CropStrategy
		{
			[Flags]
			private enum HT
			{
				None = 0,
				Left = 1,
				Top = 2,
				Right = 4,
				Bottom = 8,
				AlmostLeft = 0x10,
				AlmostTop = 0x20,
				AlmostRight = 0x40,
				AlmostBottom = 0x80,
				Mask_Horizontal = 0x55,
				Mask_Vertical = 0xAA
			}

			protected const int MIN_WIDTH = 5;

			protected const int MIN_HEIGHT = 5;

			private bool dragging = false;

			protected Rectangle initialBounds;

			protected Point initialLoc;

			protected AnchorStyles anchor;

			protected Rectangle? container;

			public virtual double? AspectRatio => null;

			public bool IsDragging => dragging;

			public virtual void BeginDrag(Rectangle initialBounds, Point initalLoc, AnchorStyles anchor, Rectangle? container)
			{
				dragging = true;
				this.initialBounds = initialBounds;
				initialLoc = initalLoc;
				this.anchor = anchor;
				this.container = container;
			}

			public virtual void EndDrag()
			{
				dragging = false;
			}

			public virtual Rectangle GetNewBounds(Point newLoc)
			{
				Rectangle rectangle = initialBounds;
				rectangle = ((anchor != (AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right)) ? DoResize(newLoc) : DoMove(newLoc));
				if (container.HasValue)
				{
					rectangle.Intersect(container.Value);
				}
				return rectangle;
			}

			public abstract Rectangle AdjustRectangle(Rectangle cont, Rectangle rect, int xOffset, int yOffset, int xGrow, int yGrow);

			protected static int Round(double dblVal)
			{
				return (int)Math.Round(dblVal);
			}

			protected static int Round(float fltVal)
			{
				return (int)Math.Round(fltVal);
			}

			protected virtual Rectangle DoMove(Point newLoc)
			{
				Rectangle result = initialBounds;
				int x = newLoc.X - initialLoc.X;
				int y = newLoc.Y - initialLoc.Y;
				result.Offset(x, y);
				if (container.HasValue)
				{
					Rectangle value = container.Value;
					if (value.Left > result.Left)
					{
						result.Offset(value.Left - result.Left, 0);
					}
					else if (value.Right < result.Right)
					{
						result.Offset(value.Right - result.Right, 0);
					}
					if (value.Top > result.Top)
					{
						result.Offset(0, value.Top - result.Top);
					}
					else if (value.Bottom < result.Bottom)
					{
						result.Offset(0, value.Bottom - result.Bottom);
					}
				}
				return result;
			}

			protected abstract Rectangle DoResize(Point newLoc);

			public virtual AnchorStyles HitTest(Rectangle sizeRect, Point point)
			{
				sizeRect.Inflate(1, 1);
				if (!sizeRect.Contains(point))
				{
					return AnchorStyles.None;
				}
				HT hitTest = HT.None;
				Test(sizeRect.Right - point.X, HT.Right, HT.AlmostRight, ref hitTest);
				Test(sizeRect.Bottom - point.Y, HT.Bottom, HT.AlmostBottom, ref hitTest);
				Test(point.X - sizeRect.Left, HT.Left, HT.AlmostLeft, ref hitTest);
				Test(point.Y - sizeRect.Top, HT.Top, HT.AlmostTop, ref hitTest);
				RemoveConflicts(ref hitTest);
				switch (hitTest)
				{
				case HT.Left:
					return AnchorStyles.Left;
				case HT.Top:
					return AnchorStyles.Top;
				case HT.Right:
					return AnchorStyles.Right;
				case HT.Bottom:
					return AnchorStyles.Bottom;
				case HT.Left | HT.Top:
				case HT.Top | HT.AlmostLeft:
				case HT.Left | HT.AlmostTop:
					return AnchorStyles.Top | AnchorStyles.Left;
				case HT.Top | HT.Right:
				case HT.Right | HT.AlmostTop:
				case HT.Top | HT.AlmostRight:
					return AnchorStyles.Top | AnchorStyles.Right;
				case HT.Right | HT.Bottom:
				case HT.Bottom | HT.AlmostRight:
				case HT.Right | HT.AlmostBottom:
					return AnchorStyles.Bottom | AnchorStyles.Right;
				case HT.Left | HT.Bottom:
				case HT.Bottom | HT.AlmostLeft:
				case HT.Left | HT.AlmostBottom:
					return AnchorStyles.Bottom | AnchorStyles.Left;
				default:
					return AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
				}
			}

			private static void RemoveConflicts(ref HT hitTest)
			{
				TestClearAndSet(ref hitTest, HT.Right, HT.Mask_Horizontal);
				TestClearAndSet(ref hitTest, HT.Left, HT.Mask_Horizontal);
				TestClearAndSet(ref hitTest, HT.AlmostRight, HT.Mask_Horizontal);
				TestClearAndSet(ref hitTest, HT.AlmostLeft, HT.Mask_Horizontal);
				TestClearAndSet(ref hitTest, HT.Bottom, HT.Mask_Vertical);
				TestClearAndSet(ref hitTest, HT.Top, HT.Mask_Vertical);
				TestClearAndSet(ref hitTest, HT.AlmostBottom, HT.Mask_Vertical);
				TestClearAndSet(ref hitTest, HT.AlmostTop, HT.Mask_Vertical);
			}

			private static void TestClearAndSet(ref HT val, HT test, HT clearMask)
			{
				if (test == (test & val))
				{
					val &= ~clearMask;
					val |= test;
				}
			}

			private static void Test(int distance, HT exactResult, HT fuzzyResult, ref HT hitTest)
			{
				hitTest |= ((distance >= 0) ? ((distance < 5) ? exactResult : ((distance < 10) ? fuzzyResult : HT.None)) : HT.None);
			}
		}

		public class FixedAspectRatioCropStrategy : FreeCropStrategy
		{
			private double aspectRatio;

			public override double? AspectRatio => aspectRatio;

			public FixedAspectRatioCropStrategy(double aspectRatio)
			{
				this.aspectRatio = aspectRatio;
			}

			public override Rectangle AdjustRectangle(Rectangle cont, Rectangle rect, int xOffset, int yOffset, int xGrow, int yGrow)
			{
				Rectangle result = base.AdjustRectangle(cont, rect, xOffset, yOffset, xGrow, yGrow);
				if (xGrow != 0)
				{
					result.Height = Math.Max(5, CropStrategy.Round((double)result.Width / aspectRatio));
				}
				else if (yGrow != 0)
				{
					result.Width = Math.Max(5, CropStrategy.Round((double)result.Height * aspectRatio));
				}
				if (result.Bottom > cont.Bottom || result.Right > cont.Right)
				{
					result = rect;
				}
				return result;
			}

			public Rectangle ConformCropRectangle(Rectangle containerRect, Rectangle cropRect)
			{
				int num = cropRect.Width * cropRect.Height;
				PointF pointF = new PointF((float)cropRect.Left + (float)cropRect.Width / 2f, (float)cropRect.Top + (float)cropRect.Height / 2f);
				double num2 = Math.Sqrt((double)num / aspectRatio);
				double num3 = aspectRatio * num2;
				PointF pointF2 = new PointF(pointF.X - (float)num3 / 2f, pointF.Y - (float)num2 / 2f);
				return new Rectangle(Convert.ToInt32(pointF2.X), Convert.ToInt32(pointF2.Y), Convert.ToInt32(num3), Convert.ToInt32(num2));
			}

			public override AnchorStyles HitTest(Rectangle sizeRect, Point point)
			{
				AnchorStyles anchorStyles = base.HitTest(sizeRect, point);
				if ((anchorStyles & (AnchorStyles.Left | AnchorStyles.Right)) == 0)
				{
					return AnchorStyles.None;
				}
				if ((anchorStyles & (AnchorStyles.Top | AnchorStyles.Bottom)) == 0)
				{
					return AnchorStyles.None;
				}
				return anchorStyles;
			}

			protected override Rectangle DoResize(Point newLoc)
			{
				bool flag = AnchorStyles.Top == (anchor & AnchorStyles.Top);
				bool flag2 = AnchorStyles.Left == (anchor & AnchorStyles.Left);
				PointF pFrom = new PointF(initialBounds.Left + (flag2 ? initialBounds.Width : 0), initialBounds.Top + (flag ? initialBounds.Height : 0));
				double num = Math.Atan2(1.0 * (double)((!flag) ? 1 : (-1)), 1.0 * aspectRatio * (double)((!flag2) ? 1 : (-1)));
				double num2 = Math.Atan2((float)newLoc.Y - pFrom.Y, (float)newLoc.X - pFrom.X);
				double num3 = Math.Abs(num2 - num);
				if (num3 >= Math.PI / 2.0)
				{
					return base.DoResize(new Point((int)pFrom.X, (int)pFrom.Y));
				}
				double num4 = Distance(pFrom, newLoc);
				double num5 = Math.Cos(num3) * num4;
				double num6 = num5 * Math.Cos(num);
				double num7 = num5 * Math.Sin(num);
				newLoc.X = CropStrategy.Round((double)pFrom.X + num6);
				newLoc.Y = CropStrategy.Round((double)pFrom.Y + num7);
				Rectangle rectangle = base.DoResize(newLoc);
				if (container.HasValue)
				{
					Rectangle rectangle2 = rectangle;
					rectangle2.Intersect(container.Value);
					if (!rectangle2.Equals((object)rectangle))
					{
						int width = CropStrategy.Round(Math.Min(rectangle2.Width, (double)rectangle2.Height * aspectRatio));
						int height = CropStrategy.Round(Math.Min(rectangle2.Height, (double)rectangle2.Width / aspectRatio));
						rectangle.Width = width;
						rectangle.Height = height;
						if (flag2)
						{
							rectangle.Location = new Point(initialBounds.Right - rectangle.Width, rectangle.Top);
						}
						if (flag)
						{
							rectangle.Location = new Point(rectangle.Left, initialBounds.Bottom - rectangle.Height);
						}
					}
				}
				return rectangle;
			}

			private double Distance(PointF pFrom, PointF pTo)
			{
				double num = Math.Abs((double)(pTo.X - pFrom.X));
				double num2 = Math.Abs((double)(pTo.Y - pFrom.Y));
				return Math.Sqrt(num * num + num2 * num2);
			}

			private PointF Rotate(PointF origin, double angleRadians, PointF point)
			{
				float num = point.X - origin.X;
				float num2 = point.Y - origin.Y;
				point.X = (float)((double)num * Math.Cos(angleRadians) - (double)num2 * Math.Sin(angleRadians));
				point.Y = (float)((double)num2 * Math.Cos(angleRadians) - (double)num * Math.Sin(angleRadians));
				point.X += origin.X;
				point.Y += origin.Y;
				return point;
			}
		}

		public class FreeCropStrategy : CropStrategy
		{
			protected override Rectangle DoResize(Point newLoc)
			{
				Rectangle result = initialBounds;
				int num = newLoc.X - initialLoc.X;
				int num2 = newLoc.Y - initialLoc.Y;
				switch (anchor & (AnchorStyles.Left | AnchorStyles.Right))
				{
				case AnchorStyles.Left:
					if (5 >= initialBounds.Width - num)
					{
						num = initialBounds.Width - 5;
					}
					result.Width -= num;
					result.Offset(num, 0);
					break;
				case AnchorStyles.Right:
					if (5 >= initialBounds.Width + num)
					{
						num = -initialBounds.Width + 5;
					}
					result.Width += num;
					break;
				}
				switch (anchor & (AnchorStyles.Top | AnchorStyles.Bottom))
				{
				case AnchorStyles.Top:
					if (5 >= initialBounds.Height - num2)
					{
						num2 = initialBounds.Height - 5;
					}
					result.Height -= num2;
					result.Offset(0, num2);
					break;
				case AnchorStyles.Bottom:
					if (5 >= initialBounds.Height + num2)
					{
						num2 = -initialBounds.Height + 5;
					}
					result.Height += num2;
					break;
				}
				return result;
			}

			public override Rectangle AdjustRectangle(Rectangle cont, Rectangle rect, int xOffset, int yOffset, int xGrow, int yGrow)
			{
				Debug.Assert(MathHelper.Max(xOffset, yOffset, xGrow, yGrow) <= 1, "AdjustRectangle doesn't work well with values larger than 1--edge cases in FixedAspectRatioCropStrategy");
				Debug.Assert(MathHelper.Min(xOffset, yOffset, xGrow, yGrow) >= -1, "AdjustRectangle doesn't work well with values larger than 1--edge cases in FixedAspectRatioCropStrategy");
				Debug.Assert((xOffset == 0 && yOffset == 0) || (xGrow == 0 && yGrow == 0), "Beware of changing offset and size with the same call--weird things may happen as you approach the edges of the container");
				rect.X = Math.Max(cont.X, Math.Min(cont.Right - rect.Width, rect.X + xOffset));
				rect.Y = Math.Max(cont.Y, Math.Min(cont.Bottom - rect.Height, rect.Y + yOffset));
				rect.Width = Math.Max(5, Math.Min(cont.Right - rect.Left, rect.Width + xGrow));
				rect.Height = Math.Max(5, Math.Min(cont.Bottom - rect.Top, rect.Height + yGrow));
				return rect;
			}
		}

		private class DualRects
		{
			private Rectangle r;

			private Rectangle v;

			private readonly PointF offset;

			private readonly SizeF scale;

			public Rectangle Real
			{
				get
				{
					return r;
				}
				set
				{
					r = value;
					v = VirtualizeRect(r.X, r.Y, r.Width, r.Height);
				}
			}

			public Rectangle Virtual
			{
				get
				{
					return v;
				}
				set
				{
					v = value;
					r = RealizeRect(v.X, v.Y, v.Width, v.Height);
				}
			}

			public DualRects(PointF offset, SizeF scale)
			{
				this.offset = offset;
				this.scale = scale;
			}

			public Rectangle RealizeRect(int x, int y, int width, int height)
			{
				return new Rectangle((int)Math.Round(((float)x - offset.X) / scale.Width), (int)Math.Round(((float)y - offset.Y) / scale.Height), (int)Math.Round((float)width / scale.Width), (int)Math.Round((float)height / scale.Height));
			}

			public Rectangle VirtualizeRect(int x, int y, int width, int height)
			{
				return new Rectangle((int)Math.Round((float)x * scale.Width + offset.X), (int)Math.Round((float)y * scale.Height + offset.Y), (int)Math.Round((float)width * scale.Width), (int)Math.Round((float)height * scale.Height));
			}
		}

		private class BoundsWithHandles
		{
			public const int HANDLE_SIZE = 5;

			private readonly bool includeSideHandles;

			private Rectangle bounds;

			public Rectangle Bounds
			{
				get
				{
					return bounds;
				}
				set
				{
					bounds = value;
				}
			}

			public BoundsWithHandles(bool includeSideHandles)
			{
				this.includeSideHandles = includeSideHandles;
			}

			public Rectangle[] GetHandles()
			{
				List<Rectangle> list = new List<Rectangle>(includeSideHandles ? 8 : 4);
				list.Add(MakeRect(bounds.Left, bounds.Top));
				if (includeSideHandles)
				{
					list.Add(MakeRect((bounds.Left + bounds.Right) / 2, bounds.Top));
				}
				list.Add(MakeRect(bounds.Right, bounds.Top));
				if (includeSideHandles)
				{
					list.Add(MakeRect(bounds.Left, (bounds.Top + bounds.Bottom) / 2));
					list.Add(MakeRect(bounds.Right, (bounds.Top + bounds.Bottom) / 2));
				}
				list.Add(MakeRect(bounds.Left, bounds.Bottom));
				if (includeSideHandles)
				{
					list.Add(MakeRect((bounds.Left + bounds.Right) / 2, bounds.Bottom));
				}
				list.Add(MakeRect(bounds.Right, bounds.Bottom));
				return list.ToArray();
			}

			private static Rectangle MakeRect(int x, int y)
			{
				return new Rectangle(x - 2, y - 2, 5, 5);
			}
		}

		private const AnchorStyles ANCHOR_ALL = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

		private Bitmap bitmap;

		private DualRects crop;

		public CachedResizedBitmap crbNormal;

		private CachedResizedBitmap crbGrayed;

		private bool gridLines;

		private CropStrategy cropStrategy = new FreeCropStrategy();

		private bool fireCropChangedOnKeyUp = false;

		private IContainer components = null;

		public bool GridLines
		{
			get
			{
				return gridLines;
			}
			set
			{
				if (gridLines != value)
				{
					gridLines = value;
					Invalidate();
				}
			}
		}

		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public Rectangle CropRectangle
		{
			get
			{
				return crop.Real;
			}
			set
			{
				crop.Real = value;
			}
		}

		public double? AspectRatio
		{
			get
			{
				return cropStrategy.AspectRatio;
			}
			set
			{
				if (!value.HasValue)
				{
					cropStrategy = new FreeCropStrategy();
					OnAspectRatioChanged();
					Invalidate();
					return;
				}
				cropStrategy = new FixedAspectRatioCropStrategy(value.Value);
				OnAspectRatioChanged();
				if (crop != null)
				{
					Rectangle containerRect = crop.VirtualizeRect(0, 0, bitmap.Width, bitmap.Height);
					Rectangle @virtual = ((FixedAspectRatioCropStrategy)cropStrategy).ConformCropRectangle(containerRect, crop.Virtual);
					if (@virtual.Right > containerRect.Right)
					{
						@virtual.X -= @virtual.Right - containerRect.Right;
					}
					if (@virtual.Bottom > containerRect.Bottom)
					{
						@virtual.Y -= @virtual.Bottom - containerRect.Bottom;
					}
					if (@virtual.Left < containerRect.Left)
					{
						@virtual.X += containerRect.Left - @virtual.Left;
					}
					if (@virtual.Top < containerRect.Top)
					{
						@virtual.Y += containerRect.Top - @virtual.Top;
					}
					crop.Virtual = @virtual;
					if (!cropStrategy.IsDragging)
					{
						cropStrategy.BeginDrag(crop.Virtual, new Point(crop.Virtual.Right, crop.Virtual.Bottom), AnchorStyles.Bottom | AnchorStyles.Right, crop.VirtualizeRect(0, 0, bitmap.Width, bitmap.Height));
						crop.Virtual = cropStrategy.GetNewBounds(new Point(crop.Virtual.Right, crop.Virtual.Bottom));
						Invalidate();
						Update();
						OnCropRectangleChanged();
						cropStrategy.EndDrag();
					}
				}
			}
		}

		public Bitmap Bitmap
		{
			get
			{
				return bitmap;
			}
			set
			{
				if (value != null)
				{
					NullAndDispose(ref crbNormal);
					NullAndDispose(ref crbGrayed);
				}
				bitmap = value;
				if (bitmap != null)
				{
					crbNormal = new CachedResizedBitmap(value, takeOwnership: false);
					crbGrayed = new CachedResizedBitmap(MakeGray(value), takeOwnership: true);
					crop = new DualRects(PointF.Empty, bitmap.Size);
					crop.Real = new Rectangle(bitmap.Width / 4, bitmap.Height / 4, Math.Max(1, bitmap.Width / 2), Math.Max(1, bitmap.Height / 2));
					OnCropRectangleChanged();
				}
				PerformLayout();
				Invalidate();
			}
		}

		public event EventHandler CropRectangleChanged;

		public event EventHandler AspectRatioChanged;

		public ImageCropControl()
		{
			SetStyle(ControlStyles.OptimizedDoubleBuffer, value: true);
			SetStyle(ControlStyles.AllPaintingInWmPaint, value: true);
			SetStyle(ControlStyles.ResizeRedraw, value: true);
			InitializeComponent();
			base.AccessibleName = "";
			base.AccessibleRole = AccessibleRole.Pane;
			base.TabStop = true;
		}

		private void OnCropRectangleChanged()
		{
			if (this.CropRectangleChanged != null)
			{
				this.CropRectangleChanged(this, EventArgs.Empty);
			}
		}

		private void OnAspectRatioChanged()
		{
			if (this.AspectRatioChanged != null)
			{
				this.AspectRatioChanged(this, EventArgs.Empty);
			}
		}

		public void Crop()
		{
			Bitmap bitmap = new Bitmap(this.bitmap, crop.Real.Size.Width, crop.Real.Size.Height);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.CompositingMode = CompositingMode.SourceCopy;
				graphics.DrawImage(this.bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height), crop.Real, GraphicsUnit.Pixel);
			}
			Bitmap = bitmap;
		}

		public Bitmap PreviewBitmap()
		{
			try
			{
				Bitmap bitmap = new Bitmap(this.bitmap, crop.Real.Size.Width, crop.Real.Size.Height);
				using (Graphics graphics = Graphics.FromImage(bitmap))
				{
					graphics.CompositingMode = CompositingMode.SourceCopy;
					graphics.DrawImage(this.bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height), crop.Real, GraphicsUnit.Pixel);
				}
				return bitmap;
			}
			catch (Exception)
			{
				return null;
			}
		}

		private void NullAndDispose<T>(ref T disposable) where T : IDisposable
		{
			IDisposable disposable2 = disposable;
			disposable = default(T);
			disposable2?.Dispose();
		}

		private Bitmap MakeGray(Bitmap orig)
		{
			Bitmap bitmap = new Bitmap(orig);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				using (Brush brush = new SolidBrush(Color.FromArgb(128, Color.Gray)))
				{
					graphics.FillRectangle(brush, 0, 0, bitmap.Width, bitmap.Height);
				}
			}
			return bitmap;
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			base.OnMouseDown(e);
			if (e.Button == MouseButtons.Left)
			{
				AnchorStyles anchorStyles = cropStrategy.HitTest(crop.Virtual, e.Location);
				if (anchorStyles != 0)
				{
					cropStrategy.BeginDrag(crop.Virtual, e.Location, anchorStyles, crop.VirtualizeRect(0, 0, bitmap.Width, bitmap.Height));
					base.Capture = true;
				}
			}
		}

		protected override void OnMouseUp(MouseEventArgs e)
		{
			base.OnMouseUp(e);
			if (cropStrategy.IsDragging && e.Button == MouseButtons.Left)
			{
				cropStrategy.EndDrag();
				base.Capture = false;
				OnCropRectangleChanged();
			}
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			base.OnMouseMove(e);
			if (cropStrategy.IsDragging)
			{
				Rectangle @virtual = crop.Virtual;
				crop.Virtual = cropStrategy.GetNewBounds(PointToClient(Control.MousePosition));
				InvalidateForRectChange(@virtual, crop.Virtual);
			}
			else if (e.Button == MouseButtons.None)
			{
				Cursor = ChooseCursor(crop.Virtual, e.Location);
			}
		}

		private void InvalidateForRectChange(Rectangle oldRect, Rectangle newRect)
		{
			int width = 10;
			InvalidateBorder(oldRect, width);
			InvalidateBorder(newRect, width);
			if (gridLines)
			{
				InvalidateGridlines(oldRect);
				InvalidateGridlines(newRect);
			}
			using (Region region = new Region(oldRect))
			{
				region.Xor(newRect);
				Invalidate(region);
			}
		}

		private void InvalidateBorder(Rectangle rect, int width)
		{
			rect.Inflate(width / 2, width / 2);
			using (Region region = new Region(rect))
			{
				rect.Inflate(-width, -width);
				region.Exclude(rect);
				Invalidate(region);
			}
		}

		private void InvalidateGridlines(Rectangle rect)
		{
			CalculateGridlines(rect, out var x, out var x2, out var y, out var y2);
			using (Region region = new Region())
			{
				region.MakeEmpty();
				region.Union(new Rectangle(x, rect.Top, 1, rect.Height));
				region.Union(new Rectangle(x2, rect.Top, 1, rect.Height));
				region.Union(new Rectangle(rect.Left, y, rect.Width, 1));
				region.Union(new Rectangle(rect.Left, y2, rect.Width, 1));
				Invalidate(region);
			}
		}

		private Cursor ChooseCursor(Rectangle sizeRect, Point point)
		{
			AnchorStyles anchorStyles = cropStrategy.HitTest(sizeRect, point);
			switch (anchorStyles)
			{
			case AnchorStyles.Left:
			case AnchorStyles.Right:
				return Cursors.SizeWE;
			case AnchorStyles.Top:
			case AnchorStyles.Bottom:
				return Cursors.SizeNS;
			case AnchorStyles.Top | AnchorStyles.Left:
			case AnchorStyles.Bottom | AnchorStyles.Right:
				return Cursors.SizeNWSE;
			case AnchorStyles.Bottom | AnchorStyles.Left:
			case AnchorStyles.Top | AnchorStyles.Right:
				return Cursors.SizeNESW;
			case AnchorStyles.None:
				return Cursors.Default;
			case AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right:
				return Cursors.SizeAll;
			default:
				Debug.Fail("Unexpected anchor: " + anchorStyles);
				return Cursors.Default;
			}
		}

		protected override void OnGotFocus(EventArgs e)
		{
			base.OnGotFocus(e);
			Invalidate();
		}

		protected override void OnLostFocus(EventArgs e)
		{
			base.OnLostFocus(e);
			Invalidate();
		}

		public bool ProcessCommandKey(ref Message msg, Keys keyData)
		{
			return ProcessCmdKey(ref msg, keyData);
		}

		protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
		{
			switch (keyData)
			{
			case Keys.Up:
			case Keys.Up | Keys.Control:
				return AdjustCropRectangle(0, -1, 0, 0);
			case Keys.Down:
			case Keys.Down | Keys.Control:
				return AdjustCropRectangle(0, 1, 0, 0);
			case Keys.Left:
			case Keys.Left | Keys.Control:
				return AdjustCropRectangle(-1, 0, 0, 0);
			case Keys.Right:
			case Keys.Right | Keys.Control:
				return AdjustCropRectangle(1, 0, 0, 0);
			case Keys.Left | Keys.Shift:
				return AdjustCropRectangle(0, 0, -1, 0);
			case Keys.Right | Keys.Shift:
				return AdjustCropRectangle(0, 0, 1, 0);
			case Keys.Up | Keys.Shift:
				return AdjustCropRectangle(0, 0, 0, -1);
			case Keys.Down | Keys.Shift:
				return AdjustCropRectangle(0, 0, 0, 1);
			default:
				return base.ProcessCmdKey(ref msg, keyData);
			}
		}

		private bool AdjustCropRectangle(int xOffset, int yOffset, int xGrow, int yGrow)
		{
			Rectangle @virtual = crop.Virtual;
			Rectangle rectangle = cropStrategy.AdjustRectangle(crop.VirtualizeRect(0, 0, bitmap.Width, bitmap.Height), @virtual, xOffset, yOffset, xGrow, yGrow);
			if (@virtual != rectangle)
			{
				crop.Virtual = rectangle;
				fireCropChangedOnKeyUp = true;
				InvalidateForRectChange(@virtual, rectangle);
			}
			return true;
		}

		protected override void OnKeyUp(KeyEventArgs e)
		{
			base.OnKeyUp(e);
			if (fireCropChangedOnKeyUp)
			{
				fireCropChangedOnKeyUp = false;
				OnCropRectangleChanged();
			}
		}

		protected override void OnLayout(LayoutEventArgs e)
		{
			if (bitmap != null)
			{
				float num = Math.Min((float)base.Width / (float)bitmap.Width, (float)base.Height / (float)bitmap.Height);
				Rectangle real = crop.Real;
				SizeF scale;
				PointF offset;
				if (num > 1f)
				{
					scale = new SizeF(1f, 1f);
					offset = new PointF((base.Width - bitmap.Width) / 2, (base.Height - bitmap.Height) / 2);
				}
				else
				{
					offset = Point.Empty;
					scale = new SizeF(num, num);
					offset.X = ((float)base.Width - (float)bitmap.Width * scale.Width) / 2f;
					offset.Y = ((float)base.Height - (float)bitmap.Height * scale.Height) / 2f;
				}
				crop = new DualRects(offset, scale);
				crop.Real = real;
				Size size = crop.VirtualizeRect(0, 0, bitmap.Width, bitmap.Height).Size;
				crbNormal.Resize(size);
				crbGrayed.Resize(size);
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			e.Graphics.InterpolationMode = InterpolationMode.Default;
			e.Graphics.SmoothingMode = SmoothingMode.HighSpeed;
			e.Graphics.CompositingMode = CompositingMode.SourceCopy;
			e.Graphics.CompositingQuality = CompositingQuality.HighSpeed;
			using (Brush brush = new SolidBrush(BackColor))
			{
				e.Graphics.FillRectangle(brush, base.ClientRectangle);
			}
			if (bitmap == null)
			{
				return;
			}
			Rectangle rect = crop.VirtualizeRect(0, 0, bitmap.Width, bitmap.Height);
			e.Graphics.DrawImage(crbGrayed.ResizedBitmap, rect);
			Rectangle @virtual = crop.Virtual;
			@virtual.Offset(-rect.X, -rect.Y);
			e.Graphics.DrawImage(crbNormal.ResizedBitmap, crop.Virtual, @virtual, GraphicsUnit.Pixel);
			e.Graphics.CompositingMode = CompositingMode.SourceOver;
			Rectangle virtual2 = crop.Virtual;
			virtual2.Width--;
			virtual2.Height--;
			using (Brush brush2 = new SolidBrush(Color.FromArgb(200, Color.White)))
			{
				using (Pen pen = new Pen(brush2, 1f))
				{
					e.Graphics.DrawRectangle(pen, virtual2);
				}
			}
			if (gridLines)
			{
				CalculateGridlines(crop.Virtual, out var x, out var x2, out var y, out var y2);
				using (Brush brush3 = new SolidBrush(Color.FromArgb(128, Color.Gray)))
				{
					using (Pen pen2 = new Pen(brush3, 1f))
					{
						e.Graphics.DrawLine(pen2, virtual2.Left, y, virtual2.Right, y);
						e.Graphics.DrawLine(pen2, virtual2.Left, y2, virtual2.Right, y2);
						e.Graphics.DrawLine(pen2, x, virtual2.Top, x, virtual2.Bottom);
						e.Graphics.DrawLine(pen2, x2, virtual2.Top, x2, virtual2.Bottom);
					}
				}
			}
			if (Focused)
			{
				Rectangle rectangle = virtual2;
				rectangle.Inflate(2, 2);
				ControlPaint.DrawFocusRectangle(e.Graphics, rectangle);
			}
			BoundsWithHandles boundsWithHandles = new BoundsWithHandles(!cropStrategy.AspectRatio.HasValue);
			boundsWithHandles.Bounds = virtual2;
			using (Pen pen3 = new Pen(SystemColors.ControlDarkDark, 1f))
			{
				Rectangle[] handles = boundsWithHandles.GetHandles();
				foreach (Rectangle rect2 in handles)
				{
					e.Graphics.FillRectangle(SystemBrushes.Window, rect2);
					e.Graphics.DrawRectangle(pen3, rect2);
				}
			}
		}

		private static void CalculateGridlines(Rectangle cropDrawRect, out int x1, out int x2, out int y1, out int y2)
		{
			int num = cropDrawRect.Height / 3;
			y1 = cropDrawRect.Top + num;
			y2 = cropDrawRect.Top + num * 2;
			int num2 = cropDrawRect.Width / 3;
			x1 = cropDrawRect.Left + num2;
			x2 = cropDrawRect.Left + num2 * 2;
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
			this.components = new System.ComponentModel.Container();
		}
	}
}
