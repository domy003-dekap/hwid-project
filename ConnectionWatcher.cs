using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Threading;

namespace HwidChanger;

public class ConnectionWatcher
{
	public enum State
	{
		Disconnected,
		Probing,
		Connecting,
		Online,
		Paused,
		Stopped
	}

	private readonly ApiClient _api;

	private readonly Func<string> _hardwareIdProvider;

	private readonly Func<Dictionary<string, object>> _osInfoProvider;

	private Thread _thread;

	private ManualResetEvent _wake = new ManualResetEvent(initialState: false);

	private ManualResetEvent _onlineEvent = new ManualResetEvent(initialState: false);

	private volatile bool _running;

	private volatile State _state;

	private volatile bool _suspectFailure;

	private int _attempt;

	private int _onlineFailureStreak;

	private const int IdleSleepMs = 3000;

	private const int ProbeTimeout = 3500;

	private const int AuthTimeout = 6000;

	private const int OnlineVerifyTimeout = 5000;

	private const int FailureThreshold = 3;

	public State CurrentState => _state;

	public int AttemptCount => _attempt;

	public event Action OnOnline;

	public event Action OnOffline;

	public event Action<int> OnAttempt;

	public event Action OnVersionBlocked;

	public event Action<Exception> OnWatcherError;

	public ConnectionWatcher(ApiClient api, Func<string> hwProvider, Func<Dictionary<string, object>> osProvider)
	{
		_api = api;
		_hardwareIdProvider = hwProvider;
		_osInfoProvider = osProvider;
	}

	public void Start()
	{
		if (!_running)
		{
			_running = true;
			_thread = new Thread(Loop);
			_thread.IsBackground = true;
			_thread.Name = "ConnectionWatcher";
			_thread.Start();
		}
	}

	public void Stop()
	{
		_running = false;
		try
		{
			_wake.Set();
		}
		catch
		{
		}
		_state = State.Stopped;
	}

	public void PokeNow()
	{
		try
		{
			_wake.Set();
		}
		catch
		{
		}
	}

	public void ReportFailure()
	{
		_suspectFailure = true;
		try
		{
			_wake.Set();
		}
		catch
		{
		}
	}

	public void BeginNetworkRestart()
	{
		_state = State.Paused;
		_attempt = 0;
		_onlineFailureStreak = 0;
		_suspectFailure = false;
		try
		{
			_onlineEvent.Reset();
		}
		catch
		{
		}
		FlushNetCaches();
		try
		{
			_wake.Set();
		}
		catch
		{
		}
		FireOffline();
	}

	public void EndNetworkRestart()
	{
		if (!_running)
		{
			return;
		}
		FlushNetCaches();
		_attempt = 1;
		_onlineFailureStreak = 0;
		_suspectFailure = false;
		try
		{
			_onlineEvent.Reset();
		}
		catch
		{
		}
		_state = State.Probing;
		try
		{
			_wake.Set();
		}
		catch
		{
		}
	}

	public void ForceDrop()
	{
		BeginNetworkRestart();
		EndNetworkRestart();
	}

	public bool WaitForOnline(int timeoutMs)
	{
		return _onlineEvent.WaitOne(timeoutMs);
	}

	private void Loop()
	{
		_state = State.Probing;
		try
		{
			FireOffline();
		}
		catch
		{
		}
		while (_running)
		{
			try
			{
				LoopOnce();
			}
			catch (ThreadAbortException)
			{
				throw;
			}
			catch (Exception obj2)
			{
				Action<Exception> action = this.OnWatcherError;
				if (action != null)
				{
					try
					{
						action(obj2);
					}
					catch
					{
					}
				}
				try
				{
					Thread.Sleep(1000);
				}
				catch
				{
				}
			}
		}
	}

	private void LoopOnce()
	{
		switch (_state)
		{
		case State.Disconnected:
		{
			try
			{
				_wake.WaitOne(3000);
			}
			catch
			{
			}
			try
			{
				_wake.Reset();
			}
			catch
			{
			}
			if (!_running)
			{
				break;
			}
			_attempt++;
			Action<int> action2 = this.OnAttempt;
			if (action2 != null)
			{
				try
				{
					action2(_attempt);
				}
				catch
				{
				}
			}
			_state = State.Probing;
			break;
		}
		case State.Probing:
		{
			bool flag3;
			try
			{
				flag3 = _api.FastPing(3500);
			}
			catch
			{
				flag3 = false;
			}
			if (_state == State.Probing)
			{
				_state = (flag3 ? State.Connecting : State.Disconnected);
			}
			break;
		}
		case State.Connecting:
		{
			bool flag = TryAuth();
			if (_state != State.Connecting)
			{
				break;
			}
			if (flag)
			{
				_state = State.Online;
				_attempt = 0;
				try
				{
					_onlineEvent.Set();
				}
				catch
				{
				}
				FireOnline();
			}
			else if (_api != null && _api.VersionBlocked)
			{
				_state = State.Disconnected;
				Action action = this.OnVersionBlocked;
				if (action != null)
				{
					try
					{
						action();
						break;
					}
					catch
					{
						break;
					}
				}
			}
			else
			{
				_state = State.Disconnected;
				FlushNetCaches();
			}
			break;
		}
		case State.Online:
		{
			try
			{
				_wake.WaitOne();
			}
			catch
			{
			}
			try
			{
				_wake.Reset();
			}
			catch
			{
			}
			if (!_running || _state != State.Online)
			{
				break;
			}
			bool suspectFailure = _suspectFailure;
			_suspectFailure = false;
			if (!suspectFailure)
			{
				break;
			}
			bool flag2;
			try
			{
				flag2 = _api.FastPing(5000);
			}
			catch
			{
				flag2 = false;
			}
			if (flag2)
			{
				_onlineFailureStreak = 0;
				break;
			}
			_onlineFailureStreak++;
			if (_onlineFailureStreak >= 3)
			{
				_onlineFailureStreak = 0;
				_state = State.Disconnected;
				try
				{
					_onlineEvent.Reset();
				}
				catch
				{
				}
				FlushNetCaches();
				FireOffline();
				break;
			}
			_suspectFailure = true;
			ThreadPool.QueueUserWorkItem(delegate
			{
				try
				{
					Thread.Sleep(2000);
				}
				catch
				{
				}
				try
				{
					_wake.Set();
				}
				catch
				{
				}
			});
			break;
		}
		case State.Paused:
			try
			{
				_wake.WaitOne(500);
			}
			catch
			{
			}
			try
			{
				_wake.Reset();
				break;
			}
			catch
			{
				break;
			}
		case State.Stopped:
			break;
		}
	}

	private bool TryAuth()
	{
		int num = -1;
		try
		{
			num = ServicePointManager.DnsRefreshTimeout;
		}
		catch
		{
		}
		try
		{
			ServicePointManager.DnsRefreshTimeout = 0;
		}
		catch
		{
		}
		try
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			string error;
			bool flag = _api.Bootstrap(_hardwareIdProvider(), _osInfoProvider(), out error);
			stopwatch.Stop();
			if (stopwatch.ElapsedMilliseconds > 12000 && !flag)
			{
				return false;
			}
			return flag;
		}
		catch
		{
			return false;
		}
		finally
		{
			if (num >= 0)
			{
				try
				{
					ServicePointManager.DnsRefreshTimeout = num;
				}
				catch
				{
				}
			}
		}
	}

	public void FlushNetCaches()
	{
		try
		{
			ServicePointManager.DnsRefreshTimeout = 0;
			ServicePointManager.FindServicePoint(new Uri("***REDACTED***"))?.CloseConnectionGroup("");
		}
		catch
		{
		}
	}

	private void FireOnline()
	{
		Action action = this.OnOnline;
		if (action != null)
		{
			try
			{
				action();
			}
			catch
			{
			}
		}
	}

	private void FireOffline()
	{
		Action action = this.OnOffline;
		if (action != null)
		{
			try
			{
				action();
			}
			catch
			{
			}
		}
	}
}
