using NetMonitor;

namespace NetUtils
{
	public delegate void OnHostStatusChangeDelegate(HostPinger host, ConnectionStatus oldStatus, ConnectionStatus newStatus);
}
