#define DEBUG
#define TRACE
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;

namespace NetMonitor.Common
{
	public class ImageHelper
	{
		public enum LOCATION
		{
			TOP_LEFT = 1,
			BOTTOM_LEFT,
			TOP_RIGHT,
			BOTTOM_RIGHT
		}

		public class ImageResizer
		{
			internal static void AdjustSizes(Bitmap bitmap, ref int xSize, ref int ySize)
			{
				if (xSize != 0 && ySize == 0)
				{
					ySize = Math.Abs(xSize * bitmap.Height / bitmap.Width);
				}
				else if (xSize == 0 && ySize != 0)
				{
					xSize = Math.Abs(ySize * bitmap.Width / bitmap.Height);
				}
				else if (xSize == 0 && ySize == 0)
				{
					xSize = bitmap.Width;
					ySize = bitmap.Height;
				}
			}

			private unsafe static Bitmap IndexedResize(Bitmap bitmap, int xSize, int ySize, ImageFormat format)
			{
				AdjustSizes(bitmap, ref xSize, ref ySize);
				Bitmap bitmap2 = new Bitmap(xSize, ySize, bitmap.PixelFormat);
				bitmap2.Palette = bitmap.Palette;
				int width = bitmap.Width;
				int height = bitmap.Height;
				int width2 = bitmap2.Width;
				int height2 = bitmap2.Height;
				switch (bitmap.PixelFormat)
				{
				case PixelFormat.Format1bppIndexed:
				case PixelFormat.Format4bppIndexed:
					throw new ArgumentException("Unsupported pixel format " + bitmap.PixelFormat);
				default:
					throw new ArgumentException("Unsupported pixel format " + bitmap.PixelFormat);
				case PixelFormat.Format8bppIndexed:
				{
					float num = (float)width / (float)width2;
					int num2 = (int)(num / 2f);
					float num3 = (float)height / (float)height2;
					int num4 = (int)(num3 / 2f);
					BitmapData bitmapData = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, bitmap.PixelFormat);
					try
					{
						BitmapData bitmapData2 = bitmap2.LockBits(new Rectangle(0, 0, width2, height2), ImageLockMode.WriteOnly, bitmap2.PixelFormat);
						try
						{
							byte* ptr = (byte*)bitmapData.Scan0.ToPointer();
							int stride = bitmapData.Stride;
							byte* ptr2 = (byte*)bitmapData2.Scan0.ToPointer();
							int stride2 = bitmapData2.Stride;
							for (int i = 0; i < height2; i++)
							{
								byte* ptr3 = ptr2 + i * stride2;
								byte* ptr4 = ptr + ((int)((float)i * num3) + num4) * stride + num2;
								for (int j = 0; j < width2; j++)
								{
									*(ptr3++) = ptr4[(int)((float)j * num)];
								}
							}
						}
						finally
						{
							bitmap2.UnlockBits(bitmapData2);
						}
					}
					finally
					{
						bitmap.UnlockBits(bitmapData);
					}
					MemoryStream memoryStream = new MemoryStream();
					bitmap2.Save(memoryStream, format);
					bitmap2.Dispose();
					memoryStream.Seek(0L, SeekOrigin.Begin);
					return new Bitmap(new MemoryStream(memoryStream.ToArray()));
				}
				}
			}

			private static void DoDrawImage(Graphics g, Bitmap bitmap, Rectangle destRect, Rectangle srcRect)
			{
				g.DrawImage(bitmap, destRect, srcRect, GraphicsUnit.Pixel);
			}

			private static Bitmap StandardResize(Bitmap bitmap, int xSize, int ySize)
			{
				AdjustSizes(bitmap, ref xSize, ref ySize);
				return new Bitmap(bitmap, xSize, ySize);
			}

			public static Size ScaledResize(Bitmap bitmap, Size maxSize)
			{
				double num = bitmap.Width;
				double num2 = bitmap.Height;
				if (num > (double)maxSize.Width)
				{
					double num3 = (double)maxSize.Width / (double)bitmap.Width;
					num = maxSize.Width;
					num2 = (int)(num2 * num3);
				}
				if (num2 > (double)maxSize.Height)
				{
					double num4 = (double)maxSize.Height / num2;
					num2 = maxSize.Height;
					num = (int)(num * num4);
				}
				return new Size((int)Math.Max(num, 1.0), (int)Math.Max(num2, 1.0));
			}

			public static Bitmap ResizeBitmap(Bitmap bitmap, int xSize, int ySize, ImageFormat format)
			{
				if (IsIndexedWithTransparency(bitmap, format))
				{
					try
					{
						return IndexedResize(bitmap, xSize, ySize, format);
					}
					catch (Exception ex)
					{
						Trace.Fail("An error while using the indexed image resize algorithm", ex.ToString());
					}
				}
				switch (bitmap.PixelFormat)
				{
				default:
					return StandardResize(bitmap, xSize, ySize);
				}
			}
		}

		internal class ImageSaver
		{
			private Bitmap bitmap;

			private ImageSaver(Bitmap image)
			{
				bitmap = image;
			}

			private void SaveJpeg(Stream stream, long jQuality, ImageFormat format)
			{
				ImageCodecInfo encoderInfo = GetEncoderInfo("image/jpeg");
				Encoder quality = Encoder.Quality;
				EncoderParameters encoderParameters = new EncoderParameters(1);
				EncoderParameter encoderParameter = new EncoderParameter(quality, jQuality);
				encoderParameters.Param[0] = encoderParameter;
				bitmap.Save(stream, encoderInfo, encoderParameters);
			}

			private ImageCodecInfo GetEncoderInfo(string mimeType)
			{
				ImageCodecInfo[] imageEncoders = ImageCodecInfo.GetImageEncoders();
				for (int i = 0; i < imageEncoders.Length; i++)
				{
					if (imageEncoders[i].MimeType.ToUpper(CultureInfo.InvariantCulture) == mimeType.ToUpper(CultureInfo.InvariantCulture))
					{
						return imageEncoders[i];
					}
				}
				return null;
			}
		}

		internal class ThumbMaker
		{
			private Bitmap scaledBitmap;

			private Bitmap bitmap;

			private ImageFormat targetImageFormat;

			internal ThumbMaker(Bitmap image, ImageFormat targetImageFormat)
			{
				bitmap = image;
				this.targetImageFormat = targetImageFormat;
			}

			private void Resize(int xSize, int ySize)
			{
				scaledBitmap = ImageResizer.ResizeBitmap(bitmap, xSize, ySize, targetImageFormat);
			}

			private void Save(string fileName, ImageFormat format)
			{
				scaledBitmap.Save(fileName, format);
			}

			private void Save(string fileName, long jQuality, ImageFormat format)
			{
				ImageCodecInfo encoderInfo = GetEncoderInfo("image/jpeg");
				Encoder quality = Encoder.Quality;
				EncoderParameters encoderParameters = new EncoderParameters(1);
				EncoderParameter encoderParameter = new EncoderParameter(quality, jQuality);
				encoderParameters.Param[0] = encoderParameter;
				scaledBitmap.Save(fileName, encoderInfo, encoderParameters);
			}

			private void Save(Stream stream, ImageFormat format)
			{
				scaledBitmap.Save(stream, format);
			}

			private void Save(Stream stream, long jQuality, ImageFormat format)
			{
				ImageCodecInfo encoderInfo = GetEncoderInfo("image/jpeg");
				Encoder quality = Encoder.Quality;
				EncoderParameters encoderParameters = new EncoderParameters(1);
				EncoderParameter encoderParameter = new EncoderParameter(quality, jQuality);
				encoderParameters.Param[0] = encoderParameter;
				scaledBitmap.Save(stream, encoderInfo, encoderParameters);
			}

			private ImageCodecInfo GetEncoderInfo(string mimeType)
			{
				ImageCodecInfo[] imageEncoders = ImageCodecInfo.GetImageEncoders();
				for (int i = 0; i < imageEncoders.Length; i++)
				{
					if (imageEncoders[i].MimeType.ToUpper(CultureInfo.InvariantCulture) == mimeType.ToUpper(CultureInfo.InvariantCulture))
					{
						return imageEncoders[i];
					}
				}
				return null;
			}

			internal void ResizeToJpeg(int xSize, int ySize, string fileName, ImageFilter imageFilter)
			{
				Resize(xSize, ySize);
				ApplyFilter(imageFilter);
				Save(fileName, ImageFormat.Jpeg);
			}

			internal void ResizeToJpeg(int xSize, int ySize, Stream stream, ImageFilter imageFilter)
			{
				Resize(xSize, ySize);
				ApplyFilter(imageFilter);
				Save(stream, ImageFormat.Jpeg);
			}

			internal void ResizeToJpeg(int xSize, int ySize, long jQuality, string fileName, ImageFilter imageFilter)
			{
				Resize(xSize, ySize);
				ApplyFilter(imageFilter);
				Save(fileName, jQuality, ImageFormat.Jpeg);
			}

			internal void ResizeToJpeg(int xSize, int ySize, long jQuality, Stream stream, ImageFilter imageFilter)
			{
				Resize(xSize, ySize);
				ApplyFilter(imageFilter);
				Save(stream, jQuality, ImageFormat.Jpeg);
			}

			internal void ResizeToBmp(int xSize, int ySize, Stream stream, ImageFilter imageFilter)
			{
				Resize(xSize, ySize);
				ApplyFilter(imageFilter);
				Save(stream, ImageFormat.Bmp);
			}

			internal void ResizeToGif(int xSize, int ySize, string fileName, ImageFilter imageFilter)
			{
				Resize(xSize, ySize);
				ApplyFilter(imageFilter);
				Save(fileName, ImageFormat.Gif);
			}

			internal void ResizeToGif(int xSize, int ySize, Stream stream, ImageFilter imageFilter)
			{
				Resize(xSize, ySize);
				ApplyFilter(imageFilter);
				Save(stream, ImageFormat.Gif);
			}

			internal void ResizeToPng(int xSize, int ySize, string fileName, ImageFilter imageFilter)
			{
				Resize(xSize, ySize);
				ApplyFilter(imageFilter);
				Save(fileName, ImageFormat.Png);
			}

			internal void ResizeToPng(int xSize, int ySize, Stream stream, ImageFilter imageFilter)
			{
				Resize(xSize, ySize);
				ApplyFilter(imageFilter);
				Save(stream, ImageFormat.Png);
			}

			private void ApplyFilter(ImageFilter imageFilter)
			{
				if (imageFilter != null)
				{
					scaledBitmap = imageFilter(scaledBitmap);
				}
			}
		}

		private const int JPEG_QUALITY = 93;

		private const string BMP = ".bmp";

		private const string GIF = ".gif";

		private const string JPG = ".jpg";

		private const string PNG = ".png";

		private const string ICO = ".ico";

		public static void OverlayBitmap(Bitmap bitmap, Bitmap overlay, LOCATION location)
		{
			Graphics graphics = Graphics.FromImage(bitmap);
			Rectangle rectangle;
			switch (location)
			{
			case LOCATION.TOP_LEFT:
				rectangle = new Rectangle(0, 0, overlay.Width, overlay.Height);
				break;
			case LOCATION.BOTTOM_LEFT:
				rectangle = new Rectangle(0, bitmap.Height - overlay.Height, overlay.Width, overlay.Height);
				break;
			case LOCATION.TOP_RIGHT:
				rectangle = new Rectangle(bitmap.Width - overlay.Width, 0, overlay.Width, overlay.Height);
				break;
			case LOCATION.BOTTOM_RIGHT:
				rectangle = new Rectangle(bitmap.Width - overlay.Width, bitmap.Height - overlay.Height, overlay.Width, overlay.Height);
				break;
			default:
				Debug.Fail("Unsupported location: " + location);
				rectangle = new Rectangle(0, 0, overlay.Width, overlay.Height);
				break;
			}
			graphics.DrawImageUnscaled(overlay, rectangle.Left, rectangle.Top);
		}

		public static void ApplyAlphaShift(Bitmap bitmap, double alphaPercentage)
		{
			for (int i = 0; i < bitmap.Height; i++)
			{
				for (int j = 0; j < bitmap.Width; j++)
				{
					Color pixel = bitmap.GetPixel(j, i);
					if (pixel.A > 0)
					{
						int val = (int)((double)(int)pixel.A * alphaPercentage);
						val = Math.Max(0, Math.Min(255, val));
						bitmap.SetPixel(j, i, Color.FromArgb(val, pixel));
					}
					else
					{
						bitmap.SetPixel(j, i, pixel);
					}
				}
			}
		}

		public static bool IsTransparentGif(string imagePath)
		{
			if (Path.GetExtension(imagePath).ToUpperInvariant() != ".GIF")
			{
				return false;
			}
			using (Bitmap bitmap = new Bitmap(imagePath))
			{
				return IsIndexedWithTransparency(bitmap, ImageFormat.Gif);
			}
		}

		public static bool IsAnimated(string imagePath)
		{
			if (Path.GetExtension(imagePath).ToUpperInvariant() != ".GIF")
			{
				return false;
			}
			using (Bitmap image = new Bitmap(imagePath))
			{
				return IsAnimated(image);
			}
		}

		public static bool IsAnimated(Image image)
		{
			return image.RawFormat.Guid == ImageFormat.Gif.Guid && image.GetFrameCount(FrameDimension.Time) > 1;
		}

		public static bool IsMetafile(string path)
		{
			string text = (Path.GetExtension(path) ?? "").ToUpperInvariant();
			string text2 = text;
			if (text2 == ".WMF" || text2 == ".EMF")
			{
				return true;
			}
			return false;
		}

		public static Image SafeFromFile(string path)
		{
			try
			{
				return Image.FromFile(path);
			}
			catch (OutOfMemoryException ex)
			{
				Debug.WriteLine("Invalid image file:" + ex);
				return null;
			}
			catch (Exception ex2)
			{
				Trace.Fail("Failed to load image:" + ex2);
				return null;
			}
		}

		public static Bitmap CreateResizedBitmap(Bitmap image, int width, int height, ImageFormat format)
		{
			return ImageResizer.ResizeBitmap(image, width, height, format);
		}

		public static Size SaveScaledThumbnailImage(int maxWidth, int maxHeight, Bitmap image, ImageFormat format, Stream thumbOut)
		{
			return SaveScaledThumbnailImage(maxWidth, maxHeight, image, format, thumbOut, null);
		}

		public static Size SaveScaledThumbnailImage(int maxWidth, int maxHeight, Bitmap image, ImageFormat format, Stream thumbOut, ImageFilter imageFilter)
		{
			float num = image.Width;
			float num2 = image.Height;
			float num3 = num / num2;
			float num4 = (float)maxWidth / (float)maxHeight;
			float num5;
			float num6;
			if (num3 >= num4)
			{
				num5 = maxWidth;
				num6 = num5 * num2 / num;
			}
			else
			{
				num6 = maxHeight;
				num5 = num6 * num / num2;
			}
			Size result = new Size((int)num5, (int)num6);
			SaveThumbnailImage(result.Width, result.Height, image, format, thumbOut, imageFilter);
			return result;
		}

		public static void SaveThumbnailImage(int width, int height, Bitmap image, ImageFormat newFormat, Stream thumbOut)
		{
			SaveThumbnailImage(width, height, image, newFormat, thumbOut, null);
		}

		public static void SaveThumbnailImage(int width, int height, Bitmap image, ImageFormat newFormat, Stream thumbOut, ImageFilter filter)
		{
			ThumbMaker thumbMaker = new ThumbMaker(image, newFormat);
			if (newFormat == ImageFormat.Jpeg)
			{
				thumbMaker.ResizeToJpeg(width, height, 93L, thumbOut, filter);
				return;
			}
			if (newFormat == ImageFormat.Gif)
			{
				thumbMaker.ResizeToGif(width, height, thumbOut, filter);
				return;
			}
			if (newFormat == ImageFormat.Png)
			{
				thumbMaker.ResizeToPng(width, height, thumbOut, filter);
				return;
			}
			if (newFormat == ImageFormat.Bmp)
			{
				thumbMaker.ResizeToBmp(width, height, thumbOut, filter);
				return;
			}
			throw new Exception("unsupported image format detected");
		}

		public static Bitmap RotateBitmap_NoPadding(Bitmap image, double degrees, Color? bgColor)
		{
			PointF[] array = new PointF[4]
			{
				new PointF(0f, 0f),
				new PointF(image.Width, 0f),
				new PointF(0f, image.Height),
				new PointF(image.Width, image.Height)
			};
			double num = PolarPoint.ToRadians(degrees);
			float num2 = 2.1474836E+09f;
			float num3 = 2.1474836E+09f;
			float num4 = -2.1474836E+09f;
			float num5 = -2.1474836E+09f;
			for (int i = 0; i < array.Length; i++)
			{
				PolarPoint polarPoint = new PolarPoint(array[i]);
				polarPoint.Angle += num;
				array[i] = polarPoint.ToPointF();
				num2 = Math.Min(num2, array[i].X);
				num3 = Math.Min(num3, array[i].Y);
				num4 = Math.Max(num4, array[i].X);
				num5 = Math.Max(num5, array[i].Y);
			}
			Size size = Size.Ceiling(new SizeF(num4 - num2, num5 - num3));
			Bitmap bitmap = new Bitmap(size.Width, size.Height);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.SmoothingMode = SmoothingMode.HighQuality;
				graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
				if (bgColor.HasValue && bgColor != Color.Transparent)
				{
					using (Brush brush = new SolidBrush(bgColor.Value))
					{
						graphics.FillRectangle(brush, 0, 0, size.Width, size.Height);
					}
				}
				graphics.TranslateTransform(0f - num2, 0f - num3);
				graphics.DrawImage(image, new PointF[3]
				{
					array[0],
					array[1],
					array[2]
				});
			}
			return bitmap;
		}

		private static bool IsIndexedWithTransparency(Bitmap bitmap, ImageFormat targetFormat)
		{
			if ((bitmap.PixelFormat & PixelFormat.Indexed) != PixelFormat.Indexed)
			{
				return false;
			}
			if (bitmap.PixelFormat == PixelFormat.Format1bppIndexed)
			{
				return false;
			}
			if (targetFormat.Equals(ImageFormat.Png))
			{
				return false;
			}
			Color[] entries = bitmap.Palette.Entries;
			foreach (Color color in entries)
			{
				if (color.A == 0)
				{
					return true;
				}
			}
			return false;
		}

		public static void GetImageFormat(string srcFileName, out string extension, out ImageFormat imageFormat)
		{
			extension = Path.GetExtension(srcFileName).ToLower(CultureInfo.InvariantCulture);
			if (extension == ".jpg" || extension == ".jpeg")
			{
				imageFormat = ImageFormat.Jpeg;
				extension = ".jpg";
			}
			else if (extension == ".gif")
			{
				imageFormat = ImageFormat.Gif;
			}
			else
			{
				imageFormat = ImageFormat.Png;
				extension = ".png";
			}
		}

		public static Bitmap CropBitmap(Bitmap bitmap, Rectangle rectangle)
		{
			Bitmap bitmap2 = new Bitmap(rectangle.Width, rectangle.Height, PixelFormat.Format32bppArgb);
			using (Graphics graphics = Graphics.FromImage(bitmap2))
			{
				graphics.DrawImage(bitmap, new Rectangle(0, 0, bitmap2.Width, bitmap2.Height), rectangle, GraphicsUnit.Pixel);
			}
			return bitmap2;
		}
	}
}
