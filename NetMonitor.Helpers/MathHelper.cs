using System;

namespace NetMonitor.Helpers
{
	public class MathHelper
	{
		private MathHelper()
		{
		}

		public static int HexToInt(char h)
		{
			if (h >= '0' && h <= '9')
			{
				return h - 48;
			}
			if (h >= 'a' && h <= 'f')
			{
				return h - 97 + 10;
			}
			if (h >= 'A' && h <= 'F')
			{
				return h - 65 + 10;
			}
			return -1;
		}

		public static int Clip(int value, int minimumValue, int maximumValue)
		{
			if (value < minimumValue)
			{
				return minimumValue;
			}
			if (value > maximumValue)
			{
				return maximumValue;
			}
			return value;
		}

		public static int Max(params int[] values)
		{
			if (values.Length == 0)
			{
				throw new ArgumentException("At least one value is required", "values");
			}
			int num = values[0];
			for (int i = 1; i < values.Length; i++)
			{
				num = Math.Max(num, values[i]);
			}
			return num;
		}

		public static int Min(params int[] values)
		{
			if (values.Length == 0)
			{
				throw new ArgumentException("At least one value is required", "values");
			}
			int num = values[0];
			for (int i = 1; i < values.Length; i++)
			{
				num = Math.Min(num, values[i]);
			}
			return num;
		}
	}
}
