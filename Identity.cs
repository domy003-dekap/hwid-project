using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace HwidChanger;

public static class Identity
{
	private const string REG_PATH = "Software\\HwidChanger";

	private const string REG_VALUE = "HardwareId";

	public static string GetHardwareId()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\HwidChanger");
			if (registryKey != null)
			{
				string text = registryKey.GetValue("HardwareId") as string;
				if (!string.IsNullOrEmpty(text) && text.Length == 64)
				{
					return text;
				}
			}
		}
		catch
		{
		}
		string text2 = ComputeHardwareIdWithRetry();
		PersistCache(text2);
		return text2;
	}

	private static void PersistCache(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return;
		}
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\HwidChanger");
			registryKey?.SetValue("HardwareId", id, RegistryValueKind.String);
		}
		catch
		{
		}
	}

	private static string ComputeHardwareIdWithRetry()
	{
		string text = null;
		string text2 = "";
		for (int i = 0; i < 3; i++)
		{
			string text3 = Wmi("SELECT UUID FROM Win32_ComputerSystemProduct", "UUID");
			string text4 = Wmi("SELECT SerialNumber FROM Win32_BaseBoard", "SerialNumber");
			string text5 = Wmi("SELECT Name FROM Win32_Processor", "Name");
			if (!string.IsNullOrEmpty(text5))
			{
				text2 = text5;
			}
			if (IsValidSmbiosUuid(text3))
			{
				return Sha256Hex(text3 + "|" + text4 + "|" + text5);
			}
			if (IsValidHardwareSerial(text4) && !string.IsNullOrEmpty(text5))
			{
				text = Sha256Hex(text4 + "|" + text5);
			}
			if (i < 2)
			{
				Thread.Sleep(800);
			}
		}
		if (text != null)
		{
			return text;
		}
		string text6 = SystemDiskHardwareSerial();
		string text7 = Wmi("SELECT SerialNumber FROM Win32_BIOS", "SerialNumber");
		if (IsValidHardwareSerial(text6))
		{
			string text8 = (IsValidHardwareSerial(text7) ? text7 : "");
			AppLog.Info("Identity: using v2 disk-serial fingerprint (placeholder SMBIOS/MB)");
			return Sha256Hex("v2|" + text6 + "|" + text8 + "|" + text2);
		}
		if (IsValidHardwareSerial(text7))
		{
			AppLog.Info("Identity: using v2b bios-serial fingerprint");
			return Sha256Hex("v2b|" + text7 + "|" + text2);
		}
		AppLog.Warn("Identity: all hardware sources were placeholders; generating unique random device ID");
		return Sha256Hex("rnd|" + Guid.NewGuid().ToString("N") + "|" + Guid.NewGuid().ToString("N"));
	}

	private static string SystemDiskHardwareSerial()
	{
		int num = DiskId.SystemDiskNumber();
		string text = "";
		try
		{
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT Index, SerialNumber, MediaType FROM Win32_DiskDrive");
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				string text2 = ((item["SerialNumber"] as string) ?? "").Trim();
				if (IsValidHardwareSerial(text2))
				{
					int num2;
					try
					{
						num2 = Convert.ToInt32(item["Index"], CultureInfo.InvariantCulture);
					}
					catch
					{
						num2 = -1;
					}
					if (num >= 0 && num2 == num)
					{
						return text2;
					}
					string text3 = ((item["MediaType"] as string) ?? "").ToLowerInvariant();
					if (string.IsNullOrEmpty(text) && (text3.Contains("fixed") || text3.Length == 0))
					{
						text = text2;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Diag.Record("DiskSerial", "Win32_DiskDrive", "exception: " + ex.Message);
		}
		return text;
	}

	private static string Sha256Hex(string source)
	{
		byte[] array;
		using (SHA256 sHA = SHA256.Create())
		{
			array = sHA.ComputeHash(Encoding.UTF8.GetBytes(source));
		}
		StringBuilder stringBuilder = new StringBuilder(64);
		for (int i = 0; i < array.Length; i++)
		{
			stringBuilder.Append(array[i].ToString("x2", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}

	public static bool IsValidSmbiosUuid(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		string text = s.Trim().ToUpperInvariant();
		if (text.Length < 16)
		{
			return false;
		}
		switch (text)
		{
		case "03000200-0400-0500-0006-000700080009":
		case "00020003-0004-0005-0006-000700080009":
		case "01020304-0506-0708-090A-0B0C0D0E0F10":
		case "03020100-0504-0706-0809-0A0B0C0D0E0F":
		case "11111111-2222-3333-4444-555555555555":
		case "FFFFFFFF-FFFF-FFFF-FFFF-FFFFFFFFFFFF":
		case "00000000-0000-0000-0000-000000000000":
			return false;
		default:
		{
			string text2 = text.Replace("-", "");
			if (text2.Length < 16)
			{
				return false;
			}
			HashSet<char> hashSet = new HashSet<char>();
			for (int i = 0; i < text2.Length; i++)
			{
				hashSet.Add(text2[i]);
			}
			if (hashSet.Count < 4)
			{
				return false;
			}
			return true;
		}
		}
	}

	public static bool IsValidHardwareSerial(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		string text = s.Trim();
		if (text.Length < 4)
		{
			return false;
		}
		string text2 = text.ToLowerInvariant();
		string[] array = new string[22]
		{
			"default string", "to be filled by o.e.m.", "to be filled by oem", "system serial number", "base board serial number", "chassis serial number", "not specified", "not applicable", "none", "n/a",
			"null", "unknown", "empty", "standard", "oem", "00000000", "123456789", "1234567890", "0123456789", "abcdef",
			"xxxxxxxx", "filled by"
		};
		foreach (string text3 in array)
		{
			if (text2 == text3 || text2.Contains(text3))
			{
				return false;
			}
		}
		HashSet<char> hashSet = new HashSet<char>();
		for (int j = 0; j < text2.Length; j++)
		{
			if (char.IsLetterOrDigit(text2[j]))
			{
				hashSet.Add(text2[j]);
			}
		}
		if (hashSet.Count < 3)
		{
			return false;
		}
		return true;
	}

	private static string Wmi(string query, string field)
	{
		try
		{
			using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher(query))
			{
				foreach (ManagementObject item in managementObjectSearcher.Get())
				{
					object obj = null;
					try
					{
						obj = item[field];
					}
					catch (Exception ex)
					{
						Diag.Record(field, query, "field_exception: " + ex.Message);
					}
					if (obj != null)
					{
						return obj.ToString().Trim();
					}
				}
			}
			Diag.Record(field, query, "no_result");
		}
		catch (Exception ex2)
		{
			Diag.Record(field, query, "exception: " + ex2.Message);
		}
		return "";
	}

	public static Dictionary<string, object> GetOsInfo()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		try
		{
			dictionary["windows_version"] = Environment.OSVersion.VersionString;
		}
		catch
		{
		}
		try
		{
			dictionary["locale"] = CultureInfo.CurrentCulture.Name;
		}
		catch
		{
		}
		try
		{
			dictionary["arch"] = (Environment.Is64BitOperatingSystem ? "x64" : "x86");
		}
		catch
		{
		}
		try
		{
			dictionary["client_version"] = "3.9.1";
		}
		catch
		{
		}
		return dictionary;
	}
}
