using System;

namespace HwidChanger;

public static class AppLog
{
	public static volatile string LastErrorDetail;

	public static DateTime LastErrorAt;

	public static void Init()
	{
	}

	public static void Info(string msg)
	{
	}

	public static void Warn(string msg)
	{
	}

	public static void Error(string msg)
	{
		LastErrorDetail = msg;
		LastErrorAt = DateTime.Now;
	}

	public static void Error(string msg, Exception ex)
	{
		LastErrorDetail = msg + ((ex != null) ? (": " + ex.Message) : "");
		LastErrorAt = DateTime.Now;
	}

	public static string[] Snapshot()
	{
		return new string[0];
	}
}
