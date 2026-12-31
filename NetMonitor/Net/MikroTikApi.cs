using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace NetMonitor
{
	// Cliente mínimo de la API de RouterOS (puerto 8728, o 8729 con TLS).
	internal sealed class MikroTikApi : IDisposable
	{
		private TcpClient _client;
		private Stream _stream;

		public bool Connected { get { return _client != null && _client.Connected; } }

		// pinned: huella del certificado aceptado la primera vez (vacía = aceptar y devolverla).
		public void Connect(string host, int port, string user, string password, ref string pinned)
		{
			_client = new TcpClient();
			if (!_client.ConnectAsync(host, port).Wait(4000)) throw new IOException("El router no responde en " + host + ":" + port + ".");
			_client.ReceiveTimeout = _client.SendTimeout = 15000;
			_stream = _client.GetStream();
			if (port == 8729)
			{
				string expected = pinned ?? "", seen = "";
				SslStream ssl = new SslStream(_stream, false, (s, certificate, chain, errors) =>
				{
					// Los routers usan certificados propios: se recuerda el primero y se rechaza cualquier cambio.
					seen = certificate == null ? "" : new X509Certificate2(certificate).Thumbprint;
					return seen.Length > 0 && (expected.Length == 0 || expected == seen);
				});
				ssl.AuthenticateAsClient(host);
				_stream = ssl;
				pinned = seen;
			}
			List<Dictionary<string, string>> reply = Talk("/login", "=name=" + user, "=password=" + password);
			string challenge;
			if (reply.Count > 0 && reply[reply.Count - 1].TryGetValue("ret", out challenge))
			{
				// RouterOS anterior a 6.43: respuesta MD5 al reto.
				List<byte> data = new List<byte> { 0 };
				data.AddRange(Encoding.UTF8.GetBytes(password));
				for (int i = 0; i + 1 < challenge.Length; i += 2) data.Add(Convert.ToByte(challenge.Substring(i, 2), 16));
				using (MD5 md5 = MD5.Create())
					Talk("/login", "=name=" + user, "=response=00" + BitConverter.ToString(md5.ComputeHash(data.ToArray())).Replace("-", "").ToLowerInvariant());
			}
		}

		// Devuelve las filas (!re) y, al final, los datos de !done. Lanza si el router responde con error.
		public List<Dictionary<string, string>> Talk(params string[] words)
		{
			foreach (string w in words) Write(w);
			Write("");
			List<Dictionary<string, string>> rows = new List<Dictionary<string, string>>();
			string trap = null;
			System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
			while (true)
			{
				if (clock.Elapsed.TotalSeconds > 30) throw new IOException("El router tardó demasiado en responder.");
				string head = Read();
				if (head.Length == 0) continue;
				Dictionary<string, string> row = new Dictionary<string, string>();
				string word;
				while ((word = Read()).Length > 0)
				{
					if (word[0] != '=') continue;
					int eq = word.IndexOf('=', 1);
					if (eq > 0) row[word.Substring(1, eq - 1)] = word.Substring(eq + 1);
				}
				if (head == "!re") rows.Add(row);
				else if (head == "!trap") { string m; trap = row.TryGetValue("message", out m) ? m : "Error del router."; }
				else if (head == "!fatal") throw new IOException("El router cerró la sesión.");
				else if (head == "!done")
				{
					if (trap != null) throw new InvalidOperationException(trap);
					if (row.Count > 0) rows.Add(row);
					return rows;
				}
			}
		}

		private void Write(string word)
		{
			byte[] data = Encoding.UTF8.GetBytes(word);
			int n = data.Length;
			MemoryStream packet = new MemoryStream();
			if (n < 0x80) packet.WriteByte((byte)n);
			else if (n < 0x4000) { packet.WriteByte((byte)((n >> 8) | 0x80)); packet.WriteByte((byte)n); }
			else { packet.WriteByte((byte)((n >> 16) | 0xC0)); packet.WriteByte((byte)(n >> 8)); packet.WriteByte((byte)n); }
			packet.Write(data, 0, n);
			byte[] bytes = packet.ToArray();
			_stream.Write(bytes, 0, bytes.Length);
		}

		private int Byte()
		{
			int b = _stream.ReadByte();
			if (b < 0) throw new IOException("Se perdió la conexión con el router.");
			return b;
		}

		private string Read()
		{
			int first = Byte(), n;
			if ((first & 0x80) == 0) n = first;
			else if ((first & 0xC0) == 0x80) n = ((first & 0x3F) << 8) | Byte();
			else if ((first & 0xE0) == 0xC0) { n = (first & 0x1F) << 16; n |= Byte() << 8; n |= Byte(); }
			else throw new IOException("Respuesta no válida del router.");
			if (n > 65536) throw new IOException("Respuesta demasiado grande del router.");
			byte[] data = new byte[n];
			for (int done = 0; done < n;)
			{
				int got = _stream.Read(data, done, n - done);
				if (got <= 0) throw new IOException("Se perdió la conexión con el router.");
				done += got;
			}
			return Encoding.UTF8.GetString(data);
		}

		public void Dispose()
		{
			if (_stream != null) _stream.Dispose();
			if (_client != null) _client.Close();
			_stream = null;
			_client = null;
		}
	}
}
