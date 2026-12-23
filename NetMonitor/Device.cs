namespace NetMonitor
{
	public class Device
	{
		public string Name { get; set; }

		public string Ip { get; set; }

		public bool TCP { get; set; }

		public int Port { get; set; }

		public int Interval { get; set; }

		public string OpcionalLocation { get; set; }

		public int Orden { get; set; }

		public bool CircularAvatar { get; set; }

		public string Tipo { get; set; }

		public string Mac { get; set; }

		public bool Nuevo { get; set; }

		// Lugar elegido al arrastrar (orden manual).
		public int Pos { get; set; }

		// Qué hace el doble clic en este equipo: vacío = según su tipo; web, smb, rdp, winbox, app o none.
		public string Abrir { get; set; }
	}
}
