using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace HwidChanger;

public static class Hardware
{
	private static string _diskCache;

	private static string _gpuCache;

	private static string _biosCache;

	private static T RunWithTimeout<T>(Func<T> work, T fallback, int timeoutMs)
	{
		T result = fallback;
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				result = work();
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
		if (!thread.Join(timeoutMs))
		{
			try
			{
				thread.Abort();
			}
			catch
			{
			}
			return fallback;
		}
		return result;
	}

	public static string FormatHwidShort(HwidState st)
	{
		string s = st.machine_guid + "|" + st.product_id + "|" + st.computer_name + "|" + FirstMac(st);
		byte[] array;
		using (SHA256 sHA = SHA256.Create())
		{
			array = sHA.ComputeHash(Encoding.UTF8.GetBytes(s));
		}
		StringBuilder stringBuilder = new StringBuilder(34);
		for (int i = 0; i < 14; i++)
		{
			if (i > 0 && i % 2 == 0)
			{
				stringBuilder.Append('-');
			}
			stringBuilder.Append(array[i].ToString("X2"));
		}
		return stringBuilder.ToString();
	}

	public static string LivePrimaryMac()
	{
		try
		{
			NetworkInterface networkInterface = null;
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface2 in allNetworkInterfaces)
			{
				NetworkInterfaceType networkInterfaceType = networkInterface2.NetworkInterfaceType;
				if ((networkInterfaceType != NetworkInterfaceType.Ethernet && networkInterfaceType != NetworkInterfaceType.GigabitEthernet && networkInterfaceType != NetworkInterfaceType.Wireless80211) || Hwid.IsExcludedNicDesc(networkInterface2.Description, hasPhysicalFlag: true))
				{
					continue;
				}
				byte[] addressBytes = networkInterface2.GetPhysicalAddress().GetAddressBytes();
				if (addressBytes != null && addressBytes.Length == 6)
				{
					if (networkInterface2.OperationalStatus == OperationalStatus.Up)
					{
						networkInterface = networkInterface2;
						break;
					}
					if (networkInterface == null)
					{
						networkInterface = networkInterface2;
					}
				}
			}
			if (networkInterface == null)
			{
				return "";
			}
			byte[] addressBytes2 = networkInterface.GetPhysicalAddress().GetAddressBytes();
			if (addressBytes2 == null || addressBytes2.Length != 6)
			{
				return "";
			}
			StringBuilder stringBuilder = new StringBuilder(12);
			byte[] array = addressBytes2;
			foreach (byte b in array)
			{
				stringBuilder.Append(b.ToString("X2", CultureInfo.InvariantCulture));
			}
			return stringBuilder.ToString();
		}
		catch
		{
			return "";
		}
	}

	private static string FirstMac(HwidState st)
	{
		string text = LivePrimaryMac();
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (st.macs != null)
		{
			foreach (KeyValuePair<string, MacInfo> mac in st.macs)
			{
				if (mac.Value != null && !string.IsNullOrEmpty(mac.Value.network_address))
				{
					return mac.Value.network_address;
				}
			}
		}
		return "";
	}

	public static string MacShort(HwidState st)
	{
		string text = FirstMac(st);
		if (text.Length < 12)
		{
			return "—";
		}
		return $"{text.Substring(0, 2)}:{text.Substring(2, 2)}:{text.Substring(4, 2)}:...";
	}

	public static string DiskShort()
	{
		if (_diskCache != null)
		{
			return _diskCache;
		}
		string text = RunWithTimeout(delegate
		{
			using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT Model, Size FROM Win32_DiskDrive WHERE MediaType = 'Fixed hard disk media'"))
			{
				using ManagementObjectCollection.ManagementObjectEnumerator managementObjectEnumerator = managementObjectSearcher.Get().GetEnumerator();
				if (managementObjectEnumerator.MoveNext())
				{
					ManagementObject managementObject = (ManagementObject)managementObjectEnumerator.Current;
					string text2 = ((managementObject["Model"] as string) ?? "Disk").Trim();
					ulong num = 0uL;
					try
					{
						num = (ulong)managementObject["Size"];
					}
					catch
					{
					}
					string arg = ((num != 0) ? $"{Math.Round((double)num / 1024.0 / 1024.0 / 1024.0 / 1024.0, 1)}T" : "");
					string arg2 = "DISK";
					if (text2.IndexOf("WD", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						arg2 = "WD";
					}
					else if (text2.IndexOf("Samsung", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						arg2 = "SAM";
					}
					else if (text2.IndexOf("Seagate", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						arg2 = "ST";
					}
					else if (text2.IndexOf("Kingston", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						arg2 = "KGN";
					}
					else if (text2.IndexOf("Crucial", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						arg2 = "CR";
					}
					string arg3 = ((text2.IndexOf("NVMe", StringComparison.OrdinalIgnoreCase) >= 0) ? "NVMe" : "SSD");
					return $"{arg2}-{arg}-{arg3}";
				}
			}
			return "—";
		}, "—", 5000);
		if (text != null && text != "—")
		{
			_diskCache = text;
		}
		return text ?? "—";
	}

	public static string GpuShort()
	{
		if (_gpuCache != null)
		{
			return _gpuCache;
		}
		string text = RunWithTimeout(delegate
		{
			using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
			{
				using ManagementObjectCollection.ManagementObjectEnumerator managementObjectEnumerator = managementObjectSearcher.Get().GetEnumerator();
				if (managementObjectEnumerator.MoveNext())
				{
					string text2 = ((((ManagementObject)managementObjectEnumerator.Current)["Name"] as string) ?? "").Trim();
					string[] array = new string[6] { "NVIDIA GeForce ", "NVIDIA ", "AMD Radeon ", "AMD ", "Intel(R) ", "Intel " };
					foreach (string text3 in array)
					{
						if (text2.StartsWith(text3, StringComparison.OrdinalIgnoreCase))
						{
							text2 = text2.Substring(text3.Length);
							break;
						}
					}
					if (text2.Length > 16)
					{
						text2 = text2.Substring(0, 16);
					}
					return text2;
				}
			}
			return "—";
		}, "—", 5000);
		if (text != null && text != "—")
		{
			_gpuCache = text;
		}
		return text ?? "—";
	}

	public static string BiosShort()
	{
		if (_biosCache != null)
		{
			return _biosCache;
		}
		string text = RunWithTimeout(delegate
		{
			using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT BIOSVersion, SMBIOSBIOSVersion FROM Win32_BIOS"))
			{
				foreach (ManagementObject item in managementObjectSearcher.Get())
				{
					string text2 = item["SMBIOSBIOSVersion"] as string;
					if (string.IsNullOrEmpty(text2) && item["BIOSVersion"] is string[] array && array.Length != 0)
					{
						text2 = array[array.Length - 1];
					}
					if (!string.IsNullOrEmpty(text2))
					{
						string text3 = "BIOS";
						try
						{
							using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("System\\CurrentControlSet\\Control");
							if (registryKey != null && registryKey.GetValue("PEFirmwareType") as int? == 2)
							{
								text3 = "UEFI";
							}
						}
						catch
						{
						}
						if (text2.Length > 12)
						{
							text2 = text2.Substring(0, 12);
						}
						return text3 + " " + text2;
					}
				}
			}
			return "—";
		}, "—", 5000);
		if (text != null && text != "—")
		{
			_biosCache = text;
		}
		return text ?? "—";
	}
}
