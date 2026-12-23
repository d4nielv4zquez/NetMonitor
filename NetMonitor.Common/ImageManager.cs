using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualBasic.CompilerServices;

namespace NetMonitor.Common
{
	public class ImageManager
	{
		public static Bitmap CaptureScreen()
		{
			Bitmap result = null;
			try
			{
				Rectangle bounds = Screen.GetBounds(Point.Empty);
				using (Bitmap bitmap = new Bitmap(bounds.Width, bounds.Height))
				{
					using (Graphics graphics = Graphics.FromImage(bitmap))
					{
						graphics.CopyFromScreen(Point.Empty, Point.Empty, bounds.Size);
					}
					result = bitmap;
				}
				return result;
			}
			catch (Exception ex)
			{
				ProjectData.SetProjectError(ex);
				Exception ex2 = ex;
				ProjectData.ClearProjectError();
				return result;
			}
		}

		public static Bitmap CreateLetterImage(string nickName = "")
		{
			Bitmap result = null;
			string text = "";
			try
			{
				int num = 0;
				if (num < nickName.Length)
				{
					text = nickName[num].ToString();
				}
				string text2 = text.ToUpper();
				int width = 1000;
				int height = 1000;
				Bitmap bitmap = new Bitmap(width, height);
				Font font = new Font("Arial", 600f);
				StringFormat format = new StringFormat
				{
					Alignment = StringAlignment.Center
				};
				Graphics graphics = Graphics.FromImage(bitmap);
				Brush brush = new SolidBrush(ColorTranslator.FromHtml(GetColorString(text2)));
				graphics.FillRectangle(brush, 0, 0, width, height);
				graphics.DrawString(text2, font, new SolidBrush(Color.White), 500f, 65f, format);
				result = bitmap;
			}
			catch (Exception projectError)
			{
				ProjectData.SetProjectError(projectError);
				ProjectData.ClearProjectError();
			}
			return result;
		}

		private static string GetColorString(string letter)
		{
			if (letter == "Q" || letter == "D" || letter == "B")
			{
				return "#5D4037";
			}
			if (letter == "W" || letter == "F" || letter == "N")
			{
				return "#689F38";
			}
			if (letter == "E" || letter == "G" || letter == "M")
			{
				return "#00897B";
			}
			if (letter == "R" || letter == "H" || letter == "1")
			{
				return "#039BE5";
			}
			if (letter == "T" || letter == "J" || letter == "2")
			{
				return "#F4511E";
			}
			if (letter == "Y" || letter == "K" || letter == "3")
			{
				return "#78909C";
			}
			if (letter == "U" || letter == "L" || letter == "4")
			{
				return "#E91E63";
			}
			if (letter == "I" || letter == "Ñ" || letter == "5")
			{
				return "#EF6C00";
			}
			if (letter == "O" || letter == "Z" || letter == "6")
			{
				return "#9C27B0";
			}
			if (letter == "P" || letter == "X" || letter == "7")
			{
				return "#3F51B5";
			}
			if (letter == "A" || letter == "C" || letter == "8")
			{
				return "#0097A7";
			}
			switch (letter)
			{
			default:
				if (!(letter == "0"))
				{
					return "#AB47BC";
				}
				goto case "S";
			case "S":
			case "V":
			case "9":
				return "#AB47BC";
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
				image = Resize((Bitmap)image, 1000, 1000);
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

		public static Image CropToCircleforChat(Image image, string Nick, string TEMP_PATH)
		{
			Image result = null;
			Bitmap bitmap = null;
			checked
			{
				try
				{
					if (image == null)
					{
						result = null;
					}
					else
					{
						int num = 42;
						bitmap = new Bitmap(image.Width, image.Height);
						using (Graphics graphics = Graphics.FromImage(bitmap))
						{
							graphics.Clear(Color.Transparent);
							graphics.SmoothingMode = SmoothingMode.HighQuality;
							graphics.CompositingQuality = CompositingQuality.HighQuality;
							graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
							using (Brush brush = new TextureBrush(image))
							{
								using (GraphicsPath graphicsPath = new GraphicsPath())
								{
									graphicsPath.AddArc(-1, -1, num, num, 180f, 90f);
									graphicsPath.AddArc(bitmap.Width - num, -1, num, num, 270f, 90f);
									graphicsPath.AddArc(bitmap.Width - num, bitmap.Height - num, num, num, 0f, 90f);
									graphicsPath.AddArc(-1, bitmap.Height - num, num, num, 90f, 90f);
									graphics.FillPath(brush, graphicsPath);
								}
							}
							result = bitmap;
						}
						bitmap.Save(Path.Combine(TEMP_PATH, Nick + ".png"), ImageFormat.Png);
					}
				}
				catch (Exception projectError)
				{
					ProjectData.SetProjectError(projectError);
					ProjectData.ClearProjectError();
				}
				return result;
			}
		}

		internal static byte[] ImageToBytes(Image image)
		{
			using (MemoryStream memoryStream = new MemoryStream())
			{
				image.Save(memoryStream, image.RawFormat);
				return memoryStream.ToArray();
			}
		}

		internal static Image ImageFromBytes(byte[] bytes)
		{
			MemoryStream stream = new MemoryStream(bytes);
			return Image.FromStream(stream);
		}

		public static Image IconFromFile(string filePath)
		{
			Image image;
			try
			{
				image = Icon.ExtractAssociatedIcon(filePath)?.ToBitmap();
			}
			catch
			{
				image = new Icon(SystemIcons.Application, 32, 32).ToBitmap();
			}
			return ResizeBitmap(image, 16, 16);
		}

		private static Bitmap ResizeBitmap(Image image, int width, int height)
		{
			Rectangle destRect = new Rectangle(0, 0, width, height);
			Bitmap bitmap = new Bitmap(width, height);
			bitmap.SetResolution(image.HorizontalResolution, image.VerticalResolution);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.CompositingMode = CompositingMode.SourceCopy;
				graphics.CompositingQuality = CompositingQuality.HighQuality;
				graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
				graphics.SmoothingMode = SmoothingMode.HighQuality;
				graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
				using (ImageAttributes imageAttributes = new ImageAttributes())
				{
					imageAttributes.SetWrapMode(WrapMode.TileFlipXY);
					graphics.DrawImage(image, destRect, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, imageAttributes);
					return bitmap;
				}
			}
		}

		public static Image ImageFromFile(string filePath)
		{
			Image result = null;
			try
			{
				Image image = Image.FromStream(new MemoryStream(File.ReadAllBytes(filePath)));
				result = new Bitmap(image, image.Size);
				return result;
			}
			catch (Exception ex)
			{
				ProjectData.SetProjectError(ex);
				Exception ex2 = ex;
				ProjectData.ClearProjectError();
				return result;
			}
		}

		public static Bitmap ChangeOpacity(Image img, float opacityvalue)
		{
			Bitmap result = null;
			try
			{
				Bitmap bitmap = new Bitmap(img.Width, img.Height);
				Graphics graphics = Graphics.FromImage(bitmap);
				ColorMatrix newColorMatrix = new ColorMatrix
				{
					Matrix33 = opacityvalue
				};
				ImageAttributes imageAttributes = new ImageAttributes();
				imageAttributes.SetColorMatrix(newColorMatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
				graphics.DrawImage(img, new Rectangle(0, 0, bitmap.Width, bitmap.Height), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, imageAttributes);
				graphics.Dispose();
				result = bitmap;
				return result;
			}
			catch (Exception ex)
			{
				ProjectData.SetProjectError(ex);
				Exception ex2 = ex;
				ProjectData.ClearProjectError();
				return result;
			}
		}

		public static void Resize(string sourcePath, int maxWidth, int maxHeight, string destPath)
		{
			try
			{
				Resize(new Bitmap(sourcePath), maxWidth, maxHeight, destPath);
			}
			catch (Exception ex)
			{
				ProjectData.SetProjectError(ex);
				Exception ex2 = ex;
				ProjectData.ClearProjectError();
			}
		}

		public static Bitmap Resize(Bitmap image, int maxWidth, int maxHeight)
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

		public static void Resize(Bitmap image, int maxWidth, int maxHeight, string destPath)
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
					bitmap.Save(destPath, encoderInfo, encoderParameters);
				}
				catch (Exception ex)
				{
					ProjectData.SetProjectError(ex);
					Exception ex2 = ex;
					ProjectData.ClearProjectError();
				}
			}
		}

		private static ImageCodecInfo GetEncoderInfo(ImageFormat format)
		{
			return ImageCodecInfo.GetImageDecoders().SingleOrDefault((ImageCodecInfo c) => c.FormatID == format.Guid);
		}

		public static Image ImageFromStream(string path)
		{
			if (!File.Exists(path))
			{
				return null;
			}
			return Image.FromStream(new MemoryStream(File.ReadAllBytes(path)));
		}

		public static bool IsValidImageExtension(string filePath)
		{
			bool result = false;
			try
			{
				if (!string.IsNullOrEmpty(filePath) && Path.HasExtension(filePath))
				{
					result = new string[5] { "jpg", "jpeg", "gif", "png", "bmp" }.Contains(Path.GetExtension(filePath).Substring(1).ToLower());
					return result;
				}
				result = false;
				return result;
			}
			catch (Exception ex)
			{
				ProjectData.SetProjectError(ex);
				Exception ex2 = ex;
				ProjectData.ClearProjectError();
				return result;
			}
		}
	}
}
