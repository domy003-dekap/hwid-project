using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HwidChanger;

public static class SelfUpdate
{
	public static void RunApplyStage(string targetPath, string pidStr)
	{
		try
		{
			int result = 0;
			int.TryParse(pidStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
			WaitForExit(result, 20000);
			string executablePath = Application.ExecutablePath;
			bool flag = false;
			for (int i = 0; i < 40; i++)
			{
				if (flag)
				{
					break;
				}
				try
				{
					File.Copy(executablePath, targetPath, overwrite: true);
					flag = true;
				}
				catch
				{
					Thread.Sleep(500);
				}
			}
			if (flag)
			{
				try
				{
					Process.Start(targetPath);
					return;
				}
				catch
				{
					try
					{
						Process.Start("***REDACTED***");
						return;
					}
					catch
					{
						return;
					}
				}
			}
			try
			{
				Process.Start("***REDACTED***");
			}
			catch
			{
			}
		}
		catch
		{
		}
	}

	public static bool TryStartUpdate(VersionInfo info, Action<int> onProgress, out string error)
	{
		error = null;
		string text = null;
		try
		{
			if (info == null || string.IsNullOrEmpty(info.BinaryUrl))
			{
				error = "no binary url";
				return false;
			}
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			string obj = (string.IsNullOrEmpty(folderPath) ? Path.GetTempPath() : Path.Combine(folderPath, "HwidChanger", "updates"));
			Directory.CreateDirectory(obj);
			text = Path.Combine(obj, "HwidChanger_" + Guid.NewGuid().ToString("N") + ".exe");
			AppLog.Info("SelfUpdate: downloading v" + (info.Latest ?? "?"));
			Download(info.BinaryUrl, text, info.Size, onProgress);
			FileInfo fileInfo = new FileInfo(text);
			if (info.Size > 0 && fileInfo.Length != info.Size)
			{
				error = "size mismatch (" + fileInfo.Length + " != " + info.Size + ")";
				AppLog.Warn("SelfUpdate: " + error);
				SafeDelete(text);
				return false;
			}
			if (!string.IsNullOrEmpty(info.Sha256) && !string.Equals(Sha256File(text), info.Sha256.Trim(), StringComparison.OrdinalIgnoreCase))
			{
				error = "hash mismatch";
				AppLog.Warn("SelfUpdate: " + error);
				SafeDelete(text);
				return false;
			}
			string executablePath = Application.ExecutablePath;
			int id = Process.GetCurrentProcess().Id;
			Process.Start(new ProcessStartInfo
			{
				FileName = text,
				Arguments = "--apply-update \"" + executablePath + "\" " + id.ToString(CultureInfo.InvariantCulture),
				UseShellExecute = true
			});
			AppLog.Info("SelfUpdate: launched apply stage");
			return true;
		}
		catch (Exception ex)
		{
			error = ex.Message;
			AppLog.Error("SelfUpdate failed", ex);
			SafeDelete(text);
			return false;
		}
	}

	private static void Download(string url, string dest, long expectedSize, Action<int> onProgress)
	{
		HttpWebRequest obj = (HttpWebRequest)WebRequest.Create(url);
		obj.Method = "GET";
		obj.UserAgent = "HwidChanger/3.9.1";
		obj.Timeout = 30000;
		obj.ReadWriteTimeout = 60000;
		obj.KeepAlive = false;
		obj.AllowAutoRedirect = true;
		using HttpWebResponse httpWebResponse = (HttpWebResponse)obj.GetResponse();
		if (httpWebResponse.StatusCode != HttpStatusCode.OK)
		{
			throw new InvalidOperationException("HTTP " + (int)httpWebResponse.StatusCode);
		}
		using Stream stream = httpWebResponse.GetResponseStream();
		using FileStream fileStream = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.None);
		long num = ((expectedSize > 0) ? expectedSize : httpWebResponse.ContentLength);
		byte[] array = new byte[81920];
		long num2 = 0L;
		int num3;
		while ((num3 = stream.Read(array, 0, array.Length)) > 0)
		{
			fileStream.Write(array, 0, num3);
			num2 += num3;
			if (onProgress != null && num > 0)
			{
				int num4 = (int)(num2 * 100 / num);
				if (num4 > 99)
				{
					num4 = 99;
				}
				onProgress(num4);
			}
		}
	}

	private static string Sha256File(string path)
	{
		using SHA256 sHA = SHA256.Create();
		using FileStream inputStream = File.OpenRead(path);
		byte[] array = sHA.ComputeHash(inputStream);
		StringBuilder stringBuilder = new StringBuilder(array.Length * 2);
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			stringBuilder.Append(b.ToString("x2", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}

	private static void WaitForExit(int pid, int timeoutMs)
	{
		if (pid <= 0)
		{
			return;
		}
		try
		{
			Process.GetProcessById(pid).WaitForExit(timeoutMs);
		}
		catch
		{
		}
	}

	private static void SafeDelete(string path)
	{
		try
		{
			if (!string.IsNullOrEmpty(path) && File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
	}
}
