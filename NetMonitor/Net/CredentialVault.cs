using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace NetMonitor
{
	// Cuenta guardada: cifrada con una clave derivada del PIN y, en Windows, además ligada al usuario (DPAPI).
	internal static class CredentialVault
	{
		public const int MaxAttempts = 5;

		private class Entry
		{
			public string User { get; set; }
			public string Salt { get; set; }
			public string Vector { get; set; }
			public string Secret { get; set; }
			public string Check { get; set; }
			public bool Bound { get; set; }
			public int Failures { get; set; }
		}

		private static string FilePath { get { return Path.Combine(modCommon.CurrentDirectory, "Data", "cuenta.cfg"); } }

		public static bool Exists { get { return Load() != null; } }

		public static string User
		{
			get { Entry e = Load(); return e == null ? null : e.User; }
		}

		public static bool ValidPin(string pin)
		{
			return pin != null && pin.Length >= 4 && pin.Length <= 12 && pin.All(char.IsDigit);
		}

		private static Entry Load()
		{
			try { return File.Exists(FilePath) ? new JavaScriptSerializer().Deserialize<Entry>(File.ReadAllText(FilePath)) : null; }
			catch (Exception) { return null; }
		}

		private static void Store(Entry e)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
			File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(e));
		}

		public static void Delete()
		{
			_cached = null;
			if (File.Exists(FilePath)) File.Delete(FilePath);
		}

		// Contraseña descifrada, solo en memoria y solo mientras la reconexión automática está activa.
		// Nunca se escribe en disco; al cerrar la aplicación se pierde y hay que volver a escribir el PIN.
		private static string _cached;

		public static string Cached { get { return _cached; } }

		public static void Remember(string password) { _cached = password; }

		public static void Forget() { _cached = null; }

		private static byte[] Derive(string pin, byte[] salt)
		{
			using (Rfc2898DeriveBytes k = new Rfc2898DeriveBytes(pin, salt, 200000)) return k.GetBytes(64);
		}

		private static string Sign(byte[] key, Entry e)
		{
			using (HMACSHA256 h = new HMACSHA256(key.Skip(32).ToArray()))
			{
				return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(e.User + "|" + e.Vector + "|" + e.Secret)));
			}
		}

		public static void Save(string user, string password, string pin)
		{
			if (!ValidPin(pin)) throw new ArgumentException("El PIN debe tener de 4 a 12 números.");
			byte[] salt = new byte[16];
			using (RandomNumberGenerator r = RandomNumberGenerator.Create()) r.GetBytes(salt);
			byte[] key = Derive(pin, salt);
			Entry e = new Entry { User = user, Salt = Convert.ToBase64String(salt) };
			byte[] secret;
			using (Aes aes = Aes.Create())
			{
				aes.Key = key.Take(32).ToArray();
				aes.GenerateIV();
				e.Vector = Convert.ToBase64String(aes.IV);
				byte[] plain = Encoding.UTF8.GetBytes(password);
				using (ICryptoTransform t = aes.CreateEncryptor()) secret = t.TransformFinalBlock(plain, 0, plain.Length);
			}
			try
			{
				secret = ProtectedData.Protect(secret, salt, DataProtectionScope.CurrentUser);
				e.Bound = true;
			}
			catch (PlatformNotSupportedException) { }
			catch (CryptographicException) { }
			e.Secret = Convert.ToBase64String(secret);
			e.Check = Sign(key, e);
			Store(e);
		}

		public static string Open(string pin)
		{
			Entry e = Load();
			if (e == null) throw new InvalidOperationException("No hay ninguna cuenta guardada.");
			byte[] salt = Convert.FromBase64String(e.Salt);
			byte[] key = Derive(pin ?? "", salt);
			if (Sign(key, e) != e.Check)
			{
				if (++e.Failures >= MaxAttempts)
				{
					Delete();
					throw new InvalidOperationException("Demasiados intentos. Se borró la cuenta guardada.");
				}
				Store(e);
				throw new InvalidOperationException("PIN incorrecto. Quedan " + (MaxAttempts - e.Failures) + " intentos.");
			}
			byte[] secret = Convert.FromBase64String(e.Secret);
			if (e.Bound)
			{
				try { secret = ProtectedData.Unprotect(secret, salt, DataProtectionScope.CurrentUser); }
				catch (CryptographicException) { throw new InvalidOperationException("La cuenta se guardó con otro usuario o equipo de Windows. Bórrela y guárdela de nuevo."); }
			}
			if (e.Failures != 0)
			{
				e.Failures = 0;
				Store(e);
			}
			using (Aes aes = Aes.Create())
			{
				aes.Key = key.Take(32).ToArray();
				aes.IV = Convert.FromBase64String(e.Vector);
				using (ICryptoTransform t = aes.CreateDecryptor()) return Encoding.UTF8.GetString(t.TransformFinalBlock(secret, 0, secret.Length));
			}
		}
	}
}
