using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NetMonitor
{
	public static class BlurExtentions
	{
		public enum AccentState
		{
			ACCENT_ENABLE_BLURBEHIND = 3
		}

		public struct AccentPolicy
		{
			public AccentState AccentState;

			public int AccentFlag;

			public int GradientColor;

			public int AnimationId;
		}

		public struct WindowCompositionAttributeData
		{
			public WindowCompositionAttribute Attribute;

			public IntPtr Data;

			public int SizeOfData;
		}

		public enum WindowCompositionAttribute
		{
			WCA_ACCENT_POLICY = 19
		}

		[DllImport("user32.dll")]
		public static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

		public static void EnableBlur(this Control @this)
		{
			AccentPolicy structure = default(AccentPolicy);
			structure.AccentState = AccentState.ACCENT_ENABLE_BLURBEHIND;
			int num = Marshal.SizeOf(structure);
			IntPtr intPtr = Marshal.AllocHGlobal(num);
			Marshal.StructureToPtr(structure, intPtr, fDeleteOld: false);
			WindowCompositionAttributeData data = default(WindowCompositionAttributeData);
			data.Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY;
			data.SizeOfData = num;
			data.Data = intPtr;
			SetWindowCompositionAttribute(@this.Handle, ref data);
			Marshal.FreeHGlobal(intPtr);
		}
	}
}
