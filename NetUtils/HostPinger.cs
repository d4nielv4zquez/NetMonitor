using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Timers;
using System.Xml;
using NetMonitor;

namespace NetUtils
{
	public class HostPinger
	{
		private class OnHostStatusChangeParams
		{
			public ConnectionStatus _oldState;

			public ConnectionStatus _newState;

			public OnHostStatusChangeParams(ConnectionStatus oldStatus, ConnectionStatus newStatus)
			{
				_oldState = oldStatus;
				_newState = newStatus;
			}
		}

		public delegate void AdditionalSettingsSave(XmlWriter writer);

		public const int NUMBER_OF_STATUSES = 4;

		private int _id;

		private static object _idLock = new object();

		private static int _nextID;

		private string _hostDescription = string.Empty;

		private int _continousPacketLost;

		private DateTime _statusReachedAt = DateTime.Now;

		private TimeSpan[] _statusDurations = new TimeSpan[4];

		private DateTime _startTime = DateTime.Now;

		private TimeSpan _totalTestDuration;

		public static readonly int DEFAULT_TTL = 32;

		private int _ttl = DEFAULT_TTL;

		public static readonly bool DEFALUT_FRAGMENT = false;

		private bool _dontFragment;

		public static int BUFFER_SIZE = 32;

		public static readonly int DEFAULT_TIMEOUT = 2000;

		private int _timeout = DEFAULT_TIMEOUT;

		public static readonly int DEFAULT_DNS_QUERY_INTERVAL = 60000;

		private int _dnsQueryInterval = DEFAULT_DNS_QUERY_INTERVAL;

		private byte[] _buffer = new byte[BUFFER_SIZE];

		private System.Timers.Timer _timer = new System.Timers.Timer();

		private Ping _pinger = new Ping();

		private PingOptions _pingerOptions = new PingOptions(DEFAULT_TTL, DEFALUT_FRAGMENT);

		private PingResultsBuffer _recentHistory = new PingResultsBuffer();

		private IPingLogger _logger;

		private bool _isRunning;

		private bool _pingScheduled;

		private DeviceBox device;

		private ConnectionStatus _status { get; set; }

		private int _sentPackets { get; set; }

		private int _receivedPackets { get; set; }

		private int _lostPackets { get; set; }

		private bool _lastPacketLost { get; set; }

		private int _consecutivePacketsLost { get; set; }

		private int _maxConsecutivePacketsLost { get; set; }

		private long _currentResponseTime { get; set; }

		private long _totalResponseTime { get; set; }

		private long _minResponseTime { get; set; } = long.MaxValue;


		private long _maxResponseTime { get; set; }

		public int ID => _id;

		public IPAddress HostIP { get; set; }

		public string HostName { get; set; }

		public string HostDescription
		{
			get
			{
				return _hostDescription;
			}
			set
			{
				_hostDescription = value;
			}
		}

		public ConnectionStatus Status
		{
			get
			{
				return (!_isRunning) ? ConnectionStatus.Offline : _status;
			}
			private set
			{
				if (_status != value)
				{
					DateTime now = DateTime.Now;
					TimeSpan timeSpan = now - _statusReachedAt;
					if (_isRunning)
					{
						_statusDurations[(int)_status] += timeSpan;
					}
					_statusReachedAt = now;
					ConnectionStatus status = _status;
					_status = value;
					ThreadPool.QueueUserWorkItem(RaiseOnStatusChange, new OnHostStatusChangeParams(status, _status));
				}
			}
		}

		public string StatusName
		{
			get
			{
				switch (Status)
				{
				case ConnectionStatus.Offline:
					return "Dead";
				case ConnectionStatus.Online:
					return "Alive";
				default:
					return "Unknown";
				}
			}
		}

		public int SentPackets => _sentPackets;

		public int ReceivedPackets => _receivedPackets;

		public float ReceivedPacketsPercent => (float)_receivedPackets / (float)_sentPackets * 100f;

		public int LostPackets => _lostPackets;

		public float LostPacketsPercent => (float)_lostPackets / (float)_sentPackets * 100f;

		public bool LastPacketLost => _lastPacketLost;

		public int ConsecutivePacketsLost => _consecutivePacketsLost;

		public int MaxConsecutivePacketsLost => _maxConsecutivePacketsLost;

		public int RecentlyReceivedPackets => _recentHistory.ReceivedCount;

		public float RecentlyReceivedPacketsPercent => _recentHistory.ReceivedCountPercent;

		public int RecentlyLostPackets => _recentHistory.LostCount;

		public float RecentlyLostPacketsPercent => _recentHistory.LostCountPercent;

		public long CurrentResponseTime => _currentResponseTime;

		public float AverageResponseTime => (_receivedPackets != 0) ? ((float)_totalResponseTime / (float)_receivedPackets) : 0f;

		public long MinResponseTime => _minResponseTime;

		public long MaxResponseTime => _maxResponseTime;

		public TimeSpan CurrentStatusDuration => DateTime.Now.Subtract(_statusReachedAt);

		public float HostAvailability
		{
			get
			{
				long num = _totalTestDuration.Ticks;
				long num2 = _statusDurations[1].Ticks;
				if (_isRunning)
				{
					DateTime now = DateTime.Now;
					num += now.Subtract(_startTime).Ticks;
					if (_status == ConnectionStatus.Online)
					{
						num2 += (now - _statusReachedAt).Ticks;
					}
				}
				return (float)((double)num2 / (double)num * 100.0);
			}
		}

		public TimeSpan CurrentTestDuration => _isRunning ? DateTime.Now.Subtract(_startTime) : new TimeSpan(0L);

		public TimeSpan TotalTestDuration => _isRunning ? (_totalTestDuration + DateTime.Now.Subtract(_startTime)) : _totalTestDuration;

		public int TTL
		{
			get
			{
				return _ttl;
			}
			set
			{
				if (value > 0 && value != _ttl)
				{
					_ttl = value;
					_pingerOptions.Ttl = value;
				}
			}
		}

		public bool DontFragment
		{
			get
			{
				return _dontFragment;
			}
			set
			{
				if (value != _dontFragment)
				{
					_dontFragment = value;
					_pingerOptions.DontFragment = value;
				}
			}
		}

		public int BufferSize
		{
			get
			{
				return BUFFER_SIZE;
			}
			set
			{
				if (value > 0)
				{
					BUFFER_SIZE = value;
					_buffer = new byte[value];
				}
			}
		}

		public int Timeout
		{
			get
			{
				return _timeout;
			}
			set
			{
				_timeout = value;
			}
		}

		public int DnsQueryInterval
		{
			get
			{
				return _dnsQueryInterval;
			}
			set
			{
				_dnsQueryInterval = value;
			}
		}

		public int RecentHisoryDepth
		{
			get
			{
				return _recentHistory.BufferSize;
			}
			set
			{
				_recentHistory.BufferSize = value;
			}
		}

		public IPingLogger Logger
		{
			get
			{
				return _logger;
			}
			set
			{
				_logger = value;
			}
		}

		public IPAddress RemoteAddress { get; set; }

		public bool IsRunning
		{
			get
			{
				return _isRunning;
			}
			set
			{
				if (value)
				{
					Start();
				}
				else
				{
					Stop();
				}
			}
		}

		public long RoundtripTime { get; private set; }

		public event OnPingDelegate OnPing;

		public event OnHostPingerCommandDelegate OnStartPinging;

		public event OnHostPingerCommandDelegate OnStopPinging;

		public event OnHostNameChangedDelegate OnHostNameChanged;

		private void AssignID()
		{
			lock (_idLock)
			{
				_id = _nextID++;
			}
		}

		private static void UpdateIDTrack(int id)
		{
			lock (_idLock)
			{
				if (_nextID <= id)
				{
					_nextID = id + 1;
				}
			}
		}

		public TimeSpan GetStatusDuration(ConnectionStatus status)
		{
			TimeSpan result = _statusDurations[(int)status];
			if (_status == status && _isRunning)
			{
				result += DateTime.Now - _statusReachedAt;
			}
			return result;
		}

		private void IncluyeLost()
		{
			_sentPackets++;
			_lostPackets++;
			_consecutivePacketsLost++;
			_lastPacketLost = true;
			if (_consecutivePacketsLost > _maxConsecutivePacketsLost)
			{
				_maxConsecutivePacketsLost = _consecutivePacketsLost;
			}
			_recentHistory.AddPingResult(received: false);
			Status = ConnectionStatus.Offline;
		}

		private void IncluyeReceived(long time)
		{
			RoundtripTime = time;
			_sentPackets++;
			_receivedPackets++;
			_consecutivePacketsLost = 0;
			_lastPacketLost = false;
			_recentHistory.AddPingResult(received: true);
			_totalResponseTime += time;
			_currentResponseTime = time;
			if (time > _maxResponseTime)
			{
				_maxResponseTime = time;
			}
			if (time < _minResponseTime)
			{
				_minResponseTime = time;
			}
			_continousPacketLost = 0;
			if (_status != 0)
			{
				Status = ConnectionStatus.Online;
			}
		}

		public void ClearStatistics(bool clearTimes)
		{
			_sentPackets = 0;
			_receivedPackets = 0;
			_lostPackets = 0;
			_currentResponseTime = 0L;
			_totalResponseTime = 0L;
			_minResponseTime = long.MaxValue;
			_maxResponseTime = 0L;
			_continousPacketLost = 0;
			_consecutivePacketsLost = 0;
			_maxConsecutivePacketsLost = 0;
			_lastPacketLost = false;
			_recentHistory.Clear();
			if (clearTimes)
			{
				_statusReachedAt = DateTime.Now;
				_startTime = DateTime.Now;
				for (int num = _statusDurations.Length - 1; num >= 0; num--)
				{
					_statusDurations[num] = new TimeSpan(0L);
				}
			}
		}

		private void RaiseOnPing()
		{
			if (this.OnPing != null)
			{
				this.OnPing(this);
			}
		}

		private void RaiseOnStatusChange(object param)
		{
			OnHostStatusChangeParams onHostStatusChangeParams = (OnHostStatusChangeParams)param;
		}

		private void RaiseOnStartPinging()
		{
			if (_logger != null)
			{
				_logger.LogStart(this);
			}
			if (this.OnStartPinging != null)
			{
				this.OnStartPinging(this);
			}
		}

		private void RaiseOnStopPinging()
		{
			if (_logger != null)
			{
				_logger.LogStop(this);
			}
			if (this.OnStopPinging != null)
			{
				this.OnStopPinging(this);
			}
		}

		private void RaiseOnHostNameChanged()
		{
			if (this.OnHostNameChanged != null)
			{
				this.OnHostNameChanged(this);
			}
		}

		public HostPinger(DeviceBox boxTool)
		{
			AssignID();
			device = boxTool;
			HostName = device.IpName;
			if (modCommon.IsValidIp(HostName))
			{
				HostIP = IPAddress.Parse(HostName);
				HostDescription = device.BoxName;
				Timeout = 2000;
				DnsQueryInterval = 60000;
				BufferSize = 32;
				RecentHisoryDepth = 100;
				TTL = 32;
				DontFragment = false;
				InitTimer();
			}
		}

		public HostPinger(IPAddress address)
		{
			AssignID();
			HostIP = address;
			InitTimer();
		}

		public HostPinger(string hostName, IPAddress address)
		{
			AssignID();
			HostIP = address;
			InitTimer();
		}

		private IPAddress GetHostIpByName(string name)
		{
			IPHostEntry hostEntry;
			try
			{
				hostEntry = Dns.GetHostEntry(HostName);
			}
			catch (Exception innerException)
			{
				throw new Exception("Error connecting DNS for " + HostName + " host", innerException);
			}
			if (hostEntry != null)
			{
				return hostEntry.AddressList[0];
			}
			throw new Exception("Cannot resolve host \"" + HostName + "\" IP by its name.");
		}

		private void InitTimer()
		{
			_timer.AutoReset = false;
			_timer.Elapsed += _timer_Elapsed;
		}

		private void _timer_Elapsed(object sender, ElapsedEventArgs e)
		{
			Pinger();
		}

		public void Start()
		{
			bool flag = false;
			if (!_isRunning)
			{
				_startTime = DateTime.Now;
				Status = ConnectionStatus.Offline;
				flag = (_isRunning = true);
				if (!_pingScheduled)
				{
					_pingScheduled = true;
					_timer.Interval = 1000.0;
					_timer.Start();
				}
			}
			if (flag)
			{
				RaiseOnStartPinging();
			}
		}

		public void Stop()
		{
			bool flag = false;
			if (_isRunning)
			{
				_continousPacketLost = 0;
				_totalTestDuration += DateTime.Now - _startTime;
				_isRunning = false;
				flag = true;
			}
			if (flag)
			{
				RaiseOnStopPinging();
			}
		}

		private void Pinger()
		{
			IPAddress.TryParse(device.IpName, out var address);
			HostIP = address;
			if (modCommon.IsCableConnected())
			{
				int result = 80;
				int.TryParse(device.Port, out result);
				if (device.isWeb && result != 80)
				{
					Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
					try
					{
						DateTime now = DateTime.Now;
						socket.Connect(HostIP, result);
						long time = (DateTime.Now - now).Milliseconds;
						IncluyeReceived(time);
					}
					catch
					{
						IncluyeLost();
					}
				}
				else
				{
					PingReply pingReply = _pinger.Send(HostIP, _timeout, _buffer, _pingerOptions);
					if (_isRunning)
					{
						if (pingReply.Status == IPStatus.Success)
						{
							IncluyeReceived(pingReply.RoundtripTime);
							RemoteAddress = pingReply.Address;
						}
						else
						{
							IncluyeLost();
						}
						_pingScheduled = true;
					}
					_pingScheduled = false;
				}
			}
			else
			{
				IncluyeLost();
			}
			RaiseOnPing();
			_timer.Interval = 1000.0;
			_timer.Start();
		}
	}
}
