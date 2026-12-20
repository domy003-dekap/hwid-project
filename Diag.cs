using System.Collections.Generic;

namespace HwidChanger;

public static class Diag
{
	private static readonly object _lock = new object();

	private static readonly List<DiagEvent> _events = new List<DiagEvent>();

	public static int Count
	{
		get
		{
			lock (_lock)
			{
				return _events.Count;
			}
		}
	}

	public static void Reset()
	{
		lock (_lock)
		{
			_events.Clear();
		}
	}

	public static void Record(string param, string target, string reason)
	{
		DiagEvent diagEvent = new DiagEvent();
		diagEvent.param = param;
		diagEvent.target = target;
		diagEvent.reason = reason;
		lock (_lock)
		{
			_events.Add(diagEvent);
		}
		AppLog.Warn("Diag: " + param + " @ " + target + " -> " + reason);
	}

	public static List<DiagEvent> Snapshot()
	{
		lock (_lock)
		{
			return new List<DiagEvent>(_events);
		}
	}
}
