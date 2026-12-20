using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace HwidChanger;

public class SseClient
{
	private readonly string _url;

	private readonly Func<string> _getToken;

	private readonly Action<Dictionary<string, object>> _onMessage;

	private readonly Action _onConsecutiveFailure;

	private Thread _thread;

	private volatile bool _stopRequested;

	private volatile HttpWebRequest _activeReq;

	public SseClient(string url, Func<string> getToken, Action<Dictionary<string, object>> onMessage, Action onConsecutiveFailure)
	{
		_url = url;
		_getToken = getToken;
		_onMessage = onMessage;
		_onConsecutiveFailure = onConsecutiveFailure;
	}

	public void Start()
	{
		_stopRequested = false;
		_thread = new Thread(Run);
		_thread.IsBackground = true;
		_thread.Start();
	}

	public void Stop()
	{
		_stopRequested = true;
		try
		{
			_activeReq?.Abort();
		}
		catch
		{
		}
		try
		{
			if (_thread != null)
			{
				_thread.Interrupt();
			}
		}
		catch
		{
		}
	}

	private void Run()
	{
		int num = 1000;
		int num2 = 0;
		while (!_stopRequested)
		{
			try
			{
				ReadStreamOnce();
				num = 1000;
				num2 = 0;
			}
			catch (ThreadInterruptedException)
			{
				break;
			}
			catch
			{
				num2++;
				if (num2 >= 2 && !_stopRequested && _onConsecutiveFailure != null)
				{
					try
					{
						_onConsecutiveFailure();
					}
					catch
					{
					}
				}
			}
			if (_stopRequested)
			{
				break;
			}
			try
			{
				Thread.Sleep(num);
			}
			catch
			{
				break;
			}
			num = Math.Min(num * 2, 30000);
		}
	}

	private void ReadStreamOnce()
	{
		string text = ((_getToken != null) ? _getToken() : null);
		if (string.IsNullOrEmpty(text))
		{
			throw new InvalidOperationException("no token");
		}
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(_url);
		httpWebRequest.Method = "GET";
		httpWebRequest.Headers.Add("Authorization", "Bearer " + text);
		httpWebRequest.Accept = "text/event-stream";
		httpWebRequest.Headers.Add("Cache-Control", "no-cache");
		httpWebRequest.AllowReadStreamBuffering = false;
		httpWebRequest.KeepAlive = true;
		httpWebRequest.ReadWriteTimeout = -1;
		httpWebRequest.Timeout = 30000;
		_activeReq = httpWebRequest;
		try
		{
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			using Stream stream = httpWebResponse.GetResponseStream();
			using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
			if (httpWebResponse.StatusCode != HttpStatusCode.OK)
			{
				return;
			}
			StringBuilder stringBuilder = new StringBuilder();
			string text2;
			while (!_stopRequested && (text2 = streamReader.ReadLine()) != null)
			{
				if (text2.Length == 0)
				{
					if (stringBuilder.Length <= 0)
					{
						continue;
					}
					string input = stringBuilder.ToString();
					stringBuilder.Length = 0;
					try
					{
						if (new JavaScriptSerializer().DeserializeObject(input) is Dictionary<string, object> obj && _onMessage != null)
						{
							_onMessage(obj);
						}
					}
					catch
					{
					}
				}
				else if (text2.StartsWith("data:"))
				{
					if (stringBuilder.Length > 0)
					{
						stringBuilder.Append('\n');
					}
					stringBuilder.Append((text2.Length > 5 && text2[5] == ' ') ? text2.Substring(6) : text2.Substring(5));
				}
			}
		}
		finally
		{
			_activeReq = null;
		}
	}
}
