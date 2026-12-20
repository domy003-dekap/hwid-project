using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace HwidChanger;

public static class DiskId
{
	private static readonly uint[] _crcTable = BuildCrcTable();

	private static readonly byte[] EFI_SYSTEM_PART_TYPE = new Guid("C12A7328-F81F-11D2-BA4B-00A0C93EC93B").ToByteArray();

	private static readonly byte[] STORAGE_SPACES_TYPE = new Guid("E75CAF8F-F680-4CEE-AFA3-B001E56EFC2D").ToByteArray();

	public static volatile int CachedEligibleDataDisks = -1;

	private static uint[] BuildCrcTable()
	{
		uint[] array = new uint[256];
		for (uint num = 0u; num < 256; num++)
		{
			uint num2 = num;
			for (int i = 0; i < 8; i++)
			{
				num2 = (((num2 & 1) != 0) ? (0xEDB88320u ^ (num2 >> 1)) : (num2 >> 1));
			}
			array[num] = num2;
		}
		return array;
	}

	private static uint Crc32(byte[] data, int offset, int len)
	{
		uint num = uint.MaxValue;
		for (int i = 0; i < len; i++)
		{
			num = _crcTable[(num ^ data[offset + i]) & 0xFF] ^ (num >> 8);
		}
		return num ^ 0xFFFFFFFFu;
	}

	private static IntPtr OpenDisk(int diskNo, bool write)
	{
		uint dwDesiredAccess = (uint)(int.MinValue | (write ? 1073741824 : 0));
		uint dwFlagsAndAttributes = (write ? 2147483648u : 0u);
		return Native.CreateFile("\\\\.\\PhysicalDrive" + diskNo.ToString(CultureInfo.InvariantCulture), dwDesiredAccess, 3u, IntPtr.Zero, 3u, dwFlagsAndAttributes, IntPtr.Zero);
	}

	private static int SectorSize(IntPtr h)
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

	private static bool ReadSector(IntPtr h, long lba, int sectorSize, byte[] buf)
	{
		if (!Native.SetFilePointerEx(h, lba * sectorSize, out var _, 0u))
		{
			return false;
		}
		if (Native.ReadFile(h, buf, (uint)sectorSize, out var lpNumberOfBytesRead, IntPtr.Zero))
		{
			return lpNumberOfBytesRead == sectorSize;
		}
		return false;
	}

	private static bool WriteSector(IntPtr h, long lba, int sectorSize, byte[] buf)
	{
		if (!Native.SetFilePointerEx(h, lba * sectorSize, out var _, 0u))
		{
			return false;
		}
		if (Native.WriteFile(h, buf, (uint)sectorSize, out var lpNumberOfBytesWritten, IntPtr.Zero))
		{
			return lpNumberOfBytesWritten == sectorSize;
		}
		return false;
	}

	private static bool IsGptHeader(byte[] s)
	{
		if (s.Length >= 8 && s[0] == 69 && s[1] == 70 && s[2] == 73 && s[3] == 32 && s[4] == 80 && s[5] == 65 && s[6] == 82)
		{
			return s[7] == 84;
		}
		return false;
	}

	private static bool ByteEq(byte[] a, byte[] b)
	{
		if (a == null || b == null || a.Length != b.Length)
		{
			return false;
		}
		for (int i = 0; i < a.Length; i++)
		{
			if (a[i] != b[i])
			{
				return false;
			}
		}
		return true;
	}

	public static bool ReadDiskId(int diskNo, out string style, out string value)
	{
		style = null;
		value = null;
		IntPtr intPtr = OpenDisk(diskNo, write: false);
		if (intPtr == Native.INVALID_HANDLE_VALUE)
		{
			return false;
		}
		try
		{
			int num = SectorSize(intPtr);
			byte[] array = new byte[num];
			if (!ReadSector(intPtr, 0L, num, array))
			{
				return false;
			}
			if (array[510] != 85 || array[511] != 170)
			{
				return false;
			}
			byte[] array2 = new byte[num];
			if (ReadSector(intPtr, 1L, num, array2) && IsGptHeader(array2))
			{
				byte[] array3 = new byte[16];
				Buffer.BlockCopy(array2, 56, array3, 0, 16);
				style = "GPT";
				value = new Guid(array3).ToString();
			}
			else
			{
				byte[] array4 = new byte[4];
				Buffer.BlockCopy(array, 440, array4, 0, 4);
				style = "MBR";
				value = Hwid.ToHex(array4);
			}
			return true;
		}
		catch
		{
			return false;
		}
		finally
		{
			if (intPtr != Native.INVALID_HANDLE_VALUE)
			{
				Native.CloseHandle(intPtr);
			}
		}
	}

	public static string RandomIdFor(string style)
	{
		if (style == "GPT")
		{
			return Guid.NewGuid().ToString();
		}
		return Hwid.ToHex(Hwid.RandBytes(4));
	}

	public static bool ApplyIdVerified(int diskNo, string style, string targetValue, out bool changed)
	{
		changed = false;
		if (string.IsNullOrEmpty(style) || string.IsNullOrEmpty(targetValue))
		{
			return false;
		}
		IntPtr intPtr = OpenDisk(diskNo, write: true);
		if (intPtr == Native.INVALID_HANDLE_VALUE)
		{
			Diag.Record("disk_id", "PhysicalDrive" + diskNo, "open_write_failed_win32_" + Marshal.GetLastWin32Error());
			return false;
		}
		try
		{
			int num = SectorSize(intPtr);
			byte[] array = new byte[num];
			if (!ReadSector(intPtr, 0L, num, array))
			{
				Diag.Record("disk_id", "PhysicalDrive" + diskNo, "read_lba0_failed");
				return false;
			}
			if (style == "GPT")
			{
				byte[] array2 = new byte[num];
				if (!ReadSector(intPtr, 1L, num, array2) || !IsGptHeader(array2))
				{
					Diag.Record("disk_id", "PhysicalDrive" + diskNo, "gpt_header_missing");
					return false;
				}
				byte[] array3 = new Guid(targetValue).ToByteArray();
				byte[] array4 = new byte[16];
				Buffer.BlockCopy(array2, 56, array4, 0, 16);
				long num2 = BitConverter.ToInt64(array2, 32);
				bool flag = false;
				if (num2 > 1)
				{
					byte[] array5 = new byte[num];
					flag = ReadSector(intPtr, num2, num, array5) && IsGptHeader(array5);
				}
				if (ByteEq(array4, array3))
				{
					changed = false;
					return true;
				}
				if (!WriteGptGuid(intPtr, num, 1L, array3))
				{
					Diag.Record("disk_id", "PhysicalDrive" + diskNo, "gpt_primary_write_failed_win32_" + Marshal.GetLastWin32Error());
					return false;
				}
				if (num2 > 1 && flag)
				{
					WriteGptGuid(intPtr, num, num2, array3);
				}
				Native.FlushFileBuffers(intPtr);
				if (VerifyGptHeaders(intPtr, num, num2, flag, array3))
				{
					Native.DeviceIoControl(intPtr, 459072u, IntPtr.Zero, 0u, IntPtr.Zero, 0u, out var _, IntPtr.Zero);
					changed = true;
					return true;
				}
				bool flag2 = WriteGptGuid(intPtr, num, 1L, array4);
				if (num2 > 1 && flag)
				{
					flag2 = WriteGptGuid(intPtr, num, num2, array4) && flag2;
				}
				Native.FlushFileBuffers(intPtr);
				bool flag3 = flag2 && VerifyGptHeaders(intPtr, num, num2, flag, array4);
				Diag.Record("disk_id", "PhysicalDrive" + diskNo, flag3 ? "verify_failed_rolled_back" : "verify_failed_ROLLBACK_FAILED");
				changed = false;
				return false;
			}
			byte[] array6 = Hwid.HexToBytes(targetValue);
			if (array6.Length != 4)
			{
				return false;
			}
			byte[] array7 = new byte[4];
			Buffer.BlockCopy(array, 440, array7, 0, 4);
			if (ByteEq(array7, array6))
			{
				changed = false;
				return true;
			}
			Buffer.BlockCopy(array6, 0, array, 440, 4);
			if (!WriteSector(intPtr, 0L, num, array))
			{
				Diag.Record("disk_id", "PhysicalDrive" + diskNo, "mbr_write_failed_win32_" + Marshal.GetLastWin32Error());
				return false;
			}
			Native.FlushFileBuffers(intPtr);
			PatchMountedDevices(array7, array6);
			byte[] array8 = new byte[num];
			bool flag4 = ReadSector(intPtr, 0L, num, array8);
			if (flag4)
			{
				byte[] array9 = new byte[4];
				Buffer.BlockCopy(array8, 440, array9, 0, 4);
				flag4 = ByteEq(array9, array6);
			}
			if (flag4)
			{
				Native.DeviceIoControl(intPtr, 459072u, IntPtr.Zero, 0u, IntPtr.Zero, 0u, out var _, IntPtr.Zero);
				changed = true;
				return true;
			}
			Buffer.BlockCopy(array7, 0, array, 440, 4);
			bool flag5 = WriteSector(intPtr, 0L, num, array);
			Native.FlushFileBuffers(intPtr);
			PatchMountedDevices(array6, array7);
			Diag.Record("disk_id", "PhysicalDrive" + diskNo, flag5 ? "verify_failed_rolled_back" : "verify_failed_ROLLBACK_FAILED");
			changed = false;
			return false;
		}
		catch (Exception ex)
		{
			Diag.Record("disk_id", "PhysicalDrive" + diskNo, "apply_verified_exception: " + ex.Message);
			changed = false;
			return false;
		}
		finally
		{
			if (intPtr != Native.INVALID_HANDLE_VALUE)
			{
				Native.CloseHandle(intPtr);
			}
		}
	}

	private static bool VerifyGptHeaders(IntPtr h, int ss, long altLba, bool checkBackup, byte[] expectedGuid16)
	{
		if (!VerifyOneGptHeader(h, ss, 1L, expectedGuid16))
		{
			return false;
		}
		if (checkBackup && altLba > 1 && !VerifyOneGptHeader(h, ss, altLba, expectedGuid16))
		{
			return false;
		}
		return true;
	}

	private static bool VerifyOneGptHeader(IntPtr h, int ss, long lba, byte[] expectedGuid16)
	{
		byte[] array = new byte[ss];
		if (!ReadSector(h, lba, ss, array))
		{
			return false;
		}
		if (!IsGptHeader(array))
		{
			return false;
		}
		for (int i = 0; i < 16; i++)
		{
			if (array[56 + i] != expectedGuid16[i])
			{
				return false;
			}
		}
		int num = BitConverter.ToInt32(array, 12);
		if (num < 92 || num > ss)
		{
			num = 92;
		}
		uint num2 = BitConverter.ToUInt32(array, 16);
		array[16] = (array[17] = (array[18] = (array[19] = 0)));
		return Crc32(array, 0, num) == num2;
	}

	private static bool WriteGptGuid(IntPtr h, int ss, long headerLba, byte[] guid16)
	{
		byte[] array = new byte[ss];
		if (!ReadSector(h, headerLba, ss, array) || !IsGptHeader(array))
		{
			return false;
		}
		int num = BitConverter.ToInt32(array, 12);
		if (num < 92 || num > ss)
		{
			num = 92;
		}
		Buffer.BlockCopy(guid16, 0, array, 56, 16);
		array[16] = (array[17] = (array[18] = (array[19] = 0)));
		Buffer.BlockCopy(BitConverter.GetBytes(Crc32(array, 0, num)), 0, array, 16, 4);
		return WriteSector(h, headerLba, ss, array);
	}

	private static void PatchMountedDevices(byte[] oldSig, byte[] newSig)
	{
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\MountedDevices", writable: true);
			if (registryKey == null)
			{
				return;
			}
			string[] valueNames = registryKey.GetValueNames();
			foreach (string name in valueNames)
			{
				if (registryKey.GetValue(name) is byte[] array && array.Length == 12 && array[0] == oldSig[0] && array[1] == oldSig[1] && array[2] == oldSig[2] && array[3] == oldSig[3])
				{
					array[0] = newSig[0];
					array[1] = newSig[1];
					array[2] = newSig[2];
					array[3] = newSig[3];
					registryKey.SetValue(name, array, RegistryValueKind.Binary);
				}
			}
		}
		catch (Exception ex)
		{
			Diag.Record("disk_id", "MountedDevices", "patch_failed: " + ex.Message);
		}
	}

	private static int VolumeDiskNumber(string driveColon)
	{
		IntPtr intPtr = Native.CreateFile("\\\\.\\" + driveColon, 0u, 3u, IntPtr.Zero, 3u, 0u, IntPtr.Zero);
		if (intPtr == Native.INVALID_HANDLE_VALUE)
		{
			return -1;
		}
		try
		{
			byte[] array = new byte[32];
			if (Native.DeviceIoControl(intPtr, 5636096u, IntPtr.Zero, 0u, array, (uint)array.Length, out var _, IntPtr.Zero) && BitConverter.ToInt32(array, 0) >= 1)
			{
				return BitConverter.ToInt32(array, 8);
			}
		}
		catch
		{
		}
		finally
		{
			Native.CloseHandle(intPtr);
		}
		return -1;
	}

	public static int SystemDiskNumber()
	{
		try
		{
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
			if (string.IsNullOrEmpty(folderPath) || folderPath.Length < 2)
			{
				return -1;
			}
			return VolumeDiskNumber(folderPath.Substring(0, 2));
		}
		catch
		{
			return -1;
		}
	}

	private static bool HasBootOrEfiPartition(int diskNo)
	{
		IntPtr intPtr = OpenDisk(diskNo, write: false);
		if (intPtr == Native.INVALID_HANDLE_VALUE)
		{
			return false;
		}
		try
		{
			int num = SectorSize(intPtr);
			byte[] array = new byte[num];
			if (!ReadSector(intPtr, 0L, num, array))
			{
				return false;
			}
			byte[] array2 = new byte[num];
			if (ReadSector(intPtr, 1L, num, array2) && IsGptHeader(array2))
			{
				long num2 = BitConverter.ToInt64(array2, 72);
				int num3 = BitConverter.ToInt32(array2, 80);
				int num4 = BitConverter.ToInt32(array2, 84);
				if (num2 < 2 || num3 <= 0 || num3 > 256 || num4 < 128 || num4 > num)
				{
					return false;
				}
				byte[] array3 = new byte[num];
				int num5 = 0;
				long num6 = num2;
				while (num5 < num3 && ReadSector(intPtr, num6, num, array3))
				{
					int num7 = 0;
					while (num7 + num4 <= num && num5 < num3)
					{
						bool flag = true;
						for (int i = 0; i < 16; i++)
						{
							if (array3[num7 + i] != EFI_SYSTEM_PART_TYPE[i])
							{
								flag = false;
								break;
							}
						}
						if (flag)
						{
							return true;
						}
						num7 += num4;
						num5++;
					}
					num6++;
				}
				return false;
			}
			for (int j = 0; j < 4; j++)
			{
				int num8 = 446 + j * 16;
				if (num8 + 4 < array.Length && array[num8] == 128 && array[num8 + 4] != 0)
				{
					return true;
				}
			}
			return false;
		}
		catch
		{
			return false;
		}
		finally
		{
			if (intPtr != Native.INVALID_HANDLE_VALUE)
			{
				Native.CloseHandle(intPtr);
			}
		}
	}

	public static HashSet<int> SystemDiskNumbers()
	{
		HashSet<int> hashSet = new HashSet<int>();
		int num = SystemDiskNumber();
		if (num >= 0)
		{
			hashSet.Add(num);
		}
		for (int i = 0; i < 16; i++)
		{
			if (!hashSet.Contains(i) && HasBootOrEfiPartition(i))
			{
				hashSet.Add(i);
			}
		}
		return hashSet;
	}

	private static HashSet<int> BitLockerDiskNumbers(out bool queryFailed)
	{
		queryFailed = false;
		HashSet<int> hashSet = new HashSet<int>();
		try
		{
			ManagementScope managementScope = new ManagementScope("\\\\.\\root\\CIMV2\\Security\\MicrosoftVolumeEncryption");
			managementScope.Connect();
			ObjectQuery query = new ObjectQuery("SELECT DriveLetter, ProtectionStatus FROM Win32_EncryptableVolume");
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher(managementScope, query);
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				object obj2 = item["ProtectionStatus"];
				object obj3 = item["DriveLetter"];
				if (obj2 != null && obj3 != null && Convert.ToInt32(obj2) == 1)
				{
					int num = VolumeDiskNumber(obj3.ToString());
					if (num >= 0)
					{
						hashSet.Add(num);
					}
				}
			}
		}
		catch (Exception ex)
		{
			queryFailed = true;
			Diag.Record("disk_id", "bitlocker", "query_failed_skip_all: " + ex.Message);
		}
		return hashSet;
	}

	private static bool IsStorageSpacesMember(int diskNo)
	{
		IntPtr intPtr = OpenDisk(diskNo, write: false);
		if (intPtr == Native.INVALID_HANDLE_VALUE)
		{
			return false;
		}
		try
		{
			int num = SectorSize(intPtr);
			byte[] array = new byte[num];
			if (!ReadSector(intPtr, 1L, num, array) || !IsGptHeader(array))
			{
				return false;
			}
			long num2 = BitConverter.ToInt64(array, 72);
			int num3 = BitConverter.ToInt32(array, 80);
			int num4 = BitConverter.ToInt32(array, 84);
			if (num2 < 2 || num3 <= 0 || num3 > 256 || num4 < 128 || num4 > num)
			{
				return false;
			}
			byte[] array2 = new byte[num];
			int num5 = 0;
			long num6 = num2;
			while (num5 < num3 && ReadSector(intPtr, num6, num, array2))
			{
				int num7 = 0;
				while (num7 + num4 <= num && num5 < num3)
				{
					bool flag = true;
					for (int i = 0; i < 16; i++)
					{
						if (array2[num7 + i] != STORAGE_SPACES_TYPE[i])
						{
							flag = false;
							break;
						}
					}
					if (flag)
					{
						return true;
					}
					num7 += num4;
					num5++;
				}
				num6++;
			}
			return false;
		}
		catch (Exception ex)
		{
			Diag.Record("disk_id", "PhysicalDrive" + diskNo, "storagespaces_scan_failed: " + ex.Message);
			return false;
		}
		finally
		{
			if (intPtr != Native.INVALID_HANDLE_VALUE)
			{
				Native.CloseHandle(intPtr);
			}
		}
	}

	public static void ProbeEligibleDataDisks(out int eligibleCount, out bool bitlockerBlocked)
	{
		eligibleCount = 0;
		bitlockerBlocked = false;
		try
		{
			bool queryFailed;
			HashSet<int> hashSet = BitLockerDiskNumbers(out queryFailed);
			if (queryFailed)
			{
				bitlockerBlocked = true;
				CachedEligibleDataDisks = 0;
				return;
			}
			HashSet<int> hashSet2 = SystemDiskNumbers();
			int num = 0;
			int num2 = 0;
			for (int i = 0; i < 16; i++)
			{
				if (!hashSet2.Contains(i) && ReadDiskId(i, out var _, out var _))
				{
					num++;
					if (hashSet.Contains(i))
					{
						num2++;
					}
					else if (!IsStorageSpacesMember(i))
					{
						eligibleCount++;
					}
				}
			}
			if (eligibleCount == 0 && num > 0 && num2 == num)
			{
				bitlockerBlocked = true;
			}
		}
		catch
		{
			eligibleCount = 0;
		}
		CachedEligibleDataDisks = eligibleCount;
	}

	public static Dictionary<string, DiskIdInfo> ReadAll()
	{
		Dictionary<string, DiskIdInfo> dictionary = new Dictionary<string, DiskIdInfo>();
		try
		{
			bool queryFailed;
			HashSet<int> hashSet = BitLockerDiskNumbers(out queryFailed);
			if (queryFailed)
			{
				return dictionary;
			}
			HashSet<int> hashSet2 = SystemDiskNumbers();
			for (int i = 0; i < 16; i++)
			{
				if (ReadDiskId(i, out var style, out var value))
				{
					if (hashSet.Contains(i))
					{
						Diag.Record("disk_id", "PhysicalDrive" + i, "skipped_bitlocker");
						continue;
					}
					if (IsStorageSpacesMember(i))
					{
						Diag.Record("disk_id", "PhysicalDrive" + i, "skipped_storage_spaces");
						continue;
					}
					DiskIdInfo diskIdInfo = new DiskIdInfo();
					diskIdInfo.style = style;
					diskIdInfo.value = value;
					diskIdInfo.is_system = hashSet2.Contains(i);
					dictionary[i.ToString(CultureInfo.InvariantCulture)] = diskIdInfo;
				}
			}
		}
		catch (Exception ex)
		{
			Diag.Record("disk_id", "enumerate", "failed: " + ex.Message);
		}
		return dictionary;
	}
}
