using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace HwidChanger;

public class ApiClient
{
	public const string BaseUrl = "***REDACTED***";

	private const string REG_PATH = "Software\\HwidChanger";

	private string _accessToken;

	private string _refreshToken;

	private string _uid;

	private int _balance;

	private string _plan;

	private DateTime? _subscriptionUntil;

	private int _backupCount;

	private bool _bootstrapDiagSent;

	public static string LastApiTlsNote;

	public static string LastBootstrapError;

	public static DateTime LastBootstrapErrorAt;

	public bool VersionBlocked { get; private set; }

	public string VersionBlockUrl { get; private set; }

	public string Uid => _uid;

	public int Balance => _balance;

	public string Plan => _plan;

	public DateTime? SubscriptionUntil => _subscriptionUntil;

	public int BackupCount => _backupCount;

	public bool HasTokens
	{
		get
		{
			if (!string.IsNullOrEmpty(_accessToken))
			{
				return !string.IsNullOrEmpty(_refreshToken);
			}
			return false;
		}
	}

	public string GetAccessTokenForSse()
	{
		return _accessToken;
	}

	static ApiClient()
	{
		try
		{
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
		}
		catch
		{
		}
		try
		{
			ServicePointManager.Expect100Continue = false;
		}
		catch
		{
		}
		try
		{
			ServicePointManager.ServerCertificateValidationCallback = (RemoteCertificateValidationCallback)Delegate.Combine(ServicePointManager.ServerCertificateValidationCallback, new RemoteCertificateValidationCallback(RecordTlsNote));
		}
		catch
		{
		}
	}

	private static bool RecordTlsNote(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors errors)
	{
		LastApiTlsNote = ((errors == SslPolicyErrors.None) ? "os_trust_ok" : ("ssl_errors:" + errors));
		return errors == SslPolicyErrors.None;
	}

	public ApiClient()
	{
		LoadTokens();
	}

	private void LoadTokens()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\HwidChanger");
			if (registryKey != null)
			{
				_accessToken = registryKey.GetValue("AccessToken") as string;
				_refreshToken = registryKey.GetValue("RefreshToken") as string;
				_uid = registryKey.GetValue("Uid") as string;
			}
		}
		catch
		{
		}
	}

	private void SaveTokens()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\HwidChanger");
			if (registryKey != null)
			{
				if (_accessToken != null)
				{
					registryKey.SetValue("AccessToken", _accessToken, RegistryValueKind.String);
				}
				if (_refreshToken != null)
				{
					registryKey.SetValue("RefreshToken", _refreshToken, RegistryValueKind.String);
				}
				if (_uid != null)
				{
					registryKey.SetValue("Uid", _uid, RegistryValueKind.String);
				}
			}
		}
		catch
		{
		}
	}

	private void WipeTokens()
	{
		_accessToken = null;
		_refreshToken = null;
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\HwidChanger", writable: true);
			if (registryKey == null)
			{
				return;
			}
			try
			{
				registryKey.DeleteValue("AccessToken", throwOnMissingValue: false);
			}
			catch
			{
			}
			try
			{
				registryKey.DeleteValue("RefreshToken", throwOnMissingValue: false);
			}
			catch
			{
			}
		}
		catch
		{
		}
	}

	public bool Bootstrap(string hardwareId, Dictionary<string, object> osInfo, out string error)
	{
		bool flag = BootstrapCore(hardwareId, osInfo, out error);
		if (flag)
		{
			_bootstrapDiagSent = false;
			LastBootstrapError = null;
		}
		else
		{
			LastBootstrapError = error;
			LastBootstrapErrorAt = DateTime.Now;
		}
		if (!flag && !_bootstrapDiagSent)
		{
			_bootstrapDiagSent = true;
			try
			{
				PostClientDiagnostics(hardwareId, "bootstrap", error);
			}
			catch
			{
			}
		}
		return flag;
	}

	private bool BootstrapCore(string hardwareId, Dictionary<string, object> osInfo, out string error)
	{
		error = null;
		if (!string.IsNullOrEmpty(_accessToken))
		{
			string error2;
			DeviceInfo me = GetMe(out error2);
			if (me != null)
			{
				ApplyDevice(me);
				return true;
			}
			bool flag = error2 != null && (error2.IndexOf("HTTP 401") >= 0 || error2.IndexOf("HTTP 403") >= 0);
			if (flag && !string.IsNullOrEmpty(_refreshToken) && TryRefresh())
			{
				DeviceInfo me2 = GetMe(out error2);
				if (me2 != null)
				{
					ApplyDevice(me2);
					return true;
				}
			}
			if (flag)
			{
				WipeTokens();
			}
			else if (!VersionBlocked)
			{
				error = error2;
				return false;
			}
		}
		return TryRegisterOrLogin(hardwareId, osInfo, out error);
	}

	public bool TryRegisterOrLogin(string hardwareId, Dictionary<string, object> osInfo, out string error)
	{
		error = null;
		try
		{
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary["hardware_id"] = hardwareId;
			if (osInfo != null)
			{
				dictionary["os_info"] = osInfo;
			}
			string respText;
			int num = HttpJson("POST", "***REDACTED***", requiresAuth: false, JsonEncode(dictionary), out respText);
			if (num != 200)
			{
				error = "register-or-login: HTTP " + num;
				return false;
			}
			if (!(JsonDecode(respText) is Dictionary<string, object> dictionary2))
			{
				error = "register-or-login: bad response";
				return false;
			}
			Dictionary<string, object> dictionary3 = (dictionary2.ContainsKey("jwt") ? (dictionary2["jwt"] as Dictionary<string, object>) : null);
			if (dictionary3 != null)
			{
				_accessToken = (dictionary3.ContainsKey("access") ? (dictionary3["access"] as string) : null);
				_refreshToken = (dictionary3.ContainsKey("refresh") ? (dictionary3["refresh"] as string) : null);
			}
			_uid = (dictionary2.ContainsKey("uid") ? (dictionary2["uid"] as string) : null);
			_balance = AsInt(dictionary2, "balance");
			_plan = (dictionary2.ContainsKey("plan") ? (dictionary2["plan"] as string) : "standard");
			_subscriptionUntil = AsDate(dictionary2, "subscription_until");
			_backupCount = AsInt(dictionary2, "backup_count");
			SaveTokens();
			return true;
		}
		catch (Exception ex)
		{
			error = ex.Message;
			return false;
		}
	}

	public bool TryRefresh()
	{
		if (string.IsNullOrEmpty(_refreshToken))
		{
			return false;
		}
		try
		{
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary["refresh_token"] = _refreshToken;
			if (HttpJson("POST", "***REDACTED***", requiresAuth: false, JsonEncode(dictionary), out var respText) != 200)
			{
				return false;
			}
			if (!(JsonDecode(respText) is Dictionary<string, object> dictionary2))
			{
				return false;
			}
			Dictionary<string, object> dictionary3 = null;
			if (dictionary2.ContainsKey("jwt"))
			{
				dictionary3 = dictionary2["jwt"] as Dictionary<string, object>;
			}
			if (dictionary3 == null)
			{
				dictionary3 = dictionary2;
			}
			string text = (dictionary3.ContainsKey("access") ? (dictionary3["access"] as string) : null);
			string text2 = (dictionary3.ContainsKey("refresh") ? (dictionary3["refresh"] as string) : null);
			if (string.IsNullOrEmpty(text))
			{
				return false;
			}
			_accessToken = text;
			if (!string.IsNullOrEmpty(text2))
			{
				_refreshToken = text2;
			}
			SaveTokens();
			return true;
		}
		catch
		{
			return false;
		}
	}

	public DeviceInfo GetMe(out string error)
	{
		error = null;
		try
		{
			string respText;
			int num = HttpJson("GET", "***REDACTED***", requiresAuth: true, null, out respText);
			if (num != 200)
			{
				error = "me: HTTP " + num;
				return null;
			}
			return ParseDeviceInfo(respText, out error);
		}
		catch (Exception ex)
		{
			error = ex.Message;
			return null;
		}
	}

	public DeviceInfo Heartbeat(out string error)
	{
		error = null;
		try
		{
			string respText;
			int num = HttpJson("POST", "***REDACTED***", requiresAuth: true, "{}", out respText);
			if (num != 200)
			{
				error = "heartbeat: HTTP " + num;
				return null;
			}
			return ParseDeviceInfo(respText, out error);
		}
		catch (Exception ex)
		{
			error = ex.Message;
			return null;
		}
	}

	private DeviceInfo ParseDeviceInfo(string respText, out string error)
	{
		error = null;
		if (!(JsonDecode(respText) is Dictionary<string, object> dictionary))
		{
			error = "bad response";
			return null;
		}
		return new DeviceInfo
		{
			Id = (dictionary.ContainsKey("id") ? Convert.ToString(dictionary["id"], CultureInfo.InvariantCulture) : null),
			Uid = (dictionary.ContainsKey("uid") ? (dictionary["uid"] as string) : null),
			Plan = (dictionary.ContainsKey("plan") ? (dictionary["plan"] as string) : "standard"),
			Balance = AsInt(dictionary, "balance"),
			SubscriptionUntil = AsDate(dictionary, "subscription_until"),
			BackupCount = AsInt(dictionary, "backup_count")
		};
	}

	public ChangeResult ApplyHwidChange(object components, object oldState, object newState, out string error)
	{
		error = null;
		try
		{
			string jsonBody = new JavaScriptSerializer().Serialize(new Dictionary<string, object>
			{
				["components"] = components ?? new Dictionary<string, object>(),
				["old_state"] = oldState ?? new Dictionary<string, object>(),
				["new_state"] = newState ?? new Dictionary<string, object>()
			});
			string respText;
			int num = HttpJson("POST", "***REDACTED***", requiresAuth: true, jsonBody, out respText);
			switch (num)
			{
			case 402:
				error = "402";
				return null;
			default:
				error = "hwid/change: HTTP " + num + (string.IsNullOrEmpty(respText) ? "" : (": " + respText));
				return null;
			case 200:
			case 201:
			{
				if (!(JsonDecode(respText) is Dictionary<string, object> dictionary))
				{
					error = "hwid/change: bad response";
					return null;
				}
				ChangeResult changeResult = new ChangeResult();
				changeResult.ChangeId = (dictionary.ContainsKey("change_id") ? (dictionary["change_id"] as string) : null);
				changeResult.BalanceAfter = AsInt(dictionary, "balance_after");
				changeResult.Plan = (dictionary.ContainsKey("plan") ? (dictionary["plan"] as string) : null);
				changeResult.BackupCount = AsInt(dictionary, "backup_count");
				_balance = changeResult.BalanceAfter;
				if (!string.IsNullOrEmpty(changeResult.Plan))
				{
					_plan = changeResult.Plan;
				}
				_backupCount = changeResult.BackupCount;
				return changeResult;
			}
			}
		}
		catch (Exception ex)
		{
			error = ex.Message;
			return null;
		}
	}

	public HistoryPage GetHistory(int page, int size, out string error)
	{
		error = null;
		try
		{
			string respText;
			int num = HttpJson("GET", "***REDACTED***" + page + "&size=" + size, requiresAuth: true, null, out respText);
			if (num != 200)
			{
				error = "history: HTTP " + num;
				return null;
			}
			if (!(JsonDecode(respText) is Dictionary<string, object> dictionary))
			{
				error = "history: bad response";
				return null;
			}
			HistoryPage historyPage = new HistoryPage();
			historyPage.Page = AsInt(dictionary, "page");
			historyPage.PageSize = AsInt(dictionary, "page_size");
			historyPage.Total = AsInt(dictionary, "total");
			object[] array = (dictionary.ContainsKey("items") ? (dictionary["items"] as object[]) : null);
			if (array != null)
			{
				object[] array2 = array;
				for (int i = 0; i < array2.Length; i++)
				{
					if (array2[i] is Dictionary<string, object> dictionary2)
					{
						HistoryItem historyItem = new HistoryItem();
						historyItem.Id = (dictionary2.ContainsKey("id") ? (dictionary2["id"] as string) : null);
						historyItem.Kind = (dictionary2.ContainsKey("kind") ? (dictionary2["kind"] as string) : null);
						historyItem.Label = (dictionary2.ContainsKey("label") ? (dictionary2["label"] as string) : null);
						historyItem.ComputerName = (dictionary2.ContainsKey("computer_name") ? (dictionary2["computer_name"] as string) : null);
						string text = (dictionary2.ContainsKey("created_at") ? (dictionary2["created_at"] as string) : null);
						if (!string.IsNullOrEmpty(text))
						{
							DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out historyItem.CreatedAt);
						}
						historyItem.Restorable = dictionary2.ContainsKey("restorable") && dictionary2["restorable"] is bool && (bool)dictionary2["restorable"];
						historyPage.Items.Add(historyItem);
					}
				}
			}
			return historyPage;
		}
		catch (Exception ex)
		{
			error = ex.Message;
			return null;
		}
	}

	public RestoreResult Restore(string changeId, object oldState, out string error)
	{
		error = null;
		try
		{
			string jsonBody = "{}";
			if (oldState != null)
			{
				jsonBody = JsonEncode(new Dictionary<string, object> { ["old_state"] = oldState });
			}
			string respText;
			int num = HttpJson("POST", "***REDACTED***" + Uri.EscapeDataString(changeId), requiresAuth: true, jsonBody, out respText);
			switch (num)
			{
			case 402:
				error = "402";
				return null;
			default:
				error = "restore: HTTP " + num + (string.IsNullOrEmpty(respText) ? "" : (": " + respText));
				return null;
			case 200:
			case 201:
			{
				if (!(JsonDecode(respText) is Dictionary<string, object> dictionary))
				{
					error = "restore: bad response";
					return null;
				}
				RestoreResult restoreResult = new RestoreResult();
				restoreResult.Label = (dictionary.ContainsKey("label") ? (dictionary["label"] as string) : null);
				restoreResult.StateSnapshot = (dictionary.ContainsKey("state_snapshot") ? (dictionary["state_snapshot"] as Dictionary<string, object>) : null);
				restoreResult.BalanceAfter = AsInt(dictionary, "balance_after");
				restoreResult.Plan = (dictionary.ContainsKey("plan") ? (dictionary["plan"] as string) : null);
				_balance = restoreResult.BalanceAfter;
				if (!string.IsNullOrEmpty(restoreResult.Plan))
				{
					_plan = restoreResult.Plan;
				}
				return restoreResult;
			}
			}
		}
		catch (Exception ex)
		{
			error = ex.Message;
			return null;
		}
	}

	public VersionInfo GetVersion(out string error)
	{
		error = null;
		try
		{
			string respText;
			int num = HttpJson("GET", "***REDACTED***", requiresAuth: false, null, out respText);
			if (num != 200)
			{
				error = "version: HTTP " + num;
				return null;
			}
			if (!(JsonDecode(respText) is Dictionary<string, object> dictionary))
			{
				error = "version: bad response";
				return null;
			}
			return new VersionInfo
			{
				Latest = (dictionary.ContainsKey("latest") ? (dictionary["latest"] as string) : null),
				CriticalSince = (dictionary.ContainsKey("critical_since") ? (dictionary["critical_since"] as string) : null),
				DownloadUrl = (dictionary.ContainsKey("download_url") ? (dictionary["download_url"] as string) : null),
				ChangelogUrl = (dictionary.ContainsKey("changelog_url") ? (dictionary["changelog_url"] as string) : null),
				BinaryUrl = (dictionary.ContainsKey("binary_url") ? (dictionary["binary_url"] as string) : null),
				Sha256 = (dictionary.ContainsKey("sha256") ? (dictionary["sha256"] as string) : null),
				Size = AsLong(dictionary, "size")
			};
		}
		catch (Exception ex)
		{
			error = ex.Message;
			return null;
		}
	}

	public void PostDiagnosticsAsync(HwidState state, string trigger)
	{
		List<DiagEvent> failures = Diag.Snapshot();
		if (failures == null || failures.Count == 0 || !HasTokens)
		{
			return;
		}
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				Dictionary<string, object> dictionary = new Dictionary<string, object>
				{
					["client_version"] = "3.9.1",
					["trigger"] = (string.IsNullOrEmpty(trigger) ? "read" : trigger),
					["os"] = Identity.GetOsInfo()
				};
				List<object> list = new List<object>();
				foreach (DiagEvent item in failures)
				{
					list.Add(new Dictionary<string, object>
					{
						["param"] = item.param,
						["target"] = item.target,
						["reason"] = item.reason
					});
				}
				dictionary["failures"] = list;
				if (state != null)
				{
					Dictionary<string, object> dictionary2 = new Dictionary<string, object>
					{
						["machine_guid"] = state.machine_guid,
						["hw_profile_guid"] = state.hw_profile_guid,
						["product_id"] = state.product_id,
						["computer_name"] = state.computer_name,
						["macs_count"] = ((state.macs != null) ? state.macs.Count : 0),
						["volumes_count"] = ((state.volumes != null) ? state.volumes.Count : 0),
						["disk_ids_count"] = ((state.disk_ids != null) ? state.disk_ids.Count : 0),
						["disk_ids_changed"] = Hwid.LastDiskIdsChanged,
						["disk_ids_rolled_back"] = Hwid.LastDiskIdsRolledBack
					};
					int num = 0;
					for (int i = 0; i < failures.Count; i++)
					{
						string reason = failures[i].reason;
						if (reason != null && (reason.StartsWith("skipped_bitlocker") || reason.StartsWith("skipped_storage_spaces")))
						{
							num++;
						}
					}
					dictionary2["disk_ids_skipped"] = num;
					dictionary["values"] = dictionary2;
				}
				string jsonBody = JsonEncode(dictionary);
				HttpJson("POST", "***REDACTED***", requiresAuth: true, jsonBody, out var _);
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	public void PostClientDiagnostics(string hardwareId, string trigger, string errorDetail)
	{
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				HttpJson("POST", "***REDACTED***", requiresAuth: false, JsonEncode(BuildClientDiagPayload(hardwareId, trigger, errorDetail)), out var _);
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	public bool PostClientDiagnosticsSync(string hardwareId, string trigger, string errorDetail, out string sendError)
	{
		sendError = null;
		try
		{
			string respText;
			int num = HttpJson("POST", "***REDACTED***", requiresAuth: false, JsonEncode(BuildClientDiagPayload(hardwareId, trigger, errorDetail)), out respText);
			if (num == 200 || num == 204)
			{
				return true;
			}
			sendError = "HTTP " + num;
			return false;
		}
		catch (Exception ex)
		{
			sendError = ex.Message;
			return false;
		}
	}

	private Dictionary<string, object> BuildClientDiagPayload(string hardwareId, string trigger, string errorDetail)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["client_version"] = "3.9.1";
		dictionary["trigger"] = (string.IsNullOrEmpty(trigger) ? "bootstrap" : trigger);
		dictionary["hardware_id"] = hardwareId;
		dictionary["os"] = Identity.GetOsInfo();
		List<object> list = new List<object>();
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
		dictionary2["param"] = (string.IsNullOrEmpty(trigger) ? "bootstrap" : trigger);
		dictionary2["target"] = "connection";
		string value = (string.IsNullOrEmpty(errorDetail) ? "unknown" : ((errorDetail.Length > 200) ? errorDetail.Substring(0, 200) : errorDetail));
		dictionary2["reason"] = value;
		list.Add(dictionary2);
		foreach (DiagEvent item in Diag.Snapshot())
		{
			Dictionary<string, object> dictionary3 = new Dictionary<string, object>();
			dictionary3["param"] = item.param;
			dictionary3["target"] = item.target;
			dictionary3["reason"] = item.reason;
			list.Add(dictionary3);
		}
		dictionary["failures"] = list;
		Dictionary<string, object> dictionary4 = new Dictionary<string, object>();
		dictionary4["fingerprint"] = hardwareId;
		dictionary4["tls_note"] = LastApiTlsNote;
		dictionary4["version_blocked"] = VersionBlocked;
		dictionary4["has_tokens"] = HasTokens;
		dictionary4["report"] = errorDetail;
		dictionary["context"] = dictionary4;
		return dictionary;
	}

	public bool Ping()
	{
		try
		{
			string respText;
			int num = HttpJson("GET", "***REDACTED***", requiresAuth: false, null, out respText);
			return num == 200 || num == 204;
		}
		catch
		{
			return false;
		}
	}

	public bool FastPing(int timeoutMs)
	{
		HttpWebRequest httpWebRequest;
		try
		{
			httpWebRequest = (HttpWebRequest)WebRequest.Create("***REDACTED***");
		}
		catch
		{
			return false;
		}
		httpWebRequest.Method = "GET";
		httpWebRequest.Accept = "application/json";
		httpWebRequest.UserAgent = "HwidChanger/3.9.1";
		httpWebRequest.Timeout = timeoutMs;
		httpWebRequest.ReadWriteTimeout = timeoutMs;
		httpWebRequest.KeepAlive = false;
		httpWebRequest.AllowAutoRedirect = false;
		httpWebRequest.ContentLength = 0L;
		HttpWebResponse httpWebResponse = null;
		try
		{
			httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			int statusCode = (int)httpWebResponse.StatusCode;
			return statusCode == 200 || statusCode == 204;
		}
		catch (WebException ex)
		{
			httpWebResponse = ex.Response as HttpWebResponse;
			if (httpWebResponse == null)
			{
				LastBootstrapError = "health probe: " + ex.Status.ToString() + " (" + ex.Message + ")";
				LastBootstrapErrorAt = DateTime.Now;
				return false;
			}
			int statusCode2 = (int)httpWebResponse.StatusCode;
			return statusCode2 == 200 || statusCode2 == 204 || statusCode2 == 426;
		}
		catch (Exception ex2)
		{
			LastBootstrapError = "health probe: " + ex2.Message;
			LastBootstrapErrorAt = DateTime.Now;
			return false;
		}
		finally
		{
			try
			{
				httpWebResponse?.Close();
			}
			catch
			{
			}
		}
	}

	public void RefreshDevice()
	{
		string error;
		DeviceInfo me = GetMe(out error);
		if (me != null)
		{
			ApplyDevice(me);
		}
	}

	public void RefreshDevice(DeviceInfo d)
	{
		ApplyDevice(d);
	}

	private void ApplyDevice(DeviceInfo d)
	{
		if (d != null)
		{
			if (!string.IsNullOrEmpty(d.Uid))
			{
				_uid = d.Uid;
			}
			_plan = d.Plan ?? _plan ?? "standard";
			_balance = d.Balance;
			_subscriptionUntil = d.SubscriptionUntil;
			_backupCount = d.BackupCount;
			SaveTokens();
		}
	}

	private int HttpJson(string method, string url, bool requiresAuth, string jsonBody, out string respText)
	{
		int num = HttpJsonCore(method, url, requiresAuth, jsonBody, out respText);
		if (num == 401 && requiresAuth && !string.IsNullOrEmpty(_refreshToken) && TryRefresh())
		{
			num = HttpJsonCore(method, url, requiresAuth, jsonBody, out respText);
		}
		return num;
	}

	private int HttpJsonCore(string method, string url, bool requiresAuth, string jsonBody, out string respText)
	{
		respText = "";
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
		httpWebRequest.Method = method;
		httpWebRequest.Accept = "application/json";
		httpWebRequest.UserAgent = "HwidChanger/3.9.1";
		httpWebRequest.Timeout = 12000;
		httpWebRequest.ReadWriteTimeout = 12000;
		httpWebRequest.KeepAlive = false;
		if (requiresAuth && !string.IsNullOrEmpty(_accessToken))
		{
			httpWebRequest.Headers["Authorization"] = "Bearer " + _accessToken;
		}
		if (jsonBody == null)
		{
			goto IL_00e9;
		}
		switch (method)
		{
		case "POST":
		case "PUT":
		case "PATCH":
			break;
		default:
			goto IL_00e9;
		}
		httpWebRequest.ContentType = "application/json; charset=utf-8";
		byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
		httpWebRequest.ContentLength = bytes.Length;
		using (Stream stream = httpWebRequest.GetRequestStream())
		{
			stream.Write(bytes, 0, bytes.Length);
		}
		goto IL_00f1;
		IL_00e9:
		httpWebRequest.ContentLength = 0L;
		goto IL_00f1;
		IL_00f1:
		HttpWebResponse httpWebResponse;
		try
		{
			httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
		}
		catch (WebException ex)
		{
			httpWebResponse = ex.Response as HttpWebResponse;
			if (httpWebResponse == null)
			{
				throw;
			}
		}
		try
		{
			int statusCode = (int)httpWebResponse.StatusCode;
			using (Stream stream2 = httpWebResponse.GetResponseStream())
			{
				if (stream2 != null)
				{
					using StreamReader streamReader = new StreamReader(stream2, Encoding.UTF8);
					respText = streamReader.ReadToEnd();
				}
			}
			if (statusCode == 426)
			{
				VersionBlocked = true;
				try
				{
					if (JsonDecode(respText) is Dictionary<string, object> dictionary && dictionary.ContainsKey("download_url"))
					{
						VersionBlockUrl = dictionary["download_url"] as string;
					}
				}
				catch
				{
				}
				if (string.IsNullOrEmpty(VersionBlockUrl))
				{
					VersionBlockUrl = "***REDACTED***";
				}
			}
			return statusCode;
		}
		finally
		{
			try
			{
				httpWebResponse.Close();
			}
			catch
			{
			}
		}
	}

	private static string JsonEncode(object o)
	{
		return new JavaScriptSerializer().Serialize(o);
	}

	private static object JsonDecode(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		return new JavaScriptSerializer().DeserializeObject(text);
	}

	private static int AsInt(Dictionary<string, object> d, string key)
	{
		if (d == null || !d.ContainsKey(key) || d[key] == null)
		{
			return 0;
		}
		try
		{
			return Convert.ToInt32(d[key], CultureInfo.InvariantCulture);
		}
		catch
		{
			return 0;
		}
	}

	private static long AsLong(Dictionary<string, object> d, string key)
	{
		if (d == null || !d.ContainsKey(key) || d[key] == null)
		{
			return 0L;
		}
		try
		{
			return Convert.ToInt64(d[key], CultureInfo.InvariantCulture);
		}
		catch
		{
			return 0L;
		}
	}

	private static DateTime? AsDate(Dictionary<string, object> d, string key)
	{
		if (d == null || !d.ContainsKey(key) || d[key] == null)
		{
			return null;
		}
		string text = d[key] as string;
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var result))
		{
			return result;
		}
		return null;
	}
}
