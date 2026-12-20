using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace HwidChanger;

public class MainForm : Form
{
	private enum BtnIcon
	{
		Card,
		Bolt,
		Restore
	}

	private HwidState _state;

	private string _hwidShort;

	private string _macShort;

	private string _diskShort;

	private string _gpuShort;

	private string _biosShort;

	private bool _backupCreated;

	private string _statusText = "";

	private Color _statusColor = Theme.SuccessGreen;

	private bool _hasError;

	private bool _busy;

	private Rectangle _rectMin;

	private Rectangle _rectClose;

	private Rectangle _rectBtnApply;

	private Rectangle _rectBtnRestore;

	private Rectangle _rectLangBtn;

	private Rectangle _rectPay;

	private Rectangle _rectHwidCopy;

	private Rectangle _rectUid;

	private Rectangle _rectVersion;

	private Rectangle _rectToast;

	private Rectangle _rectUpdateLink;

	private Rectangle _rectUpdateAvail;

	private Rectangle _rectDiagLink;

	private bool _hoverApply;

	private bool _hoverRestore;

	private bool _hoverPay;

	private bool _pressedApply;

	private bool _pressedRestore;

	private bool _pressedPay;

	private bool _hoverMin;

	private bool _hoverClose;

	private bool _hoverLang;

	private bool _hoverHwidCopy;

	private bool _hoverUid;

	private bool _hoverVersion;

	private bool _hoverToast;

	private bool _hoverUpdateLink;

	private bool _hoverUpdateAvail;

	private bool _hoverDiagLink;

	private bool _langMenuOpen;

	private int _langHoverIdx = -1;

	private Rectangle _rectLangMenu;

	private Rectangle[] _langItemRects = new Rectangle[0];

	private Icon _iconSmall;

	private System.Windows.Forms.Timer _statusTimer;

	private bool _showProgress;

	private int _progressPct;

	private string _progressMsg = "";

	private ApiClient _api;

	private bool _online;

	private string _toastUrl;

	private System.Windows.Forms.Timer _heartbeatTimer;

	private ConnectionWatcher _watcher;

	private System.Windows.Forms.Timer _dotsTimer;

	private int _dotPhase;

	private SseClient _sse;

	private bool _critUpdateShown;

	private const int ConnErrorGraceSec = 15;

	private const int PostOpQuietSec = 60;

	private DateTime _offlineSince = DateTime.MinValue;

	private DateTime _suppressConnErrorUntil = DateTime.MinValue;

	private bool _connError;

	private NetworkAddressChangedEventHandler _netAddrChangedHandler;

	private NetworkAvailabilityChangedEventHandler _netAvailChangedHandler;

	private DateTime _lastNetWakePoll = DateTime.MinValue;

	private bool _critUpdateRequired;

	private string _critUpdateUrl;

	private bool _updateAvailable;

	private string _updateAvailUrl;

	private string _updateAvailLatest;

	private VersionInfo _latestVersion;

	private bool _updateInProgress;

	private bool _diagSentOnce;

	private static readonly Color DisabledBg = Color.FromArgb(24, 31, 43);

	private static readonly Color DisabledBorder = Color.FromArgb(38, 48, 64);

	private static readonly Color DisabledText = Color.FromArgb(88, 100, 118);

	public MainForm()
	{
		Text = "HwidChanger";
		base.FormBorderStyle = FormBorderStyle.None;
		base.ClientSize = new Size(760, 320);
		base.StartPosition = FormStartPosition.CenterScreen;
		BackColor = Theme.BgOuter;
		DoubleBuffered = true;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Native.ApplyRoundRegion(this, 12);
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("HwidChanger.ico");
			if (stream != null)
			{
				base.Icon = new Icon(stream);
				_iconSmall = new Icon(base.Icon, 20, 20);
			}
		}
		catch
		{
		}
		base.MouseDown += OnMouseDown;
		base.MouseMove += OnMouseMove;
		base.MouseUp += OnMouseUp;
		base.MouseLeave += delegate
		{
			_hoverApply = (_hoverRestore = (_hoverPay = (_hoverMin = (_hoverClose = (_hoverLang = (_hoverHwidCopy = (_hoverUid = (_hoverVersion = (_hoverToast = (_hoverUpdateLink = (_hoverUpdateAvail = (_hoverDiagLink = false))))))))))));
			Invalidate();
		};
		_dotsTimer = new System.Windows.Forms.Timer();
		_dotsTimer.Interval = 500;
		_dotsTimer.Tick += DotsTick;
		_statusTimer = new System.Windows.Forms.Timer();
		_statusTimer.Interval = 5000;
		_statusTimer.Tick += delegate
		{
			_statusTimer.Stop();
			if (!_online)
			{
				if (_critUpdateRequired)
				{
					_statusText = L.UpdateRequiredStatus;
					_statusColor = Color.FromArgb(255, 130, 100);
				}
				else
				{
					_statusText = L.Connecting + new string('.', _dotPhase + 1);
					_statusColor = Color.FromArgb(255, 180, 100);
				}
			}
			else
			{
				_statusText = "";
			}
			_backupCreated = false;
			_toastUrl = null;
			Invalidate();
		};
		RefreshHardware();
		if (!Hwid.IsAdmin())
		{
			Toast(L.AdminRunAs, err: true);
		}
		_api = new ApiClient();
		_heartbeatTimer = new System.Windows.Forms.Timer();
		_heartbeatTimer.Interval = 300000;
		_heartbeatTimer.Tick += delegate
		{
			DoHeartbeatAsync();
		};
		try
		{
			ServicePointManager.DnsRefreshTimeout = 0;
		}
		catch
		{
		}
		_watcher = new ConnectionWatcher(_api, () => Identity.GetHardwareId(), () => Identity.GetOsInfo());
		_watcher.OnOnline += delegate
		{
			BeginInvokeSafe(delegate
			{
				SetOnline(online: true);
				DoVersionCheckAsync();
			});
		};
		_watcher.OnOffline += delegate
		{
			BeginInvokeSafe(delegate
			{
				SetOnline(online: false);
			});
		};
		_watcher.OnVersionBlocked += delegate
		{
			BeginInvokeSafe(delegate
			{
				if (_api != null && _api.VersionBlocked)
				{
					_critUpdateRequired = true;
					_critUpdateUrl = _api.VersionBlockUrl;
					_statusText = L.UpdateRequiredStatus;
					_statusColor = Color.FromArgb(255, 130, 100);
					Invalidate();
					DoVersionCheckAsync();
				}
			});
		};
		SetOnline(online: false);
		base.Shown += delegate
		{
			LoadWmiCardsAsync();
			if (_watcher != null)
			{
				_watcher.Start();
			}
		};
		_netAddrChangedHandler = delegate
		{
			OnNetworkChanged();
		};
		_netAvailChangedHandler = delegate
		{
			OnNetworkChanged();
		};
		try
		{
			NetworkChange.NetworkAddressChanged += _netAddrChangedHandler;
			NetworkChange.NetworkAvailabilityChanged += _netAvailChangedHandler;
		}
		catch
		{
		}
	}

	private void DotsTick(object _, EventArgs __)
	{
		if (_online || _critUpdateRequired)
		{
			return;
		}
		if (_showProgress)
		{
			_offlineSince = DateTime.Now;
			_suppressConnErrorUntil = DateTime.Now.AddSeconds(60.0);
			return;
		}
		if (DateTime.Now < _suppressConnErrorUntil)
		{
			_offlineSince = DateTime.Now;
		}
		else if (!_connError && _offlineSince != DateTime.MinValue && (DateTime.Now - _offlineSince).TotalSeconds >= 15.0)
		{
			_connError = true;
		}
		_dotPhase = (_dotPhase + 1) % 3;
		Invalidate();
	}

	private void StartSse()
	{
		if (_sse != null || _api == null || !_api.HasTokens)
		{
			return;
		}
		ApiClient capturedApi = _api;
		ConnectionWatcher capturedWatcher = _watcher;
		_sse = new SseClient("***REDACTED***", () => capturedApi.GetAccessTokenForSse(), delegate(Dictionary<string, object> evt)
		{
			BeginInvokeSafe(delegate
			{
				HandleSseEvent(evt);
			});
		}, delegate
		{
			if (capturedWatcher != null)
			{
				capturedWatcher.ReportFailure();
			}
		});
		_sse.Start();
	}

	private void StopSse()
	{
		if (_sse != null)
		{
			try
			{
				_sse.Stop();
			}
			catch
			{
			}
			_sse = null;
		}
	}

	private void HandleSseEvent(Dictionary<string, object> evt)
	{
		if (evt != null && !((evt.ContainsKey("type") ? (evt["type"] as string) : null) != "state"))
		{
			DeviceInfo deviceInfo = new DeviceInfo();
			deviceInfo.Id = (evt.ContainsKey("id") ? (evt["id"] as string) : null);
			deviceInfo.Uid = (evt.ContainsKey("uid") ? (evt["uid"] as string) : null);
			deviceInfo.Plan = (evt.ContainsKey("plan") ? (evt["plan"] as string) : "standard");
			deviceInfo.Balance = AsIntStatic(evt, "balance");
			deviceInfo.SubscriptionUntil = AsDateStatic(evt, "subscription_until");
			deviceInfo.BackupCount = AsIntStatic(evt, "backup_count");
			if (_api != null)
			{
				_api.RefreshDevice(deviceInfo);
			}
			Invalidate();
		}
	}

	private static int AsIntStatic(Dictionary<string, object> obj, string key)
	{
		if (obj == null || !obj.ContainsKey(key) || obj[key] == null)
		{
			return 0;
		}
		try
		{
			return Convert.ToInt32(obj[key], CultureInfo.InvariantCulture);
		}
		catch
		{
			return 0;
		}
	}

	private static DateTime? AsDateStatic(Dictionary<string, object> obj, string key)
	{
		if (obj == null || !obj.ContainsKey(key))
		{
			return null;
		}
		string text = obj[key] as string;
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var result))
		{
			return result;
		}
		return null;
	}

	private void DoHeartbeatAsync()
	{
		Thread thread = new Thread((ThreadStart)delegate
		{
			DeviceInfo info = null;
			try
			{
				info = _api.Heartbeat(out var _);
			}
			catch
			{
				info = null;
			}
			BeginInvokeSafe(delegate
			{
				if (info != null)
				{
					_api.RefreshDevice(info);
					Invalidate();
				}
				else if (_watcher != null)
				{
					_watcher.ReportFailure();
				}
			});
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void OnNetworkChanged()
	{
		try
		{
			BeginInvoke((Action)delegate
			{
				DateTime utcNow = DateTime.UtcNow;
				if (!((utcNow - _lastNetWakePoll).TotalMilliseconds < 500.0))
				{
					_lastNetWakePoll = utcNow;
					if (_watcher != null)
					{
						if (_online)
						{
							_watcher.ReportFailure();
						}
						else
						{
							_watcher.PokeNow();
						}
					}
				}
			});
		}
		catch
		{
		}
	}

	private void DoVersionCheckAsync()
	{
		Thread thread = new Thread((ThreadStart)delegate
		{
			VersionInfo info = null;
			try
			{
				info = _api.GetVersion(out var _);
			}
			catch
			{
			}
			if (info != null)
			{
				Updates.CheckResult cr = Updates.Check("3.9.1", info);
				BeginInvokeSafe(delegate
				{
					if (cr != null)
					{
						_latestVersion = info;
						if (cr.IsCritical)
						{
							_critUpdateRequired = true;
							_critUpdateUrl = cr.DownloadUrl;
							if (!_online)
							{
								_statusText = L.UpdateRequiredStatus;
								_statusColor = Color.FromArgb(255, 130, 100);
							}
							if (!_critUpdateShown)
							{
								_critUpdateShown = true;
								ShowCriticalUpdateModal(cr.DownloadUrl);
							}
							Invalidate();
						}
						else if (cr.UpdateAvailable && !string.IsNullOrEmpty(cr.Latest))
						{
							_updateAvailable = true;
							_updateAvailUrl = cr.DownloadUrl;
							_updateAvailLatest = cr.Latest;
							ToastUrl(string.Format(L.UpdateAvailableFmt, cr.Latest), err: false, cr.DownloadUrl);
							Invalidate();
						}
					}
				});
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void ShowCriticalUpdateModal(string downloadUrl)
	{
		using UpdateRequiredForm updateRequiredForm = new UpdateRequiredForm(downloadUrl);
		if (updateRequiredForm.ShowDialog(this) == DialogResult.OK)
		{
			StartSelfUpdate(downloadUrl);
		}
	}

	private void SetOnline(bool online)
	{
		_online = online;
		if (online)
		{
			if (_heartbeatTimer != null)
			{
				_heartbeatTimer.Start();
			}
			if (_dotsTimer != null)
			{
				_dotsTimer.Stop();
			}
			StartSse();
			if (!_hasError && (_statusTimer == null || !_statusTimer.Enabled))
			{
				_statusText = "";
			}
			_offlineSince = DateTime.MinValue;
			_connError = false;
		}
		else
		{
			if (_heartbeatTimer != null)
			{
				_heartbeatTimer.Stop();
			}
			StopSse();
			if (_offlineSince == DateTime.MinValue)
			{
				_offlineSince = DateTime.Now;
			}
			if (_critUpdateRequired)
			{
				_statusText = L.UpdateRequiredStatus;
				_statusColor = Color.FromArgb(255, 130, 100);
				if (_dotsTimer != null)
				{
					_dotsTimer.Stop();
				}
			}
			else
			{
				_dotPhase = 0;
				_statusText = L.Connecting + ".";
				_statusColor = Color.FromArgb(255, 180, 100);
				if (_dotsTimer != null)
				{
					_dotsTimer.Start();
				}
			}
			_backupCreated = false;
			if (_statusTimer != null)
			{
				_statusTimer.Stop();
			}
			_toastUrl = null;
		}
		Invalidate();
	}

	private void CloseLangPopup()
	{
		if (_langMenuOpen)
		{
			_langMenuOpen = false;
			_langHoverIdx = -1;
			Invalidate();
		}
	}

	private void ShowLangMenu()
	{
		_langMenuOpen = !_langMenuOpen;
		_langHoverIdx = -1;
		if (_langMenuOpen)
		{
			int num = L.Supported.Length;
			int num2 = (num + 2 - 1) / 2;
			int num3 = 316;
			int num4 = 16 + num2 * 34 + (num2 - 1) * 2;
			int num5 = Math.Max(8, _rectLangBtn.Right - num3);
			int num6 = Math.Min(base.ClientSize.Height - num4 - 8, _rectLangBtn.Bottom + 6);
			_rectLangMenu = new Rectangle(num5, num6, num3, num4);
			_langItemRects = new Rectangle[num];
			for (int i = 0; i < num; i++)
			{
				int num7 = i / 2;
				int num8 = i % 2;
				_langItemRects[i] = new Rectangle(num5 + 8 + num8 * 152, num6 + 8 + num7 * 36, 148, 34);
			}
		}
		Invalidate();
	}

	private void SetLang(string lang)
	{
		if (L.IsSupported(lang) && !(L.Lang == lang))
		{
			L.Lang = lang;
			L.Save();
			if (_critUpdateRequired)
			{
				_statusText = L.UpdateRequiredStatus;
			}
			Invalidate();
		}
	}

	public void RestoreFromTray()
	{
		if (!base.Visible)
		{
			Show();
		}
		if (base.WindowState == FormWindowState.Minimized)
		{
			base.WindowState = FormWindowState.Normal;
		}
		base.TopMost = true;
		base.TopMost = false;
		Activate();
		BringToFront();
	}

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		try
		{
			StopSse();
		}
		catch
		{
		}
		try
		{
			CloseLangPopup();
		}
		catch
		{
		}
		try
		{
			if (_iconSmall != null)
			{
				_iconSmall.Dispose();
				_iconSmall = null;
			}
		}
		catch
		{
		}
		try
		{
			if (_statusTimer != null)
			{
				_statusTimer.Stop();
				_statusTimer.Dispose();
				_statusTimer = null;
			}
		}
		catch
		{
		}
		try
		{
			if (_dotsTimer != null)
			{
				_dotsTimer.Stop();
				_dotsTimer.Dispose();
				_dotsTimer = null;
			}
		}
		catch
		{
		}
		try
		{
			if (_heartbeatTimer != null)
			{
				_heartbeatTimer.Stop();
				_heartbeatTimer.Dispose();
				_heartbeatTimer = null;
			}
		}
		catch
		{
		}
		try
		{
			if (_watcher != null)
			{
				_watcher.Stop();
				_watcher = null;
			}
		}
		catch
		{
		}
		try
		{
			if (_netAddrChangedHandler != null)
			{
				NetworkChange.NetworkAddressChanged -= _netAddrChangedHandler;
			}
			if (_netAvailChangedHandler != null)
			{
				NetworkChange.NetworkAvailabilityChanged -= _netAvailChangedHandler;
			}
		}
		catch
		{
		}
		base.OnFormClosed(e);
	}

	private void RefreshHardware()
	{
		try
		{
			Diag.Reset();
			_state = Hwid.ReadState();
			_hwidShort = Hardware.FormatHwidShort(_state);
			_macShort = Hardware.MacShort(_state);
			if (string.IsNullOrEmpty(_diskShort))
			{
				_diskShort = "…";
			}
			if (string.IsNullOrEmpty(_gpuShort))
			{
				_gpuShort = "…";
			}
			if (string.IsNullOrEmpty(_biosShort))
			{
				_biosShort = "…";
			}
		}
		catch (Exception ex)
		{
			AppLog.Error("RefreshHardware failed", ex);
			_hwidShort = "—";
			Toast(L.ReadError + ex.Message, err: true);
			return;
		}
		if (!_diagSentOnce && _api != null)
		{
			_diagSentOnce = true;
			_api.PostDiagnosticsAsync(_state, "read");
		}
		Invalidate();
	}

	private void LoadWmiCardsAsync()
	{
		Thread thread = new Thread((ThreadStart)delegate
		{
			string d = Hardware.DiskShort();
			string g = Hardware.GpuShort();
			string b = Hardware.BiosShort();
			BeginInvokeSafe(delegate
			{
				_diskShort = d;
				_gpuShort = g;
				_biosShort = b;
				Invalidate();
			});
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void OnMouseDown(object sender, MouseEventArgs e)
	{
		if (e.Button != MouseButtons.Left)
		{
			return;
		}
		if (_langMenuOpen)
		{
			for (int i = 0; i < _langItemRects.Length; i++)
			{
				if (_langItemRects[i].Contains(e.Location))
				{
					string lang = L.Supported[i];
					CloseLangPopup();
					SetLang(lang);
					return;
				}
			}
			CloseLangPopup();
			if (_rectLangBtn.Width > 0 && _rectLangBtn.Contains(e.Location))
			{
				return;
			}
		}
		if (_rectLangBtn.Width > 0 && _rectLangBtn.Contains(e.Location))
		{
			ShowLangMenu();
			return;
		}
		if (_rectClose.Contains(e.Location))
		{
			Close();
			return;
		}
		if (_rectMin.Contains(e.Location))
		{
			base.WindowState = FormWindowState.Minimized;
			return;
		}
		if (_rectHwidCopy.Width > 0 && _rectHwidCopy.Contains(e.Location))
		{
			CopyHwid();
			return;
		}
		if (_rectPay.Contains(e.Location))
		{
			_pressedPay = true;
			Invalidate();
			return;
		}
		if (!_showProgress && _rectVersion.Width > 0 && _rectVersion.Contains(e.Location))
		{
			OpenUrl("***REDACTED***" + L.Lang + "/download#changelog");
			return;
		}
		if (!_showProgress && _rectUpdateAvail.Width > 0 && _rectUpdateAvail.Contains(e.Location))
		{
			StartSelfUpdate(_updateAvailUrl);
			return;
		}
		if (!_showProgress && _rectDiagLink.Width > 0 && _rectDiagLink.Contains(e.Location))
		{
			OpenDiagnosticsCore(_hasError ? "error" : "manual");
			return;
		}
		if (!_showProgress && !string.IsNullOrEmpty(_toastUrl) && _rectToast.Width > 0 && _rectToast.Contains(e.Location))
		{
			StartSelfUpdate(_toastUrl);
			return;
		}
		if (_critUpdateRequired && _rectUpdateLink.Width > 0 && _rectUpdateLink.Contains(e.Location))
		{
			StartSelfUpdate(_critUpdateUrl);
			return;
		}
		if (_online)
		{
			if (_rectUid.Width > 0 && _rectUid.Contains(e.Location))
			{
				CopyUid();
				return;
			}
			if (!_busy && _rectBtnApply.Contains(e.Location))
			{
				_pressedApply = true;
				Invalidate();
				return;
			}
			if (!_busy && _api != null && _api.BackupCount > 0 && _rectBtnRestore.Contains(e.Location))
			{
				_pressedRestore = true;
				Invalidate();
				return;
			}
		}
		if (e.Y < 40)
		{
			Native.ReleaseCapture();
			Native.SendMessage(base.Handle, 161, 2, 0);
		}
	}

	private void OnMouseMove(object sender, MouseEventArgs e)
	{
		if (_langMenuOpen)
		{
			int num = -1;
			for (int i = 0; i < _langItemRects.Length; i++)
			{
				if (_langItemRects[i].Contains(e.Location))
				{
					num = i;
					break;
				}
			}
			if (num != _langHoverIdx)
			{
				_langHoverIdx = num;
				Invalidate();
			}
			Cursor = ((num >= 0 || (_rectLangBtn.Width > 0 && _rectLangBtn.Contains(e.Location))) ? Cursors.Hand : Cursors.Default);
			return;
		}
		bool hoverApply = _hoverApply;
		bool hoverRestore = _hoverRestore;
		bool hoverMin = _hoverMin;
		bool hoverClose = _hoverClose;
		bool hoverLang = _hoverLang;
		bool hoverPay = _hoverPay;
		bool hoverHwidCopy = _hoverHwidCopy;
		bool hoverUid = _hoverUid;
		bool hoverVersion = _hoverVersion;
		bool hoverToast = _hoverToast;
		bool hoverUpdateLink = _hoverUpdateLink;
		bool hoverUpdateAvail = _hoverUpdateAvail;
		bool hoverDiagLink = _hoverDiagLink;
		_hoverMin = _rectMin.Contains(e.Location);
		_hoverClose = _rectClose.Contains(e.Location);
		_hoverLang = _rectLangBtn.Width > 0 && _rectLangBtn.Contains(e.Location);
		_hoverHwidCopy = _rectHwidCopy.Width > 0 && _rectHwidCopy.Contains(e.Location);
		_hoverPay = _rectPay.Contains(e.Location);
		if (_online)
		{
			_hoverApply = !_busy && _rectBtnApply.Contains(e.Location);
			_hoverRestore = !_busy && _api != null && _api.BackupCount > 0 && _rectBtnRestore.Contains(e.Location);
			_hoverUid = _rectUid.Width > 0 && _rectUid.Contains(e.Location);
		}
		else
		{
			_hoverApply = (_hoverRestore = (_hoverUid = false));
		}
		_hoverVersion = !_showProgress && _rectVersion.Width > 0 && _rectVersion.Contains(e.Location);
		_hoverToast = !_showProgress && !string.IsNullOrEmpty(_toastUrl) && _rectToast.Width > 0 && _rectToast.Contains(e.Location);
		_hoverUpdateLink = _critUpdateRequired && _rectUpdateLink.Width > 0 && _rectUpdateLink.Contains(e.Location);
		_hoverUpdateAvail = !_showProgress && _rectUpdateAvail.Width > 0 && _rectUpdateAvail.Contains(e.Location);
		_hoverDiagLink = !_showProgress && _rectDiagLink.Width > 0 && _rectDiagLink.Contains(e.Location);
		if (hoverApply != _hoverApply || hoverRestore != _hoverRestore || hoverMin != _hoverMin || hoverClose != _hoverClose || hoverLang != _hoverLang || hoverPay != _hoverPay || hoverHwidCopy != _hoverHwidCopy || hoverUid != _hoverUid || hoverVersion != _hoverVersion || hoverToast != _hoverToast || hoverUpdateLink != _hoverUpdateLink || hoverUpdateAvail != _hoverUpdateAvail || hoverDiagLink != _hoverDiagLink)
		{
			Invalidate();
		}
		Cursor = ((_hoverApply || _hoverRestore || _hoverMin || _hoverClose || _hoverLang || _hoverPay || _hoverHwidCopy || _hoverUid || _hoverVersion || _hoverToast || _hoverUpdateLink || _hoverUpdateAvail || _hoverDiagLink) ? Cursors.Hand : Cursors.Default);
	}

	private void OpenPricing()
	{
		string text = "***REDACTED***" + L.Lang + "/payment";
		string text2 = ((_api != null) ? _api.Uid : null);
		if (!string.IsNullOrEmpty(text2))
		{
			text = text + "/" + text2;
		}
		OpenUrl(text);
	}

	private void OpenUrl(string url)
	{
		try
		{
			Process.Start(url);
		}
		catch (Exception ex)
		{
			Toast(L.Error + ex.Message, err: true);
		}
	}

	private void StartSelfUpdate(string fallbackUrl)
	{
		if (_updateInProgress)
		{
			return;
		}
		VersionInfo info = _latestVersion;
		if (info == null || string.IsNullOrEmpty(info.BinaryUrl))
		{
			string url = ((!string.IsNullOrEmpty(fallbackUrl)) ? fallbackUrl : ((info != null && !string.IsNullOrEmpty(info.DownloadUrl)) ? info.DownloadUrl : "***REDACTED***"));
			OpenUrl(url);
			return;
		}
		_updateInProgress = true;
		_showProgress = true;
		_progressPct = 0;
		_progressMsg = L.UpdateDownloading;
		Invalidate();
		Thread thread = new Thread((ThreadStart)delegate
		{
			if (SelfUpdate.TryStartUpdate(info, delegate(int pct)
			{
				ReportProgress(pct, L.UpdateDownloading);
			}, out var _))
			{
				ReportProgress(100, L.UpdateDownloading);
				BeginInvokeSafe(delegate
				{
					Application.Exit();
				});
			}
			else
			{
				BeginInvokeSafe(delegate
				{
					_updateInProgress = false;
					_showProgress = false;
					Invalidate();
					string url2 = ((info != null && !string.IsNullOrEmpty(info.DownloadUrl)) ? info.DownloadUrl : ((!string.IsNullOrEmpty(fallbackUrl)) ? fallbackUrl : "***REDACTED***"));
					OpenUrl(url2);
				});
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void CopyUid()
	{
		try
		{
			string text = ((_api != null) ? _api.Uid : null);
			if (!string.IsNullOrEmpty(text))
			{
				Clipboard.SetDataObject(text, copy: true, 3, 50);
				Toast(L.UidCopied, err: false);
			}
		}
		catch (Exception ex)
		{
			Toast(L.Error + ex.Message, err: true);
		}
	}

	private void CopyHwid()
	{
		try
		{
			if (!string.IsNullOrEmpty(_hwidShort) && !(_hwidShort == "—"))
			{
				Clipboard.SetDataObject(_hwidShort, copy: true, 3, 50);
				_hasError = false;
				_statusText = L.HwidCopied;
				_statusColor = Theme.SuccessGreen;
				_toastUrl = null;
				if (_statusTimer != null)
				{
					_statusTimer.Stop();
					_statusTimer.Interval = 2500;
					_statusTimer.Start();
				}
				Invalidate();
			}
		}
		catch (Exception ex)
		{
			Toast(L.Error + ex.Message, err: true);
		}
	}

	private void OnMouseUp(object sender, MouseEventArgs e)
	{
		bool flag = _pressedApply && _rectBtnApply.Contains(e.Location);
		bool num = _pressedRestore && _rectBtnRestore.Contains(e.Location);
		bool num2 = _pressedPay && _rectPay.Contains(e.Location);
		_pressedApply = (_pressedRestore = (_pressedPay = false));
		Invalidate();
		if (num2)
		{
			OpenPricing();
		}
		if (flag)
		{
			DoApplyChange();
		}
		if (num)
		{
			DoRestore();
		}
	}

	private void OpenDiagnostics()
	{
		OpenDiagnosticsCore("manual");
	}

	public void OpenDiagnosticsForError(string errorMessage)
	{
		if (!string.IsNullOrEmpty(errorMessage))
		{
			AppLog.Error(errorMessage);
		}
		OpenDiagnosticsCore("error");
	}

	private void OpenDiagnosticsCore(string trigger)
	{
		bool online = _online;
		string uid = ((_api != null) ? _api.Uid : null);
		bool vblocked = _api != null && _api.VersionBlocked;
		Func<Action<string>, string> collector = (Action<string> append) => NetDiag.Collect(online, uid, vblocked, append);
		DiagnosticsForm.SendDiagDelegate sendAction = null;
		if (_api != null)
		{
			string trig = (string.IsNullOrEmpty(trigger) ? "manual" : trigger);
			sendAction = delegate(string report, out string sendErr)
			{
				try
				{
					return _api.PostClientDiagnosticsSync(Identity.GetHardwareId(), trig, report, out sendErr);
				}
				catch (Exception ex)
				{
					sendErr = ex.Message;
					return false;
				}
			};
		}
		using DiagnosticsForm diagnosticsForm = new DiagnosticsForm(collector, sendAction);
		diagnosticsForm.ShowDialog(this);
	}

	private static Dictionary<string, object> HwidStateToDict(HwidState s)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["version"] = s.version;
		dictionary["captured_at"] = s.captured_at;
		dictionary["machine_guid"] = s.machine_guid;
		dictionary["hw_profile_guid"] = s.hw_profile_guid;
		dictionary["product_id"] = s.product_id;
		dictionary["sqm_machine_id"] = s.sqm_machine_id;
		dictionary["sus_client_id"] = s.sus_client_id;
		dictionary["sus_client_id_validation_b64"] = s.sus_client_id_validation_b64;
		dictionary["computer_name"] = s.computer_name;
		dictionary["active_computer_name"] = s.active_computer_name;
		dictionary["tcpip_hostname"] = s.tcpip_hostname;
		dictionary["tcpip_nv_hostname"] = s.tcpip_nv_hostname;
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
		if (s.macs != null)
		{
			foreach (KeyValuePair<string, MacInfo> mac in s.macs)
			{
				Dictionary<string, object> dictionary3 = new Dictionary<string, object>();
				dictionary3["desc"] = ((mac.Value != null) ? mac.Value.desc : null);
				dictionary3["network_address"] = ((mac.Value != null) ? mac.Value.network_address : null);
				dictionary2[mac.Key] = dictionary3;
			}
		}
		dictionary["macs"] = dictionary2;
		Dictionary<string, object> dictionary4 = new Dictionary<string, object>();
		if (s.volumes != null)
		{
			foreach (KeyValuePair<string, string> volume in s.volumes)
			{
				dictionary4[volume.Key] = volume.Value;
			}
		}
		dictionary["volumes"] = dictionary4;
		Dictionary<string, object> dictionary5 = new Dictionary<string, object>();
		if (s.disk_ids != null)
		{
			foreach (KeyValuePair<string, DiskIdInfo> disk_id in s.disk_ids)
			{
				Dictionary<string, object> dictionary6 = new Dictionary<string, object>();
				dictionary6["style"] = ((disk_id.Value != null) ? disk_id.Value.style : null);
				dictionary6["value"] = ((disk_id.Value != null) ? disk_id.Value.value : null);
				dictionary6["is_system"] = disk_id.Value != null && disk_id.Value.is_system;
				dictionary5[disk_id.Key] = dictionary6;
			}
		}
		dictionary["disk_ids"] = dictionary5;
		return dictionary;
	}

	private static Dictionary<string, object> ChangeOptionsToDict(ChangeOptions o)
	{
		return new Dictionary<string, object>
		{
			["machine_guid"] = o.MachineGuid,
			["hw_profile"] = o.HwProfile,
			["product_id"] = o.ProductId,
			["sqm"] = o.Sqm,
			["sus_client"] = o.SusClient,
			["computer_name"] = o.ComputerName,
			["macs"] = o.Macs,
			["volumes"] = o.Volumes,
			["disk_ids"] = o.DiskIds,
			["restart_net"] = o.RestartNet
		};
	}

	private void DoApplyChange()
	{
		if (_busy)
		{
			return;
		}
		if (!Hwid.IsAdmin())
		{
			Toast(L.AdminRequired, err: true);
			return;
		}
		if (!Eula.Accepted)
		{
			using (EulaForm eulaForm = new EulaForm())
			{
				if (eulaForm.ShowDialog(this) != DialogResult.OK)
				{
					Toast(L.EulaDeclined, err: true);
					return;
				}
			}
			Eula.Accept();
		}
		ChangeOptions opts;
		using (SelectComponentsForm selectComponentsForm = new SelectComponentsForm(new ChangeOptions()))
		{
			if (selectComponentsForm.ShowDialog(this) != DialogResult.OK)
			{
				return;
			}
			opts = selectComponentsForm.Options;
		}
		if (!opts.Any)
		{
			Toast(L.NothingSelected, err: true);
			return;
		}
		_busy = true;
		_hasError = false;
		_showProgress = true;
		_progressPct = 0;
		_progressMsg = L.ProgressReading;
		if (_statusTimer != null)
		{
			_statusTimer.Stop();
		}
		_statusText = "";
		Invalidate();
		bool restartedNet = opts.RestartNet;
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				AppLog.Info("ApplyChange started (all=" + opts.All + ", diskIds=" + opts.DiskIds + ", restartNet=" + opts.RestartNet + ")");
				Diag.Reset();
				ReportProgress(2, L.ProgressReading);
				HwidState hwidState = Hwid.ReadState(opts.DiskIds);
				ReportProgress(8, L.ProgressGenerating);
				HwidState hwidState2 = Hwid.RandomState(hwidState, opts);
				ReportProgress(12, L.ProgressContactingServer);
				Dictionary<string, object> components = ChangeOptionsToDict(opts);
				Dictionary<string, object> oldState = HwidStateToDict(hwidState);
				Dictionary<string, object> newState = HwidStateToDict(hwidState2);
				if (_api.ApplyHwidChange(components, oldState, newState, out var apiErr) == null)
				{
					AppLog.Error("ApplyChange API rejected: " + (apiErr ?? "?"));
					if (apiErr != "402" && _watcher != null)
					{
						_watcher.ReportFailure();
					}
					BeginInvokeSafe(delegate
					{
						_showProgress = false;
						_busy = false;
						if (apiErr == "402")
						{
							Toast(L.NeedsPayment, err: true);
							OpenPricing();
						}
						else
						{
							Toast(L.Error + (apiErr ?? "?"), err: true);
						}
					});
				}
				else
				{
					Hwid.WriteState(hwidState2, delegate(int pct, string label)
					{
						int pct2 = 15 + pct * 67 / 100;
						ReportProgress(pct2, L.ProgressWriting + " " + label);
					});
					if (restartedNet)
					{
						ReportProgress(85, L.ProgressRestartingNet);
						if (_watcher != null)
						{
							_watcher.BeginNetworkRestart();
						}
						BeginInvokeSafe(delegate
						{
							_suppressConnErrorUntil = DateTime.Now.AddSeconds(60.0);
							_offlineSince = DateTime.Now;
							_connError = false;
							SetOnline(online: false);
						});
						Hwid.RestartNetwork();
						Thread.Sleep(800);
						if (_watcher != null)
						{
							_watcher.EndNetworkRestart();
							_watcher.WaitForOnline(15000);
						}
						BeginInvokeSafe(delegate
						{
							_suppressConnErrorUntil = DateTime.Now.AddSeconds(60.0);
							_offlineSince = DateTime.Now;
							_connError = false;
						});
						if (opts.Macs && hwidState2.macs != null && hwidState2.macs.Count > 0)
						{
							string text = Hardware.LivePrimaryMac();
							if (!string.IsNullOrEmpty(text))
							{
								bool flag = false;
								foreach (KeyValuePair<string, MacInfo> mac in hwidState2.macs)
								{
									if (mac.Value != null && string.Equals(mac.Value.network_address, text, StringComparison.OrdinalIgnoreCase))
									{
										flag = true;
										break;
									}
								}
								if (!flag)
								{
									Diag.Record("mac_verify", "LivePrimaryMac", "driver_ignored_or_pending:" + text);
								}
							}
						}
					}
					ReportProgress(95, L.ProgressRefreshing);
					if (_api != null && _watcher != null && _watcher.CurrentState == ConnectionWatcher.State.Online)
					{
						try
						{
							_api.RefreshDevice();
						}
						catch
						{
						}
					}
					HwidState fresh = null;
					string fHwid = null;
					string fMac = null;
					string fDisk = null;
					string fGpu = null;
					string fBios = null;
					try
					{
						fresh = Hwid.ReadState();
						fHwid = Hardware.FormatHwidShort(fresh);
						fMac = Hardware.MacShort(fresh);
						fDisk = Hardware.DiskShort();
						fGpu = Hardware.GpuShort();
						fBios = Hardware.BiosShort();
						if (_api != null)
						{
							_api.PostDiagnosticsAsync(fresh, "change");
						}
					}
					catch (Exception ex)
					{
						AppLog.Error("Post-apply refresh failed", ex);
					}
					ReportProgress(100, L.ProgressDone);
					AppLog.Info("ApplyChange completed (diskErr=" + Hwid.LastWriteHadDiskError + ", diagCount=" + Diag.Count + ")");
					Thread.Sleep(350);
					BeginInvokeSafe(delegate
					{
						_showProgress = false;
						_backupCreated = true;
						if (fresh != null)
						{
							_state = fresh;
							_hwidShort = fHwid;
							_macShort = fMac;
							_diskShort = fDisk;
							_gpuShort = fGpu;
							_biosShort = fBios;
						}
						if (Hwid.LastWriteHadDiskError)
						{
							Toast(_online ? L.DiskIdVerifyFailed : L.DiagSaveHint, err: true);
						}
						else
						{
							ToastSuccess(opts.All ? L.HwidChanged : L.SelectedChanged);
						}
						_busy = false;
					});
				}
			}
			catch (Exception ex2)
			{
				Exception ex3 = ex2;
				Exception ex4 = ex3;
				AppLog.Error("ApplyChange exception", ex4);
				BeginInvokeSafe(delegate
				{
					_showProgress = false;
					Toast(L.Error + ex4.Message, err: true);
					_busy = false;
				});
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void ReportProgress(int pct, string msg)
	{
		BeginInvokeSafe(delegate
		{
			_progressPct = pct;
			_progressMsg = msg ?? "";
			Invalidate();
		});
	}

	private void BeginInvokeSafe(Action a)
	{
		try
		{
			if (!base.IsDisposed && base.IsHandleCreated)
			{
				BeginInvoke(a);
			}
		}
		catch
		{
		}
	}

	private static HwidState DictToHwidState(Dictionary<string, object> d)
	{
		HwidState hwidState = new HwidState();
		if (d == null)
		{
			return hwidState;
		}
		if (d.TryGetValue("version", out var value) && value is int)
		{
			hwidState.version = (int)value;
		}
		hwidState.captured_at = Hwid.CleanStr(d.TryGetValue("captured_at", out value) ? (value as string) : null);
		hwidState.machine_guid = Hwid.CleanStr(d.TryGetValue("machine_guid", out value) ? (value as string) : null);
		hwidState.hw_profile_guid = Hwid.CleanStr(d.TryGetValue("hw_profile_guid", out value) ? (value as string) : null);
		hwidState.product_id = Hwid.CleanStr(d.TryGetValue("product_id", out value) ? (value as string) : null);
		hwidState.sqm_machine_id = Hwid.CleanStr(d.TryGetValue("sqm_machine_id", out value) ? (value as string) : null);
		hwidState.sus_client_id = Hwid.CleanStr(d.TryGetValue("sus_client_id", out value) ? (value as string) : null);
		hwidState.sus_client_id_validation_b64 = Hwid.CleanStr(d.TryGetValue("sus_client_id_validation_b64", out value) ? (value as string) : null);
		hwidState.computer_name = Hwid.CleanStr(d.TryGetValue("computer_name", out value) ? (value as string) : null);
		hwidState.active_computer_name = Hwid.CleanStr(d.TryGetValue("active_computer_name", out value) ? (value as string) : null);
		hwidState.tcpip_hostname = Hwid.CleanStr(d.TryGetValue("tcpip_hostname", out value) ? (value as string) : null);
		hwidState.tcpip_nv_hostname = Hwid.CleanStr(d.TryGetValue("tcpip_nv_hostname", out value) ? (value as string) : null);
		if (d.TryGetValue("macs", out value) && value is Dictionary<string, object>)
		{
			foreach (KeyValuePair<string, object> item in (Dictionary<string, object>)value)
			{
				if (item.Value is Dictionary<string, object> dictionary)
				{
					MacInfo macInfo = new MacInfo();
					macInfo.desc = Hwid.CleanStr(dictionary.TryGetValue("desc", out var value2) ? (value2 as string) : null);
					macInfo.network_address = Hwid.CleanStr(dictionary.TryGetValue("network_address", out value2) ? (value2 as string) : null);
					hwidState.macs[item.Key] = macInfo;
				}
			}
		}
		if (d.TryGetValue("volumes", out value) && value is Dictionary<string, object>)
		{
			foreach (KeyValuePair<string, object> item2 in (Dictionary<string, object>)value)
			{
				string value3 = Hwid.CleanStr(item2.Value as string);
				if (!string.IsNullOrEmpty(value3))
				{
					hwidState.volumes[item2.Key] = value3;
				}
			}
		}
		if (d.TryGetValue("disk_ids", out value) && value is Dictionary<string, object>)
		{
			foreach (KeyValuePair<string, object> item3 in (Dictionary<string, object>)value)
			{
				if (item3.Value is Dictionary<string, object> dictionary2)
				{
					DiskIdInfo diskIdInfo = new DiskIdInfo();
					diskIdInfo.style = Hwid.CleanStr(dictionary2.TryGetValue("style", out var value4) ? (value4 as string) : null);
					diskIdInfo.value = Hwid.CleanStr(dictionary2.TryGetValue("value", out value4) ? (value4 as string) : null);
					diskIdInfo.is_system = dictionary2.TryGetValue("is_system", out value4) && value4 != null && Convert.ToBoolean(value4);
					if (!string.IsNullOrEmpty(diskIdInfo.style) && !string.IsNullOrEmpty(diskIdInfo.value))
					{
						hwidState.disk_ids[item3.Key] = diskIdInfo;
					}
				}
			}
		}
		return hwidState;
	}

	private void DoRestore()
	{
		if (_busy || !_online)
		{
			return;
		}
		if (!Hwid.IsAdmin())
		{
			Toast(L.AdminRequired, err: true);
			return;
		}
		if (_api == null || _api.BackupCount == 0)
		{
			Toast(L.NoBackups, err: true);
			return;
		}
		_busy = true;
		_showProgress = true;
		_progressPct = 5;
		_progressMsg = L.LoadingBackups;
		if (_statusTimer != null)
		{
			_statusTimer.Stop();
		}
		_statusText = "";
		Invalidate();
		Thread thread = new Thread((ThreadStart)delegate
		{
			string preloadErr = null;
			HistoryPage page = null;
			for (int i = 0; i < 2; i++)
			{
				if (page != null)
				{
					break;
				}
				try
				{
					page = _api.GetHistory(1, 10, out preloadErr);
				}
				catch (Exception ex)
				{
					preloadErr = ex.Message;
					page = null;
				}
				if (page == null && i == 0)
				{
					if (_watcher != null)
					{
						_watcher.FlushNetCaches();
					}
					Thread.Sleep(500);
				}
			}
			if (page == null && _watcher != null)
			{
				_watcher.ReportFailure();
			}
			BeginInvokeSafe(delegate
			{
				_showProgress = false;
				_busy = false;
				if (page == null)
				{
					Toast(L.Error + (preloadErr ?? "?"), err: true);
				}
				else if (page.Items == null || page.Items.Count == 0)
				{
					Toast(L.NoBackups, err: true);
				}
				else
				{
					string text = null;
					string targetLabel = null;
					using (RestoreListForm restoreListForm = new RestoreListForm(_api, page))
					{
						if (restoreListForm.ShowDialog(this) != DialogResult.OK)
						{
							return;
						}
						text = restoreListForm.SelectedId;
						targetLabel = restoreListForm.SelectedLabel;
					}
					if (!string.IsNullOrEmpty(text))
					{
						DoRestoreApply(text, targetLabel);
					}
				}
			});
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void DoRestoreApply(string targetId, string targetLabel)
	{
		if (string.IsNullOrEmpty(targetId))
		{
			return;
		}
		_busy = true;
		_hasError = false;
		_showProgress = true;
		_progressPct = 0;
		_progressMsg = L.ProgressContactingServer;
		if (_statusTimer != null)
		{
			_statusTimer.Stop();
		}
		_statusText = "";
		Invalidate();
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				AppLog.Info("Restore started (target=" + targetId + ", label=" + (targetLabel ?? "?") + ")");
				Diag.Reset();
				ReportProgress(5, L.ProgressReading);
				Dictionary<string, object> oldState = null;
				try
				{
					oldState = HwidStateToDict(Hwid.ReadState());
				}
				catch (Exception ex)
				{
					AppLog.Error("Pre-restore ReadState failed", ex);
				}
				ReportProgress(10, L.ProgressContactingServer);
				string err;
				RestoreResult restoreResult = _api.Restore(targetId, oldState, out err);
				if (restoreResult == null || restoreResult.StateSnapshot == null)
				{
					AppLog.Error("Restore API rejected: " + (err ?? "?"));
					if (err != "402" && _watcher != null)
					{
						_watcher.ReportFailure();
					}
					BeginInvokeSafe(delegate
					{
						_showProgress = false;
						_busy = false;
						if (err == "402")
						{
							Toast(L.NeedsPayment, err: true);
							OpenPricing();
						}
						else
						{
							Toast(L.Error + (err ?? "?"), err: true);
						}
					});
				}
				else
				{
					string label = restoreResult.Label;
					int num = 0;
					if (restoreResult.StateSnapshot.TryGetValue("version", out var value) && value is int)
					{
						num = (int)value;
					}
					if (num > 2)
					{
						bool flag;
						try
						{
							flag = (bool)Invoke((Func<bool>)delegate
							{
								using ConfirmForm confirmForm = new ConfirmForm(L.RestoreNewerTitle, L.RestoreNewerSchema, L.CommonContinue, L.DiskRiskCancel);
								return confirmForm.ShowDialog(this) == DialogResult.OK;
							});
						}
						catch
						{
							flag = false;
						}
						if (!flag)
						{
							BeginInvokeSafe(delegate
							{
								_showProgress = false;
								_busy = false;
								Toast(L.DiskRiskDeclined, err: true);
							});
							return;
						}
					}
					ReportProgress(20, L.ProgressWriting + " ...");
					Hwid.WriteState(DictToHwidState(restoreResult.StateSnapshot), delegate(int pct, string lbl)
					{
						int pct2 = 20 + pct * 65 / 100;
						ReportProgress(pct2, L.ProgressWriting + " " + lbl);
					});
					ReportProgress(85, L.ProgressRestartingNet);
					if (_watcher != null)
					{
						_watcher.BeginNetworkRestart();
					}
					BeginInvokeSafe(delegate
					{
						_suppressConnErrorUntil = DateTime.Now.AddSeconds(60.0);
						_offlineSince = DateTime.Now;
						_connError = false;
						SetOnline(online: false);
					});
					Hwid.RestartNetwork();
					Thread.Sleep(800);
					if (_watcher != null)
					{
						_watcher.EndNetworkRestart();
						_watcher.WaitForOnline(15000);
					}
					BeginInvokeSafe(delegate
					{
						_suppressConnErrorUntil = DateTime.Now.AddSeconds(60.0);
						_offlineSince = DateTime.Now;
						_connError = false;
					});
					ReportProgress(95, L.ProgressRefreshing);
					if (_api != null && _watcher != null && _watcher.CurrentState == ConnectionWatcher.State.Online)
					{
						try
						{
							_api.RefreshDevice();
						}
						catch
						{
						}
					}
					HwidState fresh = null;
					string fHwid = null;
					string fMac = null;
					try
					{
						fresh = Hwid.ReadState();
						fHwid = Hardware.FormatHwidShort(fresh);
						fMac = Hardware.MacShort(fresh);
						if (_api != null)
						{
							_api.PostDiagnosticsAsync(fresh, "restore");
						}
					}
					catch (Exception ex2)
					{
						AppLog.Error("Post-restore refresh failed", ex2);
					}
					ReportProgress(100, L.ProgressDone);
					AppLog.Info("Restore completed (diskErr=" + Hwid.LastWriteHadDiskError + ", diagCount=" + Diag.Count + ")");
					Thread.Sleep(350);
					BeginInvokeSafe(delegate
					{
						_showProgress = false;
						if (fresh != null)
						{
							_state = fresh;
							_hwidShort = fHwid;
							_macShort = fMac;
						}
						if (Hwid.LastWriteHadDiskError)
						{
							Toast(_online ? L.DiskIdVerifyFailed : L.DiagSaveHint, err: true);
						}
						else
						{
							ToastSuccess(L.RestoredFrom + (label ?? targetLabel ?? "?"));
						}
						_busy = false;
					});
				}
			}
			catch (Exception ex3)
			{
				Exception ex4 = ex3;
				Exception ex5 = ex4;
				AppLog.Error("Restore exception", ex5);
				BeginInvokeSafe(delegate
				{
					_showProgress = false;
					Toast(L.Error + ex5.Message, err: true);
					_busy = false;
				});
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void ToastSuccess(string msg)
	{
		_hasError = false;
		_statusText = msg;
		_statusColor = Theme.SuccessGreen;
		_backupCreated = true;
		_toastUrl = null;
		if (_statusTimer != null)
		{
			_statusTimer.Stop();
			_statusTimer.Interval = 7000;
			_statusTimer.Start();
		}
		Invalidate();
	}

	private void Toast(string msg, bool err)
	{
		if (!_online && !err)
		{
			return;
		}
		_statusText = msg;
		_statusColor = (err ? Color.FromArgb(255, 130, 100) : Theme.SuccessGreen);
		_backupCreated = !err;
		_toastUrl = null;
		_hasError = err;
		if (err)
		{
			AppLog.Error("UI Error: " + msg);
			if (_statusTimer != null)
			{
				_statusTimer.Stop();
			}
		}
		else if (_statusTimer != null)
		{
			_statusTimer.Stop();
			_statusTimer.Interval = 5000;
			_statusTimer.Start();
		}
		Invalidate();
	}

	private void ToastUrl(string msg, bool err, string url)
	{
		_hasError = err;
		_statusText = msg;
		_statusColor = (err ? Color.FromArgb(255, 130, 100) : Theme.SuccessGreen);
		_backupCreated = !err;
		_toastUrl = url;
		if (_statusTimer != null)
		{
			_statusTimer.Stop();
			_statusTimer.Interval = 5000;
			_statusTimer.Start();
		}
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		using (SolidBrush brush = new SolidBrush(Theme.BgInner))
		{
			graphics.FillRectangle(brush, base.ClientRectangle);
		}
		DrawTitleBar(graphics);
		DrawAccountRow(graphics);
		DrawHwidBlock(graphics);
		DrawCards(graphics);
		DrawButtons(graphics);
		if (_showProgress)
		{
			DrawProgressBar(graphics);
		}
		else
		{
			DrawStatus(graphics);
		}
		if (_langMenuOpen)
		{
			DrawLangMenuOverlay(graphics);
		}
		DrawWindowBorder(graphics);
	}

	private void DrawLangMenuOverlay(Graphics g)
	{
		using (GraphicsPath path = Theme.RoundedRect(_rectLangMenu, 10))
		{
			using (SolidBrush brush = new SolidBrush(Theme.CardBg))
			{
				g.FillPath(brush, path);
			}
			using Pen pen = new Pen(Theme.WindowBorder, 1f);
			g.DrawPath(pen, path);
		}
		using Font font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
		using Font font2 = new Font("Segoe UI", 9.5f, FontStyle.Bold);
		using Font font3 = new Font("Segoe UI", 8.5f, FontStyle.Regular);
		for (int i = 0; i < _langItemRects.Length && i < L.Supported.Length; i++)
		{
			string text = L.Supported[i];
			Rectangle r = _langItemRects[i];
			bool flag = text == L.Lang;
			bool flag2 = i == _langHoverIdx;
			if (flag || flag2)
			{
				Color color = (flag ? Color.FromArgb(24, 52, 78) : Color.FromArgb(20, 27, 40));
				using GraphicsPath path2 = Theme.RoundedRect(r, 8);
				using SolidBrush brush2 = new SolidBrush(color);
				g.FillPath(brush2, path2);
			}
			Font font4 = (flag ? font2 : font);
			string s = FitText(g, L.DisplayName(text), font4, r.Width - 46);
			SizeF sizeF = g.MeasureString(s, font4);
			using (SolidBrush brush3 = new SolidBrush((flag || flag2) ? Theme.TextPrimary : Theme.TextSecondary))
			{
				g.DrawString(s, font4, brush3, r.X + 12, (float)r.Top + ((float)r.Height - sizeF.Height) / 2f);
			}
			if (flag)
			{
				float num = (float)r.Right - 22f;
				float num2 = (float)r.Y + (float)r.Height / 2f;
				using Pen pen2 = new Pen(Theme.AccentBlue, 1.8f);
				g.DrawLine(pen2, num, num2 + 0.5f, num + 3.5f, num2 + 4f);
				g.DrawLine(pen2, num + 3.5f, num2 + 4f, num + 10f, num2 - 3.5f);
			}
			else
			{
				string s2 = ((text == "uk") ? "UA" : text.ToUpperInvariant());
				SizeF sizeF2 = g.MeasureString(s2, font3);
				using SolidBrush brush4 = new SolidBrush(flag2 ? Theme.TextSecondary : Theme.TextLabel);
				g.DrawString(s2, font3, brush4, (float)(r.Right - 10) - sizeF2.Width, (float)r.Top + ((float)r.Height - sizeF2.Height) / 2f);
			}
		}
	}

	private void DrawAccountRow(Graphics g)
	{
		int num = 52;
		int num2 = 32;
		int num3 = 28;
		int num4 = base.ClientSize.Width - 28;
		int num5 = 144;
		_rectLangBtn = new Rectangle(num4 - num5, num, num5, num2);
		DrawLangDropdown(g, _rectLangBtn, _hoverLang);
		string text = ((_api != null) ? _api.Uid : null);
		string uidLabel = L.UidLabel;
		_rectUid = Rectangle.Empty;
		float num6 = num3 + 120;
		using (Font font = new Font("Segoe UI", 9.5f, FontStyle.Regular))
		{
			using Font font2 = new Font("Segoe UI", 10f, FontStyle.Bold);
			Color textLabel = Theme.TextLabel;
			Color color = (_online ? Theme.TextPrimary : Theme.TextLabel);
			SizeF sizeF = g.MeasureString(uidLabel, font);
			float num7 = (float)num + ((float)num2 - sizeF.Height) / 2f;
			using (SolidBrush brush = new SolidBrush(textLabel))
			{
				g.DrawString(uidLabel, font, brush, num3, num7);
			}
			float num8 = (float)num3 + sizeF.Width + 4f;
			string s = ((!_online || string.IsNullOrEmpty(text)) ? "..." : text);
			SizeF sizeF2 = g.MeasureString(s, font2);
			float num9 = (float)num + ((float)num2 - sizeF2.Height) / 2f;
			using (SolidBrush brush2 = new SolidBrush(color))
			{
				if (_hoverUid && _online && !string.IsNullOrEmpty(text))
				{
					using Font font3 = new Font("Segoe UI", 10f, FontStyle.Bold | FontStyle.Underline);
					g.DrawString(s, font3, brush2, num8, num9);
				}
				else
				{
					g.DrawString(s, font2, brush2, num8, num9);
				}
			}
			num6 = num8 + sizeF2.Width;
			if (_online && !string.IsNullOrEmpty(text))
			{
				int num10 = (int)Math.Ceiling(num6 + 2f);
				Rectangle r = new Rectangle(num10, num + 4, 24, num2 - 8);
				if (_hoverUid)
				{
					using GraphicsPath path = RoundedRect(r, 5);
					using SolidBrush brush3 = new SolidBrush(Color.FromArgb(24, 255, 255, 255));
					g.FillPath(brush3, path);
				}
				DrawCopyIcon(g, (float)r.Left + (float)r.Width / 2f, (float)r.Top + (float)r.Height / 2f, _hoverUid ? Theme.TextPrimary : Theme.TextSecondary, _hoverUid ? Lighten(Theme.BgInner, 14) : Theme.BgInner);
				num6 = r.Right;
				int num11 = (int)Math.Ceiling(num6 - (float)num3 + 2f);
				_rectUid = new Rectangle(num3, num, num11, num2);
			}
		}
		if (!_online)
		{
			return;
		}
		string text3;
		if (((_api != null) ? _api.Plan : null) == "subscription")
		{
			string text2 = "";
			if (_api != null && _api.SubscriptionUntil.HasValue)
			{
				text2 = _api.SubscriptionUntil.Value.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture);
			}
			text3 = L.AvailableUnlimited + "  •  " + L.SubscriptionUntil + " " + text2;
		}
		else
		{
			int num12 = ((_api != null) ? _api.Balance : 0);
			text3 = L.AvailableChanges + " " + num12.ToString(CultureInfo.InvariantCulture) + "  •  " + L.UnlimitedSymbol;
		}
		float num13 = num6 + 16f;
		float num14 = _rectLangBtn.Left - 16;
		float num15 = num14 - num13;
		if (!(num15 > 40f))
		{
			return;
		}
		using Font font4 = new Font("Segoe UI", 9.5f, FontStyle.Regular);
		using SolidBrush brush4 = new SolidBrush(Theme.TextSecondary);
		string s2 = FitText(g, text3, font4, num15);
		SizeF sizeF3 = g.MeasureString(s2, font4);
		float val = ((float)base.ClientSize.Width - sizeF3.Width) / 2f;
		float num16 = Math.Max(num13, Math.Min(num14 - sizeF3.Width, val));
		g.DrawString(s2, font4, brush4, num16, (float)num + ((float)num2 - sizeF3.Height) / 2f);
	}

	private void DrawLangDropdown(Graphics g, Rectangle rect, bool hover)
	{
		Color color = (hover ? Lighten(Theme.SecondaryBtn, 10) : Theme.SecondaryBtn);
		Color color2 = (hover ? Lighten(Theme.SecondaryBorder, 12) : Theme.SecondaryBorder);
		using (GraphicsPath path = RoundedRect(rect, 7))
		{
			using (SolidBrush brush = new SolidBrush(color))
			{
				g.FillPath(brush, path);
			}
			using Pen pen = new Pen(color2, 1f);
			g.DrawPath(pen, path);
		}
		float cy = (float)rect.Top + (float)rect.Height / 2f;
		DrawGlobeIcon(g, (float)rect.Left + 18f, cy, 6.5f, Theme.TextPrimary);
		string text = L.DisplayName(L.Lang);
		using (Font font = new Font("Segoe UI", 9.5f, FontStyle.Regular))
		{
			using SolidBrush brush2 = new SolidBrush(Theme.TextPrimary);
			float num = (float)rect.Left + 30f;
			float num2 = (float)rect.Width - 52f;
			string s = FitText(g, text, font, num2);
			SizeF sizeF = g.MeasureString(s, font);
			g.DrawString(s, font, brush2, num + (num2 - sizeF.Width) / 2f, (float)rect.Top + ((float)rect.Height - sizeF.Height) / 2f);
		}
		DrawChevronDown(g, (float)rect.Right - 14f, cy, Theme.TextSecondary);
	}

	private void DrawProgressBar(Graphics g)
	{
		Rectangle r = new Rectangle(28, 284, base.ClientSize.Width - 56, 24);
		using (GraphicsPath path = RoundedRect(r, 6))
		{
			using SolidBrush brush = new SolidBrush(Theme.HwidBg);
			g.FillPath(brush, path);
		}
		int num = Math.Max(0, Math.Min(100, _progressPct));
		int num2 = r.Width * num / 100;
		if (num2 > 0)
		{
			Region clip = g.Clip;
			using (GraphicsPath path2 = RoundedRect(r, 6))
			{
				g.SetClip(path2, CombineMode.Replace);
				using SolidBrush brush2 = new SolidBrush(Theme.AccentBlue);
				g.FillRectangle(brush2, r.Left, r.Top, num2, r.Height);
			}
			g.Clip = clip;
		}
		using (GraphicsPath path3 = RoundedRect(r, 6))
		{
			using Pen pen = new Pen(Theme.HwidBorder, 1f);
			g.DrawPath(pen, path3);
		}
		string s = num + "%   " + _progressMsg;
		using Font font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
		SizeF sizeF = g.MeasureString(s, font);
		float num3 = (float)r.Left + ((float)r.Width - sizeF.Width) / 2f;
		float num4 = (float)r.Top + ((float)r.Height - sizeF.Height) / 2f;
		using (SolidBrush brush3 = new SolidBrush(Theme.TextPrimary))
		{
			g.DrawString(s, font, brush3, num3, num4);
		}
		if (num2 > 0)
		{
			Region clip2 = g.Clip;
			g.SetClip(new Rectangle(r.Left, r.Top, num2, r.Height), CombineMode.Replace);
			using (SolidBrush brush4 = new SolidBrush(Theme.AccentBlueText))
			{
				g.DrawString(s, font, brush4, num3, num4);
			}
			g.Clip = clip2;
		}
	}

	private void DrawWindowBorder(Graphics g)
	{
		using GraphicsPath path = RoundedRect(new Rectangle(0, 0, base.ClientSize.Width - 1, base.ClientSize.Height - 1), 12);
		using Pen pen = new Pen(Theme.WindowBorder, 1f);
		g.DrawPath(pen, path);
	}

	private void DrawTitleBar(Graphics g)
	{
		Rectangle rect = new Rectangle(0, 0, base.ClientSize.Width, 40);
		using (SolidBrush brush = new SolidBrush(Theme.TitleBarBg))
		{
			g.FillRectangle(brush, rect);
		}
		using (Pen pen = new Pen(Theme.TitleBarBorder, 1f))
		{
			g.DrawLine(pen, 0, 39, base.ClientSize.Width, 39);
		}
		if (_iconSmall != null)
		{
			g.DrawIcon(_iconSmall, new Rectangle(16, 10, 20, 20));
		}
		using (Font font = new Font("Segoe UI", 10f, FontStyle.Regular))
		{
			using SolidBrush brush2 = new SolidBrush(Theme.TextPrimary);
			g.DrawString("HwidChanger", font, brush2, 44f, 10f);
		}
		int num = 30;
		int num2 = 26;
		int num3 = 7;
		int num4 = 10;
		int num5 = 4;
		_rectClose = new Rectangle(base.ClientSize.Width - num4 - num, num3, num, num2);
		_rectMin = new Rectangle(_rectClose.Left - num5 - num, num3, num, num2);
		if (_hoverMin)
		{
			using GraphicsPath path = RoundedRect(_rectMin, 6);
			using SolidBrush brush3 = new SolidBrush(Color.FromArgb(28, 255, 255, 255));
			g.FillPath(brush3, path);
		}
		using (Pen pen2 = new Pen(_hoverMin ? Theme.TextPrimary : Theme.TextSecondary, 1.35f)
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round
		})
		{
			float num6 = (float)_rectMin.Left + (float)_rectMin.Width / 2f;
			float num7 = (float)_rectMin.Top + (float)_rectMin.Height / 2f;
			g.DrawLine(pen2, num6 - 4.5f, num7, num6 + 4.5f, num7);
		}
		if (_hoverClose)
		{
			using GraphicsPath path2 = RoundedRect(_rectClose, 6);
			using SolidBrush brush4 = new SolidBrush(Color.FromArgb(205, 58, 62));
			g.FillPath(brush4, path2);
		}
		using Pen pen3 = new Pen(_hoverClose ? Color.White : Theme.TextSecondary, 1.35f)
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round
		};
		float num8 = (float)_rectClose.Left + (float)_rectClose.Width / 2f;
		float num9 = (float)_rectClose.Top + (float)_rectClose.Height / 2f;
		g.DrawLine(pen3, num8 - 4.5f, num9 - 4.5f, num8 + 4.5f, num9 + 4.5f);
		g.DrawLine(pen3, num8 - 4.5f, num9 + 4.5f, num8 + 4.5f, num9 - 4.5f);
	}

	private void DrawHwidBlock(Graphics g)
	{
		using (Font font = new Font("Segoe UI", 8f, FontStyle.Bold))
		{
			using SolidBrush brush = new SolidBrush(Theme.TextLabel);
			g.DrawString(L.CurrentHwid, font, brush, 28f, 94f);
		}
		Rectangle r = new Rectangle(28, 114, 400, 46);
		using (GraphicsPath path = RoundedRect(r, 8))
		{
			using SolidBrush brush2 = new SolidBrush(Theme.HwidBg);
			using Pen pen = new Pen(Theme.HwidBorder, 1f);
			g.FillPath(brush2, path);
			g.DrawPath(pen, path);
		}
		_rectHwidCopy = new Rectangle(r.Right - 38, r.Top + 7, 30, r.Height - 14);
		if (_hoverHwidCopy)
		{
			using GraphicsPath path2 = RoundedRect(_rectHwidCopy, 5);
			using SolidBrush brush3 = new SolidBrush(Color.FromArgb(24, 255, 255, 255));
			g.FillPath(brush3, path2);
		}
		DrawCopyIcon(g, (float)_rectHwidCopy.Left + (float)_rectHwidCopy.Width / 2f, (float)_rectHwidCopy.Top + (float)_rectHwidCopy.Height / 2f, _hoverHwidCopy ? Theme.TextPrimary : Theme.TextSecondary, _hoverHwidCopy ? Lighten(Theme.HwidBg, 14) : Theme.HwidBg);
		using Font font2 = new Font("Consolas", 11.5f, FontStyle.Bold);
		using SolidBrush brush4 = new SolidBrush(Theme.TextPrimary);
		string s = FitText(g, _hwidShort ?? "—", font2, r.Width - 58);
		SizeF sizeF = g.MeasureString(s, font2);
		g.DrawString(s, font2, brush4, r.Left + 14, (float)r.Top + ((float)r.Height - sizeF.Height) / 2f);
	}

	private void DrawCards(Graphics g)
	{
		DrawCard(g, 28, 172, 194, 46, "MAC", _macShort ?? "—");
		DrawCard(g, 234, 172, 194, 46, "DISK", _diskShort ?? "—");
		DrawCard(g, 28, 228, 194, 46, "GPU", _gpuShort ?? "—");
		DrawCard(g, 234, 228, 194, 46, "BIOS", _biosShort ?? "—");
	}

	private void DrawCard(Graphics g, int x, int y, int w, int h, string label, string value)
	{
		Rectangle r = new Rectangle(x, y, w, h);
		using (GraphicsPath path = RoundedRect(r, 7))
		{
			using SolidBrush brush = new SolidBrush(Theme.CardBg);
			using Pen pen = new Pen(Theme.CardBorder, 1f);
			g.FillPath(brush, path);
			g.DrawPath(pen, path);
		}
		using Font font = new Font("Segoe UI", 7.5f, FontStyle.Regular);
		using Font font2 = new Font("Consolas", 9.5f, FontStyle.Regular);
		using SolidBrush brush2 = new SolidBrush(Theme.TextLabel);
		using SolidBrush brush3 = new SolidBrush(Theme.TextPrimary);
		g.DrawString(label, font, brush2, r.Left + 12, r.Top + 6);
		string s = FitText(g, value ?? "—", font2, r.Width - 22);
		g.DrawString(s, font2, brush3, r.Left + 12, r.Top + 22);
	}

	private void DrawButtons(Graphics g)
	{
		int num = 452;
		int num2 = 280;
		int num3 = 46;
		_rectPay = new Rectangle(num, 114, num2, num3);
		DrawActionButton(g, _rectPay, L.BuySubscription, BtnIcon.Card, primary: false, enabled: true, _hoverPay, _pressedPay);
		_rectBtnApply = new Rectangle(num, 172, num2, num3);
		DrawActionButton(g, _rectBtnApply, L.ChangeHwid, BtnIcon.Bolt, primary: true, _online, _hoverApply, _pressedApply);
		_rectBtnRestore = new Rectangle(num, 228, num2, num3);
		bool enabled = _online && _api != null && _api.BackupCount > 0;
		DrawActionButton(g, _rectBtnRestore, L.Restore, BtnIcon.Restore, primary: false, enabled, _hoverRestore, _pressedRestore);
	}

	private void DrawActionButton(Graphics g, Rectangle rect, string text, BtnIcon icon, bool primary, bool enabled, bool hover, bool pressed)
	{
		Color color;
		Color color2;
		Color color3;
		bool flag;
		if (!enabled)
		{
			color = DisabledBg;
			color2 = DisabledBorder;
			color3 = DisabledText;
			flag = true;
		}
		else if (primary)
		{
			color = Theme.AccentBlue;
			if (hover)
			{
				color = Lighten(color, 12);
			}
			if (pressed)
			{
				color = Darken(color, 12);
			}
			color2 = color;
			color3 = Theme.AccentBlueText;
			flag = false;
		}
		else
		{
			color = Theme.SecondaryBtn;
			if (hover)
			{
				color = Lighten(color, 10);
			}
			if (pressed)
			{
				color = Darken(color, 8);
			}
			color2 = (hover ? Lighten(Theme.SecondaryBorder, 12) : Theme.SecondaryBorder);
			color3 = Theme.TextPrimary;
			flag = true;
		}
		using (GraphicsPath path = RoundedRect(rect, 8))
		{
			using (SolidBrush brush = new SolidBrush(color))
			{
				g.FillPath(brush, path);
			}
			if (flag)
			{
				using Pen pen = new Pen(color2, 1f);
				g.DrawPath(pen, path);
			}
		}
		float emSize = (primary ? 11f : 10.5f);
		FontStyle style = (primary ? FontStyle.Bold : FontStyle.Regular);
		using Font font = new Font("Segoe UI", emSize, style);
		using SolidBrush brush2 = new SolidBrush(color3);
		float num = ((icon == BtnIcon.Card) ? 18f : 14f);
		float num2 = 8f;
		string s = FitText(g, text, font, (float)rect.Width - num - num2 - 20f);
		SizeF sizeF = g.MeasureString(s, font);
		float num3 = num + num2 + sizeF.Width;
		float num4 = (float)rect.Left + ((float)rect.Width - num3) / 2f;
		float cy = (float)rect.Top + (float)rect.Height / 2f;
		switch (icon)
		{
		case BtnIcon.Card:
			DrawCardIcon(g, num4 + num / 2f, cy, color3);
			break;
		case BtnIcon.Bolt:
			DrawBoltIcon(g, num4 + num / 2f, cy, color3);
			break;
		case BtnIcon.Restore:
			DrawRestoreIcon(g, num4 + num / 2f, cy, color3);
			break;
		}
		g.DrawString(s, font, brush2, num4 + num + num2, (float)rect.Top + ((float)rect.Height - sizeF.Height) / 2f);
	}

	private static void DrawGlobeIcon(Graphics g, float cx, float cy, float r, Color color)
	{
		using Pen pen = new Pen(color, 1.2f);
		g.DrawEllipse(pen, cx - r, cy - r, r * 2f, r * 2f);
		g.DrawEllipse(pen, cx - r * 0.48f, cy - r, r * 0.96f, r * 2f);
		g.DrawLine(pen, cx - r, cy, cx + r, cy);
		float num = r * 0.48f;
		float num2 = r * 0.86f;
		g.DrawLine(pen, cx - num2, cy - num, cx + num2, cy - num);
		g.DrawLine(pen, cx - num2, cy + num, cx + num2, cy + num);
	}

	private static void DrawChevronDown(Graphics g, float cx, float cy, Color color)
	{
		using Pen pen = new Pen(color, 1.4f)
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round
		};
		g.DrawLine(pen, cx - 3.5f, cy - 1.5f, cx, cy + 2f);
		g.DrawLine(pen, cx, cy + 2f, cx + 3.5f, cy - 1.5f);
	}

	private static void DrawCopyIcon(Graphics g, float cx, float cy, Color color, Color fillBg)
	{
		Rectangle r = new Rectangle((int)(cx - 2f), (int)(cy - 6f), 8, 10);
		Rectangle r2 = new Rectangle((int)(cx - 6f), (int)(cy - 2f), 8, 10);
		using Pen pen = new Pen(color, 1.25f);
		using (GraphicsPath path = RoundedRect(r, 2))
		{
			g.DrawPath(pen, path);
		}
		using GraphicsPath path2 = RoundedRect(r2, 2);
		using (SolidBrush brush = new SolidBrush(fillBg))
		{
			g.FillPath(brush, path2);
		}
		g.DrawPath(pen, path2);
	}

	private static void DrawCardIcon(Graphics g, float cx, float cy, Color color)
	{
		Rectangle r = new Rectangle((int)(cx - 9f), (int)(cy - 6f), 18, 12);
		using (GraphicsPath path = RoundedRect(r, 2))
		{
			using Pen pen = new Pen(color, 1.35f);
			g.DrawPath(pen, path);
		}
		using SolidBrush brush = new SolidBrush(color);
		g.FillRectangle(brush, r.Left + 1, r.Top + 3, r.Width - 2, 2);
		g.FillRectangle(brush, r.Left + 3, r.Top + 8, 4, 2);
	}

	private static void DrawBoltIcon(Graphics g, float cx, float cy, Color color)
	{
		using Pen pen = new Pen(color, 1.8f);
		g.DrawLine(pen, cx + 1f, cy - 6.5f, cx - 4f, cy + 0.5f);
		g.DrawLine(pen, cx - 4f, cy + 0.5f, cx + 4f, cy - 0.5f);
		g.DrawLine(pen, cx + 4f, cy - 0.5f, cx - 1f, cy + 6.5f);
	}

	private static void DrawRestoreIcon(Graphics g, float cx, float cy, Color color)
	{
		using Pen pen = new Pen(color, 1.6f)
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round
		};
		g.DrawArc(pen, cx - 5.5f, cy - 5.5f, 11f, 11f, -125f, 295f);
		g.DrawLine(pen, cx - 3.2f, cy - 4.5f, cx - 0.2f, cy - 5.6f);
		g.DrawLine(pen, cx - 3.2f, cy - 4.5f, cx - 4.3f, cy - 1.5f);
	}

	private void DrawStatus(Graphics g)
	{
		int num = 286;
		_rectVersion = Rectangle.Empty;
		_rectToast = Rectangle.Empty;
		_rectUpdateLink = Rectangle.Empty;
		_rectUpdateAvail = Rectangle.Empty;
		_rectDiagLink = Rectangle.Empty;
		if (_critUpdateRequired)
		{
			Color color = Color.FromArgb(255, 130, 100);
			string s = (string.IsNullOrEmpty(_statusText) ? L.UpdateRequiredStatus : _statusText);
			string s2 = "  —  ";
			string updateLink = L.UpdateLink;
			using Font font = new Font("Segoe UI", 9f, FontStyle.Regular);
			using Font font2 = new Font("Segoe UI", 9.5f, (!_hoverUpdateLink) ? FontStyle.Bold : (FontStyle.Bold | FontStyle.Underline));
			using SolidBrush brush = new SolidBrush(color);
			SizeF sizeF = g.MeasureString(s, font);
			SizeF sizeF2 = g.MeasureString(s2, font);
			SizeF sizeF3 = g.MeasureString(updateLink, font2);
			float num2 = sizeF.Width + sizeF2.Width + sizeF3.Width;
			float num3 = ((float)base.ClientSize.Width - num2) / 2f;
			g.DrawString(s, font, brush, num3, num);
			g.DrawString(s2, font, brush, num3 + sizeF.Width, num);
			g.DrawString(updateLink, font2, brush, num3 + sizeF.Width + sizeF2.Width, num - 1);
			_rectUpdateLink = new Rectangle((int)(num3 + sizeF.Width + sizeF2.Width), num - 1, (int)Math.Ceiling(sizeF3.Width), (int)Math.Ceiling(sizeF3.Height));
			return;
		}
		if (_hasError && !string.IsNullOrEmpty(_statusText))
		{
			string s3 = "  •  ";
			string diagReportLink = L.DiagReportLink;
			using Font font3 = new Font("Segoe UI", 9f, FontStyle.Regular);
			using Font font4 = new Font("Segoe UI", 9f, (!_hoverDiagLink) ? FontStyle.Bold : (FontStyle.Bold | FontStyle.Underline));
			using SolidBrush brush2 = new SolidBrush(Color.FromArgb(255, 130, 100));
			using SolidBrush brush3 = new SolidBrush(Theme.TextLabel);
			using SolidBrush brush4 = new SolidBrush(Theme.AccentBlue);
			SizeF sizeF4 = g.MeasureString(s3, font3);
			SizeF sizeF5 = g.MeasureString(diagReportLink, font4);
			float maxW = (float)(base.ClientSize.Width - 56) - sizeF4.Width - sizeF5.Width;
			string s4 = FitText(g, _statusText.Replace("\r", " ").Replace("\n", " "), font3, maxW);
			SizeF sizeF6 = g.MeasureString(s4, font3);
			float num4 = sizeF6.Width + sizeF4.Width + sizeF5.Width;
			float num5 = ((float)base.ClientSize.Width - num4) / 2f;
			g.DrawString(s4, font3, brush2, num5, num);
			num5 += sizeF6.Width;
			g.DrawString(s3, font3, brush3, num5, num);
			num5 += sizeF4.Width;
			g.DrawString(diagReportLink, font4, brush4, num5, num);
			_rectDiagLink = new Rectangle((int)Math.Floor(num5), num - 3, (int)Math.Ceiling(sizeF5.Width), (int)Math.Ceiling(sizeF5.Height) + 6);
			return;
		}
		if (!_online && !string.IsNullOrEmpty(_statusText) && _statusTimer != null && _statusTimer.Enabled && _statusColor == Theme.SuccessGreen)
		{
			using (Font font5 = new Font("Segoe UI", 9f, FontStyle.Regular))
			{
				using SolidBrush brush5 = new SolidBrush(_statusColor);
				string s5 = FitText(g, _statusText, font5, base.ClientSize.Width - 56);
				SizeF sizeF7 = g.MeasureString(s5, font5);
				g.DrawString(s5, font5, brush5, ((float)base.ClientSize.Width - sizeF7.Width) / 2f, num);
				return;
			}
		}
		if (!_online)
		{
			if (!_connError)
			{
				string s6 = L.Connecting + new string('.', _dotPhase + 1);
				using Font font6 = new Font("Segoe UI", 9f, FontStyle.Regular);
				using SolidBrush brush6 = new SolidBrush(Color.FromArgb(255, 180, 100));
				SizeF sizeF8 = g.MeasureString(s6, font6);
				g.DrawString(s6, font6, brush6, ((float)base.ClientSize.Width - sizeF8.Width) / 2f, num);
				return;
			}
			string noInternet = L.NoInternet;
			string s7 = "  •  ";
			string diagTitle = L.DiagTitle;
			using Font font7 = new Font("Segoe UI", 9f, FontStyle.Regular);
			using Font font8 = new Font("Segoe UI", 9f, _hoverDiagLink ? FontStyle.Underline : FontStyle.Regular);
			using SolidBrush brush7 = new SolidBrush(Color.FromArgb(255, 130, 100));
			using SolidBrush brush8 = new SolidBrush(Theme.TextLabel);
			using SolidBrush brush9 = new SolidBrush(Theme.AccentBlue);
			SizeF sizeF9 = g.MeasureString(noInternet, font7);
			SizeF sizeF10 = g.MeasureString(s7, font7);
			SizeF sizeF11 = g.MeasureString(diagTitle, font8);
			float num6 = sizeF9.Width + sizeF10.Width + sizeF11.Width;
			float num7 = ((float)base.ClientSize.Width - num6) / 2f;
			g.DrawString(noInternet, font7, brush7, num7, num);
			num7 += sizeF9.Width;
			g.DrawString(s7, font7, brush8, num7, num);
			num7 += sizeF10.Width;
			g.DrawString(diagTitle, font8, brush9, num7, num);
			_rectDiagLink = new Rectangle((int)Math.Floor(num7), num - 3, (int)Math.Ceiling(sizeF11.Width), (int)Math.Ceiling(sizeF11.Height) + 6);
			return;
		}
		bool flag = false;
		bool flag2 = !string.IsNullOrEmpty(_toastUrl);
		string text;
		Color color2;
		if (!string.IsNullOrEmpty(_statusText))
		{
			text = _statusText;
			color2 = _statusColor;
		}
		else if (_backupCreated)
		{
			text = L.BackupCreated;
			color2 = Theme.SuccessGreen;
		}
		else
		{
			text = "HwidChanger v3.9.1";
			color2 = Theme.TextLabel;
			flag = true;
		}
		if (flag && _updateAvailable && !string.IsNullOrEmpty(_updateAvailLatest))
		{
			string s8 = text;
			string s9 = "   •   ";
			string s10 = string.Format(L.UpdateAvailShortFmt, _updateAvailLatest);
			string s11 = " — ";
			string updateAction = L.UpdateAction;
			using Font font9 = new Font("Segoe UI", 9f, _hoverVersion ? FontStyle.Underline : FontStyle.Regular);
			using Font font10 = new Font("Segoe UI", 9f, FontStyle.Regular);
			using Font font11 = new Font("Segoe UI", 9f, (!_hoverUpdateAvail) ? FontStyle.Bold : (FontStyle.Bold | FontStyle.Underline));
			using SolidBrush brush10 = new SolidBrush(Theme.TextLabel);
			using SolidBrush brush11 = new SolidBrush(Theme.AccentBlue);
			SizeF sizeF12 = g.MeasureString(s8, font9);
			SizeF sizeF13 = g.MeasureString(s9, font10);
			SizeF sizeF14 = g.MeasureString(s10, font10);
			SizeF sizeF15 = g.MeasureString(s11, font10);
			SizeF sizeF16 = g.MeasureString(updateAction, font11);
			float num8 = sizeF12.Width + sizeF13.Width + sizeF14.Width + sizeF15.Width + sizeF16.Width;
			float num9 = ((float)base.ClientSize.Width - num8) / 2f;
			g.DrawString(s8, font9, brush10, num9, num);
			_rectVersion = new Rectangle((int)num9, num, (int)Math.Ceiling(sizeF12.Width), (int)Math.Ceiling(sizeF12.Height));
			num9 += sizeF12.Width;
			g.DrawString(s9, font10, brush10, num9, num);
			num9 += sizeF13.Width;
			g.DrawString(s10, font10, brush11, num9, num);
			num9 += sizeF14.Width;
			g.DrawString(s11, font10, brush11, num9, num);
			num9 += sizeF15.Width;
			g.DrawString(updateAction, font11, brush11, num9, num - 1);
			_rectUpdateAvail = new Rectangle((int)num9, num - 1, (int)Math.Ceiling(sizeF16.Width), (int)Math.Ceiling(sizeF16.Height));
			return;
		}
		using Font font12 = new Font("Segoe UI", 9f, (flag && _hoverVersion) ? FontStyle.Underline : ((flag2 && _hoverToast) ? FontStyle.Underline : FontStyle.Regular));
		using SolidBrush brush12 = new SolidBrush(color2);
		string s12 = FitText(g, text, font12, base.ClientSize.Width - 56);
		SizeF sizeF17 = g.MeasureString(s12, font12);
		float num10 = ((float)base.ClientSize.Width - sizeF17.Width) / 2f;
		g.DrawString(s12, font12, brush12, num10, num);
		if (flag)
		{
			_rectVersion = new Rectangle((int)num10, num, (int)Math.Ceiling(sizeF17.Width), (int)Math.Ceiling(sizeF17.Height));
		}
		else if (flag2)
		{
			_rectToast = new Rectangle((int)num10, num, (int)Math.Ceiling(sizeF17.Width), (int)Math.Ceiling(sizeF17.Height));
		}
	}

	private static string FitText(Graphics g, string text, Font f, float maxW)
	{
		if (string.IsNullOrEmpty(text) || maxW <= 20f)
		{
			return text ?? "";
		}
		if (g.MeasureString(text, f).Width <= maxW)
		{
			return text;
		}
		int num = 1;
		int num2 = text.Length;
		while (num < num2)
		{
			int num3 = (num + num2 + 1) / 2;
			if (g.MeasureString(text.Substring(0, num3) + "…", f).Width <= maxW)
			{
				num = num3;
			}
			else
			{
				num2 = num3 - 1;
			}
		}
		return text.Substring(0, num) + "…";
	}

	private static GraphicsPath RoundedRect(Rectangle r, int radius)
	{
		int num = radius * 2;
		GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	private static Color Lighten(Color c, int amount)
	{
		return Color.FromArgb(c.A, Math.Min(255, c.R + amount), Math.Min(255, c.G + amount), Math.Min(255, c.B + amount));
	}

	private static Color Darken(Color c, int amount)
	{
		return Color.FromArgb(c.A, Math.Max(0, c.R - amount), Math.Max(0, c.G - amount), Math.Max(0, c.B - amount));
	}
}
