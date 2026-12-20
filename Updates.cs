using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HwidChanger;

public static class Updates
{
	public class CheckResult
	{
		public bool UpdateAvailable;

		public bool IsCritical;

		public string Latest;

		public string DownloadUrl;

		public string ChangelogUrl;
	}

	public static bool IsNewer(string a, string b)
	{
		int[] array = ParseVer(a);
		int[] array2 = ParseVer(b);
		int num = Math.Max(array.Length, array2.Length);
		for (int i = 0; i < num; i++)
		{
			int num2 = ((i < array.Length) ? array[i] : 0);
			int num3 = ((i < array2.Length) ? array2[i] : 0);
			if (num2 > num3)
			{
				return true;
			}
			if (num2 < num3)
			{
				return false;
			}
		}
		return false;
	}

	private static int[] ParseVer(string v)
	{
		if (string.IsNullOrEmpty(v))
		{
			return new int[1];
		}
		string text = v.Trim();
		if (text.Length > 0 && (text[0] == 'v' || text[0] == 'V'))
		{
			text = text.Substring(1);
		}
		string[] array = text.Split('.');
		List<int> list = new List<int>(array.Length);
		for (int i = 0; i < array.Length; i++)
		{
			int result = 0;
			StringBuilder stringBuilder = new StringBuilder();
			for (int j = 0; j < array[i].Length; j++)
			{
				char c = array[i][j];
				if (c < '0' || c > '9')
				{
					break;
				}
				stringBuilder.Append(c);
			}
			int.TryParse(stringBuilder.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
			list.Add(result);
		}
		return list.ToArray();
	}

	public static CheckResult Check(string current, VersionInfo info)
	{
		CheckResult checkResult = new CheckResult();
		if (info == null)
		{
			return checkResult;
		}
		checkResult.Latest = info.Latest;
		checkResult.DownloadUrl = info.DownloadUrl;
		checkResult.ChangelogUrl = info.ChangelogUrl;
		if (!string.IsNullOrEmpty(info.Latest) && IsNewer(info.Latest, current))
		{
			checkResult.UpdateAvailable = true;
		}
		if (!string.IsNullOrEmpty(info.CriticalSince) && IsNewer(info.CriticalSince, current))
		{
			checkResult.IsCritical = true;
		}
		return checkResult;
	}
}
