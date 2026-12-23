using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace NetMonitor
{
	// Reconoce los equipos por su MAC cuando cambian de IP.
	internal static class DeviceTracker
	{
		public static string Normalize(string mac)
		{
			string hex = Regex.Replace(mac ?? "", "[:\\-\\.\\s]", "").ToUpperInvariant();
			if (!Regex.IsMatch(hex, "^[0-9A-F]{12}$") || hex == "000000000000" || hex == "FFFFFFFFFFFF") return "";
			return string.Join(":", Enumerable.Range(0, 6).Select(i => hex.Substring(i * 2, 2)));
		}

		// candidates: IP donde respondió la MAC; alive: las que además contestan al ping.
		// Ante la duda (varias posibles) no se mueve nada.
		public static string PickNewIp(string current, bool currentWorks, IList<string> candidates, IList<string> alive)
		{
			if (candidates.Count == 0 || currentWorks && candidates.Contains(current)) return null;
			if (alive.Contains(current)) return null;
			string pick = alive.Count == 1 ? alive[0] : candidates.Count == 1 ? candidates[0] : null;
			return pick == current ? null : pick;
		}

		private static async Task<bool> Answers(string ip)
		{
			try
			{
				using (Ping ping = new Ping()) return (await ping.SendPingAsync(ip, 800)).Status == IPStatus.Success;
			}
			catch (Exception) { return false; }
		}

		// Devuelve los cambios aplicados, como texto para el aviso.
		public static async Task<List<string>> Follow(List<DeviceBox> boxes, List<SeenHost> found)
		{
			List<string> moves = new List<string>();
			// Una MAC repetida en la lista no permite saber cuál es cuál.
			foreach (var group in boxes.Where(b => Normalize(b.MAC).Length > 0).GroupBy(b => Normalize(b.MAC)).Where(g => g.Count() == 1).ToList())
			{
				DeviceBox box = group.First();
				string mac = group.Key, current = box.IpName;
				if (!NetworkWatcher.IsLan(current)) continue;
				List<string> candidates = found.Where(h => Normalize(h.Mac) == mac).Select(h => h.Ip).Distinct().ToList();
				if (candidates.Count == 0) continue;
				bool works = box.Status == ConnectionStatus.Online && box.ForeignMac == null;
				if (works && candidates.Contains(current)) continue;
				List<string> alive = new List<string>();
				foreach (string ip in candidates.Take(6))
				{
					if (await Answers(ip)) alive.Add(ip);
				}
				if (box.IsDisposed || box.IpName != current) continue;
				string next = PickNewIp(current, works, candidates, alive);
				if (next == null) continue;
				box.Relocate(next);
				moves.Add("«" + box.BoxName + "» cambió de IP: " + current + " → " + next);
			}
			return moves;
		}

		public static async Task<string> NameFor(string ip)
		{
			try
			{
				Task<IPHostEntry> lookup = Dns.GetHostEntryAsync(ip);
				if (await Task.WhenAny(lookup, Task.Delay(1500)) == lookup && lookup.Status == TaskStatus.RanToCompletion)
				{
					string name = lookup.Result.HostName;
					IPAddress parsed;
					if (!string.IsNullOrEmpty(name) && !IPAddress.TryParse(name, out parsed)) return name.Split('.')[0];
				}
				else
				{
					var ignored = lookup.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
				}
			}
			catch (Exception) { }
			return "Equipo " + ip.Substring(ip.LastIndexOf('.') + 1);
		}
	}
}
