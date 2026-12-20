using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace HwidChanger;

public static class Hwid
{
	private const string PATH_CRYPTO = "SOFTWARE\\Microsoft\\Cryptography";

	private const string PATH_IDCONFIGDB = "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB";

	private const string PATH_HW_PROFILES = "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles";

	private const string PATH_HW_PROFILE = "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\0001";

	private const string PATH_WINNT = "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion";

	private const string PATH_SQM = "SOFTWARE\\Microsoft\\SQMClient";

	private const string PATH_WUPDATE = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\WindowsUpdate";

	private const string PATH_COMPNAME = "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ComputerName";

	private const string PATH_ACTIVE_COMPNAME = "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ActiveComputerName";

	private const string PATH_TCPIP_PARAMS = "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters";

	private const string PATH_NET_CLASS = "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}";

	private static readonly Random _rng = new Random((Environment.TickCount * 31) ^ Guid.NewGuid().GetHashCode());

	private static readonly RNGCryptoServiceProvider _crng = new RNGCryptoServiceProvider();

	public const int SNAPSHOT_SCHEMA = 2;

	public static volatile bool LastWriteHadDiskError;

	public static int LastDiskIdsChanged;

	public static int LastDiskIdsRolledBack;

	private static string ResolveHwProfilePath()
	{
		try
		{
			using RegistryKey registryKey = OpenHklm();
			using (RegistryKey registryKey2 = registryKey.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\IDConfigDB"))
			{
				if (registryKey2 != null)
				{
					object value = registryKey2.GetValue("CurrentConfig");
					if (value != null)
					{
						int num = Convert.ToInt32(value, CultureInfo.InvariantCulture);
						if (num > 0)
						{
							string text = "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\" + num.ToString("D4", CultureInfo.InvariantCulture);
							using RegistryKey registryKey3 = registryKey.OpenSubKey(text);
							if (registryKey3 != null)
							{
								return text;
							}
						}
					}
				}
			}
			using (RegistryKey registryKey4 = registryKey.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\0001"))
			{
				if (registryKey4 != null)
				{
					return "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\0001";
				}
			}
			using RegistryKey registryKey5 = registryKey.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles");
			if (registryKey5 != null)
			{
				string[] subKeyNames = registryKey5.GetSubKeyNames();
				foreach (string text2 in subKeyNames)
				{
					if (!(text2 == "0000") && int.TryParse(text2, NumberStyles.Integer, CultureInfo.InvariantCulture, out var _))
					{
						return "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\" + text2;
					}
				}
			}
		}
		catch
		{
		}
		return "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\0001";
	}

	public static bool IsAdmin()
	{
		try
		{
			using WindowsIdentity ntIdentity = WindowsIdentity.GetCurrent();
			return new WindowsPrincipal(ntIdentity).IsInRole(WindowsBuiltInRole.Administrator);
		}
		catch
		{
			return false;
		}
	}

	public static string RandGuid()
	{
		return Guid.NewGuid().ToString();
	}

	public static string RandGuidBracedUpper()
	{
		return "{" + Guid.NewGuid().ToString().ToUpperInvariant() + "}";
	}

	public static string RandDigits(int n)
	{
		StringBuilder stringBuilder = new StringBuilder(n);
		for (int i = 0; i < n; i++)
		{
			stringBuilder.Append(_rng.Next(10));
		}
		return stringBuilder.ToString();
	}

	public static string RandHex(int n)
	{
		StringBuilder stringBuilder = new StringBuilder(n);
		for (int i = 0; i < n; i++)
		{
			stringBuilder.Append("0123456789ABCDEF"[_rng.Next(16)]);
		}
		return stringBuilder.ToString();
	}

	public static string RandProductId()
	{
		return RandDigits(5) + "-" + RandDigits(3) + "-" + RandDigits(7) + "-" + RandDigits(5);
	}

	public static string RandComputerName()
	{
		return "DESKTOP-" + RandHex(7);
	}

	public static string RandMac()
	{
		byte[] array = new byte[4] { 2, 6, 10, 14 };
		byte[] array2 = new byte[6]
		{
			array[_rng.Next(array.Length)],
			0,
			0,
			0,
			0,
			0
		};
		for (int i = 1; i < 6; i++)
		{
			array2[i] = (byte)_rng.Next(256);
		}
		StringBuilder stringBuilder = new StringBuilder(12);
		byte[] array3 = array2;
		foreach (byte b in array3)
		{
			stringBuilder.Append(b.ToString("X2", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}

	public static byte[] RandBytes(int n)
	{
		byte[] array = new byte[n];
		_crng.GetBytes(array);
		return array;
	}

	private static RegistryKey OpenHklm()
	{
		return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
	}

	public static string CleanStr(string s)
	{
		if (s == null)
		{
			return null;
		}
		if (s.IndexOf('\0') < 0)
		{
			return s;
		}
		return s.Replace("\0", "");
	}

	private static object RegGet(string path, string name)
	{
		try
		{
			using RegistryKey registryKey = OpenHklm();
			using RegistryKey registryKey2 = registryKey.OpenSubKey(path);
			if (registryKey2 == null)
			{
				Diag.Record(name, "HKLM\\" + path, "key_missing");
				return null;
			}
			object value = registryKey2.GetValue(name);
			if (value == null)
			{
				Diag.Record(name, "HKLM\\" + path, "value_missing");
			}
			if (value is string)
			{
				return CleanStr((string)value);
			}
			return value;
		}
		catch (Exception ex)
		{
			Diag.Record(name, "HKLM\\" + path, "exception: " + ex.Message);
			return null;
		}
	}

	private static bool RegSet(string path, string name, object value, RegistryValueKind kind)
	{
		try
		{
			using RegistryKey registryKey = OpenHklm();
			using RegistryKey registryKey2 = registryKey.OpenSubKey(path, writable: true);
			if (registryKey2 == null)
			{
				Diag.Record(name, "HKLM\\" + path, "write_key_missing");
				return false;
			}
			registryKey2.SetValue(name, value, kind);
			return true;
		}
		catch (Exception ex)
		{
			Diag.Record(name, "HKLM\\" + path, "write_failed: " + ex.Message);
			return false;
		}
	}

	private static bool RegDeleteValue(string path, string name)
	{
		try
		{
			using RegistryKey registryKey = OpenHklm();
			using RegistryKey registryKey2 = registryKey.OpenSubKey(path, writable: true);
			if (registryKey2 == null)
			{
				Diag.Record(name, "HKLM\\" + path, "delete_key_missing");
				return false;
			}
			registryKey2.DeleteValue(name, throwOnMissingValue: false);
			return true;
		}
		catch (Exception ex)
		{
			Diag.Record(name, "HKLM\\" + path, "delete_failed: " + ex.Message);
			return false;
		}
	}

	private static string FsType(string drive)
	{
		StringBuilder stringBuilder = new StringBuilder(64);
		StringBuilder stringBuilder2 = new StringBuilder(64);
		if (Native.GetVolumeInformation(drive + "\\", stringBuilder, (uint)stringBuilder.Capacity, out var _, out var _, out var _, stringBuilder2, (uint)stringBuilder2.Capacity))
		{
			return stringBuilder2.ToString();
		}
		return "";
	}

	private static int VolumeSectorSize(IntPtr h)
	{
		byte[] array = new byte[24];
		if (Native.DeviceIoControl(h, 458752u, IntPtr.Zero, 0u, array, (uint)array.Length, out var lpBytesReturned, IntPtr.Zero) && lpBytesReturned >= 24)
		{
			int num = BitConverter.ToInt32(array, 20);
			if (num == 512 || num == 4096)
			{
				return num;
			}
		}
		return 512;
	}

	private static bool IsNtfsBootSector(byte[] buf)
	{
		if (buf != null && buf.Length >= 80 && buf[3] == 78 && buf[4] == 84 && buf[5] == 70)
		{
			return buf[6] == 83;
		}
		return false;
	}

	public static byte[] ReadVolumeBpbSerial(string letter)
	{
		string text = letter + ":";
		string text2 = FsType(text);
		if (!text2.Equals("NTFS", StringComparison.OrdinalIgnoreCase))
		{
			Diag.Record("volume_serial", text, string.IsNullOrEmpty(text2) ? "fs_unknown" : ("not_ntfs:" + text2));
			return null;
		}
		IntPtr intPtr = Native.CreateFile("\\\\.\\" + text, 2147483648u, 3u, IntPtr.Zero, 3u, 0u, IntPtr.Zero);
		if (intPtr == Native.INVALID_HANDLE_VALUE)
		{
			Diag.Record("volume_serial", text, "read_open_win32_" + Marshal.GetLastWin32Error());
			return null;
		}
		try
		{
			int num = VolumeSectorSize(intPtr);
			byte[] array = new byte[num];
			if (!Native.ReadFile(intPtr, array, (uint)num, out var lpNumberOfBytesRead, IntPtr.Zero) || lpNumberOfBytesRead < 512)
			{
				Diag.Record("volume_serial", text, "read_sector_win32_" + Marshal.GetLastWin32Error());
				return null;
			}
			if (!IsNtfsBootSector(array))
			{
				Diag.Record("volume_serial", text, "bad_ntfs_oem");
				return null;
			}
			byte[] array2 = new byte[8];
			Buffer.BlockCopy(array, 72, array2, 0, 8);
			return array2;
		}
		finally
		{
			Native.CloseHandle(intPtr);
		}
	}

	public static bool WriteVolumeBpbSerial(string letter, byte[] serial)
	{
		if (serial == null || serial.Length != 8)
		{
			throw new ArgumentException("serial must be 8 bytes");
		}
		string text = letter + ":";
		string text2 = FsType(text);
		if (!text2.Equals("NTFS", StringComparison.OrdinalIgnoreCase))
		{
			Diag.Record("volume_serial", text, "write_skip_" + (string.IsNullOrEmpty(text2) ? "unknown" : text2));
			return false;
		}
		IntPtr intPtr = Native.CreateFile("\\\\.\\" + text, 3221225472u, 3u, IntPtr.Zero, 3u, 2147483648u, IntPtr.Zero);
		if (intPtr == Native.INVALID_HANDLE_VALUE)
		{
			Diag.Record("volume_serial", text, "write_open_win32_" + Marshal.GetLastWin32Error());
			return false;
		}
		bool flag = false;
		try
		{
			flag = Native.DeviceIoControl(intPtr, 589848u, IntPtr.Zero, 0u, IntPtr.Zero, 0u, out var _, IntPtr.Zero);
			int num = VolumeSectorSize(intPtr);
			byte[] array = new byte[num];
			if (!Native.ReadFile(intPtr, array, (uint)num, out var lpNumberOfBytesRead, IntPtr.Zero) || lpNumberOfBytesRead < 512)
			{
				Diag.Record("volume_serial", text, "write_read_win32_" + Marshal.GetLastWin32Error());
				return false;
			}
			if (!IsNtfsBootSector(array))
			{
				Diag.Record("volume_serial", text, "write_bad_ntfs_oem");
				return false;
			}
			bool flag2 = true;
			for (int i = 0; i < 8; i++)
			{
				if (array[72 + i] != serial[i])
				{
					flag2 = false;
					break;
				}
			}
			if (flag2)
			{
				return true;
			}
			Buffer.BlockCopy(serial, 0, array, 72, 8);
			Native.SetFilePointerEx(intPtr, 0L, out var lpNewFilePointer, 0u);
			if (!Native.WriteFile(intPtr, array, (uint)num, out var lpNumberOfBytesWritten, IntPtr.Zero) || lpNumberOfBytesWritten != (uint)num)
			{
				Diag.Record("volume_serial", text, "write_sector_win32_" + Marshal.GetLastWin32Error() + (flag ? "_locked" : "_unlocked"));
				return false;
			}
			Native.FlushFileBuffers(intPtr);
			Native.SetFilePointerEx(intPtr, 0L, out lpNewFilePointer, 0u);
			byte[] array2 = new byte[num];
			if (!Native.ReadFile(intPtr, array2, (uint)num, out var lpNumberOfBytesRead2, IntPtr.Zero) || lpNumberOfBytesRead2 < 512)
			{
				Diag.Record("volume_serial", text, "verify_read_failed");
				return false;
			}
			for (int j = 0; j < 8; j++)
			{
				if (array2[72 + j] != serial[j])
				{
					Diag.Record("volume_serial", text, "verify_mismatch");
					return false;
				}
			}
			return true;
		}
		finally
		{
			if (flag)
			{
				Native.DeviceIoControl(intPtr, 589852u, IntPtr.Zero, 0u, IntPtr.Zero, 0u, out var _, IntPtr.Zero);
			}
			Native.CloseHandle(intPtr);
		}
	}

	public static List<string> ListFixedDrives()
	{
		List<string> list = new List<string>();
		for (char c = 'A'; c <= 'Z'; c = (char)(c + 1))
		{
			if (Native.GetDriveType(c + ":\\") == 3)
			{
				list.Add(c.ToString());
			}
		}
		return list;
	}

	public static bool IsExcludedNicDesc(string desc, bool hasPhysicalFlag)
	{
		if (string.IsNullOrEmpty(desc))
		{
			return true;
		}
		string text = desc.ToLowerInvariant();
		string[] array = new string[35]
		{
			"virtual", "loopback", "tap-", "wintun", "wireguard", "tailscale", "zerotier", "radmin", "hamachi", "openvpn",
			"nordlynx", "bluetooth", "ras async", "wan miniport", "vmware", "virtualbox", "hyper-v", "vethernet", "wsl", "docker",
			"cloudflare", "warp", "amnezia", "mullvad", "proton", "outline", "clash", "sing-box", "adguard", "kernel debug",
			"teredo", "isatap", "6to4", "npcap", "ndiswan"
		};
		foreach (string value in array)
		{
			if (text.Contains(value))
			{
				return true;
			}
		}
		if (!hasPhysicalFlag && text.Contains("miniport"))
		{
			return true;
		}
		return false;
	}

	public static Dictionary<string, MacInfo> ReadMacs()
	{
		Dictionary<string, MacInfo> dictionary = new Dictionary<string, MacInfo>();
		try
		{
			using RegistryKey registryKey = OpenHklm();
			using RegistryKey registryKey2 = registryKey.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}");
			if (registryKey2 == null)
			{
				Diag.Record("macs", "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}", "key_missing");
				return dictionary;
			}
			string[] subKeyNames = registryKey2.GetSubKeyNames();
			foreach (string text in subKeyNames)
			{
				if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var _))
				{
					continue;
				}
				using RegistryKey registryKey3 = registryKey2.OpenSubKey(text);
				if (registryKey3 == null)
				{
					continue;
				}
				string text2 = CleanStr(registryKey3.GetValue("DriverDesc") as string) ?? "";
				bool hasPhysicalFlag;
				if (!string.IsNullOrEmpty(text2))
				{
					hasPhysicalFlag = false;
					object value = registryKey3.GetValue("Characteristics");
					if (value == null)
					{
						goto IL_00e4;
					}
					int num;
					try
					{
						num = Convert.ToInt32(value, CultureInfo.InvariantCulture);
					}
					catch
					{
						num = 0;
					}
					if ((num & 1) == 0 && (num & 4) != 0)
					{
						hasPhysicalFlag = true;
						goto IL_00e4;
					}
				}
				goto end_IL_006b;
				IL_00e4:
				if (!IsExcludedNicDesc(text2, hasPhysicalFlag))
				{
					MacInfo macInfo = new MacInfo();
					macInfo.desc = text2;
					macInfo.network_address = CleanStr(registryKey3.GetValue("NetworkAddress") as string);
					dictionary[text] = macInfo;
				}
				end_IL_006b:;
			}
		}
		catch (Exception ex)
		{
			Diag.Record("macs", "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}", "exception: " + ex.Message);
		}
		if (dictionary.Count == 0)
		{
			Diag.Record("macs", "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}", "no_physical_adapters");
		}
		return dictionary;
	}

	public static Dictionary<string, string> ReadVolumesState()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (string item in ListFixedDrives())
		{
			byte[] array = ReadVolumeBpbSerial(item);
			if (array != null)
			{
				dictionary[item] = ToHex(array);
			}
		}
		return dictionary;
	}

	public static HwidState ReadState()
	{
		return ReadState(includeDiskIds: false);
	}

	public static HwidState ReadState(bool includeDiskIds)
	{
		HwidState obj = new HwidState
		{
			captured_at = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
			machine_guid = (RegGet("SOFTWARE\\Microsoft\\Cryptography", "MachineGuid") as string),
			hw_profile_guid = (RegGet(ResolveHwProfilePath(), "HwProfileGuid") as string),
			product_id = (RegGet("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "ProductId") as string),
			sqm_machine_id = (RegGet("SOFTWARE\\Microsoft\\SQMClient", "MachineId") as string),
			sus_client_id = (RegGet("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\WindowsUpdate", "SusClientId") as string)
		};
		byte[] array = RegGet("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\WindowsUpdate", "SusClientIdValidation") as byte[];
		obj.sus_client_id_validation_b64 = ((array != null) ? Convert.ToBase64String(array) : null);
		obj.computer_name = RegGet("SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ComputerName", "ComputerName") as string;
		obj.active_computer_name = RegGet("SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ActiveComputerName", "ComputerName") as string;
		obj.tcpip_hostname = RegGet("SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters", "Hostname") as string;
		obj.tcpip_nv_hostname = RegGet("SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters", "NV Hostname") as string;
		obj.macs = ReadMacs();
		obj.volumes = ReadVolumesState();
		obj.disk_ids = (includeDiskIds ? DiskId.ReadAll() : new Dictionary<string, DiskIdInfo>());
		return obj;
	}

	public static HwidState RandomState(HwidState current, ChangeOptions opts)
	{
		HwidState hwidState = new HwidState();
		hwidState.captured_at = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
		hwidState.machine_guid = (opts.MachineGuid ? RandGuid() : current.machine_guid);
		hwidState.hw_profile_guid = (opts.HwProfile ? RandGuidBracedUpper() : current.hw_profile_guid);
		hwidState.product_id = (opts.ProductId ? RandProductId() : current.product_id);
		hwidState.sqm_machine_id = (opts.Sqm ? RandGuidBracedUpper() : current.sqm_machine_id);
		hwidState.sus_client_id = (opts.SusClient ? RandGuid().ToUpperInvariant() : current.sus_client_id);
		hwidState.sus_client_id_validation_b64 = (opts.SusClient ? "" : current.sus_client_id_validation_b64);
		if (opts.ComputerName)
		{
			hwidState.tcpip_nv_hostname = (hwidState.tcpip_hostname = (hwidState.active_computer_name = (hwidState.computer_name = RandComputerName())));
		}
		else
		{
			hwidState.computer_name = current.computer_name;
			hwidState.active_computer_name = current.active_computer_name;
			hwidState.tcpip_hostname = current.tcpip_hostname;
			hwidState.tcpip_nv_hostname = current.tcpip_nv_hostname;
		}
		foreach (KeyValuePair<string, MacInfo> mac in current.macs)
		{
			MacInfo macInfo = new MacInfo();
			macInfo.desc = mac.Value.desc;
			macInfo.network_address = (opts.Macs ? RandMac() : mac.Value.network_address);
			hwidState.macs[mac.Key] = macInfo;
		}
		foreach (KeyValuePair<string, string> volume in current.volumes)
		{
			hwidState.volumes[volume.Key] = (opts.Volumes ? ToHex(RandBytes(8)) : volume.Value);
		}
		if (opts.DiskIds && current.disk_ids != null)
		{
			foreach (KeyValuePair<string, DiskIdInfo> disk_id in current.disk_ids)
			{
				DiskIdInfo value = disk_id.Value;
				DiskIdInfo diskIdInfo = new DiskIdInfo();
				diskIdInfo.style = value.style;
				diskIdInfo.is_system = value.is_system;
				bool flag = opts.DiskIds;
				if (value.is_system)
				{
					flag = false;
				}
				diskIdInfo.value = (flag ? DiskId.RandomIdFor(value.style) : value.value);
				hwidState.disk_ids[disk_id.Key] = diskIdInfo;
			}
		}
		return hwidState;
	}

	public static void WriteState(HwidState state)
	{
		WriteState(state, null);
	}

	public static void WriteState(HwidState state, Action<int, string> progress)
	{
		LastWriteHadDiskError = false;
		LastDiskIdsChanged = 0;
		LastDiskIdsRolledBack = 0;
		int total = 6 + ((state.macs != null) ? state.macs.Count : 0) + ((state.volumes != null) ? state.volumes.Count : 0) + ((state.disk_ids != null) ? state.disk_ids.Count : 0);
		if (total < 1)
		{
			total = 1;
		}
		int done = 0;
		Action<string> action = delegate(string label)
		{
			if (progress != null)
			{
				progress(done * 100 / total, label);
			}
			done++;
		};
		action("MachineGUID");
		if (!string.IsNullOrEmpty(state.machine_guid))
		{
			RegSet("SOFTWARE\\Microsoft\\Cryptography", "MachineGuid", state.machine_guid, RegistryValueKind.String);
		}
		action("HwProfileGUID");
		if (!string.IsNullOrEmpty(state.hw_profile_guid))
		{
			RegSet(ResolveHwProfilePath(), "HwProfileGuid", state.hw_profile_guid, RegistryValueKind.String);
		}
		action("ProductID");
		if (!string.IsNullOrEmpty(state.product_id))
		{
			RegSet("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "ProductId", state.product_id, RegistryValueKind.String);
		}
		action("SQM MachineID");
		if (!string.IsNullOrEmpty(state.sqm_machine_id))
		{
			RegSet("SOFTWARE\\Microsoft\\SQMClient", "MachineId", state.sqm_machine_id, RegistryValueKind.String);
		}
		action("SusClientID");
		if (!string.IsNullOrEmpty(state.sus_client_id))
		{
			RegSet("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\WindowsUpdate", "SusClientId", state.sus_client_id, RegistryValueKind.String);
		}
		if (state.sus_client_id_validation_b64 != null)
		{
			try
			{
				byte[] value = ((state.sus_client_id_validation_b64.Length == 0) ? new byte[0] : Convert.FromBase64String(state.sus_client_id_validation_b64));
				RegSet("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\WindowsUpdate", "SusClientIdValidation", value, RegistryValueKind.Binary);
			}
			catch (Exception ex)
			{
				Diag.Record("SusClientIdValidation", "HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\WindowsUpdate", "bad_base64: " + ex.Message);
			}
		}
		action("ComputerName");
		string computer_name = state.computer_name;
		if (!string.IsNullOrEmpty(computer_name))
		{
			RegSet("SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ComputerName", "ComputerName", computer_name, RegistryValueKind.String);
			RegSet("SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ActiveComputerName", "ComputerName", state.active_computer_name ?? computer_name, RegistryValueKind.String);
			RegSet("SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters", "Hostname", state.tcpip_hostname ?? computer_name, RegistryValueKind.String);
			RegSet("SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters", "NV Hostname", state.tcpip_nv_hostname ?? computer_name, RegistryValueKind.String);
		}
		if (state.macs != null)
		{
			foreach (KeyValuePair<string, MacInfo> mac in state.macs)
			{
				if (mac.Value != null)
				{
					string text = ((!string.IsNullOrEmpty(mac.Value.desc)) ? mac.Value.desc : mac.Key);
					if (text.Length > 28)
					{
						text = text.Substring(0, 28);
					}
					action("MAC: " + text);
					string path = "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}\\" + mac.Key;
					if (mac.Value.network_address == null)
					{
						RegDeleteValue(path, "NetworkAddress");
					}
					else
					{
						RegSet(path, "NetworkAddress", mac.Value.network_address, RegistryValueKind.String);
					}
				}
			}
		}
		if (state.volumes != null)
		{
			foreach (KeyValuePair<string, string> volume in state.volumes)
			{
				action("Disk " + volume.Key + ":");
				try
				{
					byte[] serial = HexToBytes(volume.Value);
					WriteVolumeBpbSerial(volume.Key, serial);
				}
				catch (Exception ex2)
				{
					Diag.Record("volume_serial", volume.Key + ":", "write_exception: " + ex2.Message);
				}
			}
		}
		if (state.disk_ids != null)
		{
			HashSet<int> hashSet = DiskId.SystemDiskNumbers();
			foreach (KeyValuePair<string, DiskIdInfo> disk_id in state.disk_ids)
			{
				DiskIdInfo value2 = disk_id.Value;
				action("Disk ID #" + disk_id.Key);
				if (value2 == null || string.IsNullOrEmpty(value2.value) || string.IsNullOrEmpty(value2.style) || value2.is_system || !int.TryParse(disk_id.Key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || hashSet.Contains(result))
				{
					continue;
				}
				try
				{
					if (!DiskId.ApplyIdVerified(result, value2.style, value2.value, out var changed))
					{
						LastWriteHadDiskError = true;
						LastDiskIdsRolledBack++;
					}
					else if (changed)
					{
						LastDiskIdsChanged++;
					}
				}
				catch (Exception ex3)
				{
					Diag.Record("disk_id", "PhysicalDrive" + disk_id.Key, "apply_failed: " + ex3.Message);
					LastWriteHadDiskError = true;
				}
			}
		}
		if (progress != null)
		{
			progress(100, "");
		}
	}

	public static void RestartNetwork()
	{
		try
		{
			List<ManagementObject> list = new List<ManagementObject>();
			using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapter WHERE NetEnabled = TRUE AND PhysicalAdapter = TRUE"))
			{
				foreach (ManagementObject item in managementObjectSearcher.Get())
				{
					if (IsExcludedNicDesc((item["Name"] as string) ?? (item["Description"] as string) ?? "", hasPhysicalFlag: true))
					{
						try
						{
							item.Dispose();
						}
						catch
						{
						}
					}
					else
					{
						list.Add(item);
					}
				}
			}
			for (int i = 0; i < list.Count; i++)
			{
				ManagementObject managementObject2 = list[i];
				try
				{
					managementObject2.InvokeMethod("Disable", null);
					Thread.Sleep(500);
					managementObject2.InvokeMethod("Enable", null);
				}
				catch (Exception ex)
				{
					AppLog.Warn("RestartNetwork adapter error: " + ex.Message);
				}
				finally
				{
					try
					{
						managementObject2.Dispose();
					}
					catch
					{
					}
				}
			}
		}
		catch (Exception ex2)
		{
			AppLog.Warn("RestartNetwork exception: " + ex2.Message);
		}
	}

	public static string ToHex(byte[] b)
	{
		StringBuilder stringBuilder = new StringBuilder(b.Length * 2);
		foreach (byte b2 in b)
		{
			stringBuilder.Append(b2.ToString("X2", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}

	public static byte[] HexToBytes(string hex)
	{
		if (hex == null || hex.Length % 2 != 0)
		{
			throw new FormatException("bad hex");
		}
		byte[] array = new byte[hex.Length / 2];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = byte.Parse(hex.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
		}
		return array;
	}
}
