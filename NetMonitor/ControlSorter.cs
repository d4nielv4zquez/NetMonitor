using System.Collections.Generic;
using System.Windows.Forms;

namespace NetMonitor
{
	public class ControlSorter
	{
		private static Dictionary<int, List<Control>> Childs = new Dictionary<int, List<Control>>();

		public static List<Control> SortControls(Control Parent)
		{
			Childs.Clear();
			List<int> list = new List<int>();
			List<Control> list2 = new List<Control>();
			List<Control> list3 = new List<Control>();
			foreach (Control control in Parent.Controls)
			{
				list.Add(control.Location.Y);
				list3.Add(control);
			}
			list.Sort((int c1, int c2) => c1.CompareTo(c2));
			foreach (int Y in list)
			{
				List<Control> list4 = list3.FindAll((Control c) => c.Location.Y == Y);
				foreach (Control item in list4)
				{
					if (!list2.Contains(item))
					{
						list2.Add(item);
					}
				}
			}
			return list2;
		}
	}
}
