using System;
using System.Drawing;

namespace NetMonitor.Common
{
	public struct PolarPoint
	{
		public double Angle;

		public double Radius;

		public PolarPoint(PointF p)
		{
			Angle = Math.Atan2(p.Y, p.X);
			Radius = Math.Sqrt(p.X * p.X + p.Y * p.Y);
		}

		public PointF ToPointF()
		{
			return new PointF((float)(Radius * Math.Cos(Angle)), (float)(Radius * Math.Sin(Angle)));
		}

		public static double ToRadians(double degrees)
		{
			return Math.PI / 180.0 * degrees;
		}

		public static double ToDegrees(double radians)
		{
			return radians * 180.0 / Math.PI;
		}
	}
}
