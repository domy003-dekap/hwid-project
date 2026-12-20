using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace HwidChanger;

public static class NetDiag
{
	private const int DNS_TIMEOUT = 3000;

	private const int TCP_TIMEOUT = 3000;

	private const int TLS_TIMEOUT = 4000;

	private const int HTTP_TIMEOUT = 3000;

	[DllImport("kernel32.dll")]
	private static extern ulong GetTickCount64();

	public static string Collect(bool online, string uid, bool versionBlocked, Action<string> append)
	{
		StringBuilder sb = new StringBuilder();
		Action<string> action = delegate(string s)
		{
			sb.AppendLine(s);
			if (append != null)
			{
				try
				{
					append(s);
				}
				catch
				{
				}
			}
		};
		action("HwidChanger v3.9.1 - full diagnostic report");
		action("Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  (UTC " + DateTime.UtcNow.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + ")");
		action("");
		SystemSection(action);
		HardwareSection(action);
		NetworkSection(action);
		TraceServerSection(action);
		TraceNeutralSection(action);
		ClientStateSection(action, online, uid, versionBlocked);
		return sb.ToString();
	}

	private static void SystemSection(Action<string> line)
	{
		line("[System]");
		try
		{
			string text = RegStr("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "ProductName");
			string text2 = RegStr("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "DisplayVersion");
			string text3 = RegStr("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "CurrentBuild");
			object obj = RegRaw("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "UBR");
			string text4 = (Environment.Is64BitOperatingSystem ? "x64" : "x86");
			line("OS: " + (text ?? "?") + " " + text2 + " build " + (text3 ?? "?") + ((obj != null) ? ("." + obj) : "") + " (" + text4 + ")");
		}
		catch (Exception ex)
		{
			line("OS: err:" + ex.Message);
		}
		try
		{
			object obj2 = RegRaw("SOFTWARE\\Microsoft\\NET Framework Setup\\NDP\\v4\\Full", "Release");
			line(".NET: CLR " + Environment.Version?.ToString() + ((obj2 != null) ? (" / release " + obj2) : ""));
		}
		catch
		{
		}
		try
		{
			line("Locale: " + CultureInfo.CurrentCulture.Name + "  UI: " + CultureInfo.InstalledUICulture.Name + "  TZ: " + TimeZoneInfo.Local.StandardName);
		}
		catch
		{
		}
		try
		{
			line("Elevated (admin): " + (Hwid.IsAdmin() ? "yes" : "no"));
		}
		catch
		{
		}
		try
		{
			TimeSpan timeSpan = TimeSpan.FromMilliseconds(GetTickCount64());
			line("Uptime: " + (int)timeSpan.TotalHours + "h " + timeSpan.Minutes + "m");
		}
		catch
		{
		}
		line("");
	}

	private static void HardwareSection(Action<string> line)
	{
		line("[Hardware]");
		try
		{
			line("CPU: " + Clip(Wmi("SELECT Name FROM Win32_Processor", "Name"), 80));
		}
		catch
		{
		}
		try
		{
			string text = Wmi("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem", "TotalPhysicalMemory");
			if (!string.IsNullOrEmpty(text) && ulong.TryParse(text, out var result))
			{
				line("RAM: " + result / 1073741824 + " GB");
			}
		}
		catch
		{
		}
		try
		{
			line("GPU: " + Clip(Wmi("SELECT Name FROM Win32_VideoController", "Name"), 80));
		}
		catch
		{
		}
		try
		{
			line("BIOS: " + Clip(Wmi("SELECT SMBIOSBIOSVersion FROM Win32_BIOS", "SMBIOSBIOSVersion"), 60));
		}
		catch
		{
		}
		try
		{
			string s = Wmi("SELECT UUID FROM Win32_ComputerSystemProduct", "UUID");
			string s2 = Wmi("SELECT SerialNumber FROM Win32_BaseBoard", "SerialNumber");
			line("SMBIOS UUID: " + (Identity.IsValidSmbiosUuid(s) ? "valid" : ("placeholder/absent (" + Clip(s, 36) + ")")));
			line("BaseBoard Serial: " + (Identity.IsValidHardwareSerial(s2) ? "valid" : ("placeholder/absent (" + Clip(s2, 36) + ")")));
		}
		catch
		{
		}
		line("");
	}

	private static void NetworkSection(Action<string> line)
	{
		line("[Network]");
		try
		{
			line("Network available: " + (NetworkInterface.GetIsNetworkAvailable() ? "yes" : "no"));
		}
		catch
		{
		}
		bool flag = false;
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (networkInterface.OperationalStatus != OperationalStatus.Up)
				{
					continue;
				}
				NetworkInterfaceType networkInterfaceType = networkInterface.NetworkInterfaceType;
				if (networkInterfaceType == NetworkInterfaceType.Loopback)
				{
					continue;
				}
				string text = (networkInterface.Description ?? networkInterface.Name ?? "").ToLowerInvariant();
				bool flag2 = networkInterfaceType == NetworkInterfaceType.Ppp || networkInterfaceType == NetworkInterfaceType.Tunnel || text.Contains("vpn") || text.Contains("tap") || text.Contains("wintun") || text.Contains("wireguard");
				if (flag2)
				{
					flag = true;
				}
				string text2 = "-";
				string text3 = "-";
				string text4 = "-";
				try
				{
					IPInterfaceProperties iPProperties = networkInterface.GetIPProperties();
					foreach (UnicastIPAddressInformation unicastAddress in iPProperties.UnicastAddresses)
					{
						if (unicastAddress.Address.AddressFamily == AddressFamily.InterNetwork)
						{
							text2 = unicastAddress.Address.ToString();
							break;
						}
					}
					foreach (GatewayIPAddressInformation gatewayAddress in iPProperties.GatewayAddresses)
					{
						if (gatewayAddress.Address.AddressFamily == AddressFamily.InterNetwork)
						{
							text3 = gatewayAddress.Address.ToString();
							break;
						}
					}
					List<string> list = new List<string>();
					foreach (IPAddress dnsAddress in iPProperties.DnsAddresses)
					{
						if (dnsAddress.AddressFamily == AddressFamily.InterNetwork)
						{
							list.Add(dnsAddress.ToString());
						}
					}
					if (list.Count > 0)
					{
						text4 = string.Join(",", list.ToArray());
					}
				}
				catch
				{
				}
				line("Adapter: " + Clip(networkInterface.Name, 30) + " [" + networkInterfaceType.ToString() + "]" + (flag2 ? " VPN" : "") + " ipv4=" + text2 + " gw=" + text3 + " dns=" + text4);
			}
		}
		catch (Exception ex)
		{
			line("Adapters: err:" + ex.Message);
		}
		line("VPN adapter detected: " + (flag ? "yes" : "no"));
		try
		{
			IWebProxy systemWebProxy = WebRequest.GetSystemWebProxy();
			Uri uri = new Uri("***REDACTED***");
			bool flag3 = systemWebProxy.IsBypassed(uri);
			Uri proxy = systemWebProxy.GetProxy(uri);
			bool flag4 = !flag3 && proxy != null && proxy.Host != uri.Host;
			line("System proxy for server: configured=" + (flag4 ? "yes" : "no") + " bypass=" + (flag3 ? "yes" : "no"));
		}
		catch
		{
		}
		line("");
	}

	private static void TraceServerSection(Action<string> line)
	{
		line("[Connection trace -> server]");
		string host;
		try
		{
			host = new Uri("***REDACTED***").Host;
		}
		catch
		{
			line("  (bad server URL)");
			line("");
			return;
		}
		string err;
		long ms;
		IPAddress[] array = DnsResolve(host, 3000, out err, out ms);
		if (array == null || array.Length == 0)
		{
			line("DNS: FAILED (" + (err ?? "no addresses") + ") in " + ms + "ms");
			line("  -> the server name does not resolve on this network (possible DNS block/poisoning).");
			line("");
			return;
		}
		line("DNS: resolved " + array.Length + " address(es) in " + ms + "ms");
		IPAddress iPAddress = array[0];
		Socket socket = new Socket(iPAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
		try
		{
			string text = TcpConnect(socket, iPAddress, 443, 3000, out ms);
			line("TCP :443: " + text + " in " + ms + "ms");
			if (text != "ok")
			{
				line("  -> cannot open a TCP connection to the server (blocked/unreachable at the network layer).");
				line("");
				return;
			}
			TlsHttp(socket, host, 4000, 3000, out var root, out var tls, out var http, out var tlsMs, out var httpMs);
			line("TLS: " + tls + (tls.StartsWith("ok") ? ("  root=\"" + root + "\"") : "") + " in " + tlsMs + "ms");
			if (tls == "reset")
			{
				line("  -> TLS handshake was reset (typical of SNI-based filtering on the network).");
			}
			if (!tls.StartsWith("ok"))
			{
				line("");
				return;
			}
			line("HTTP /health: " + http + " in " + httpMs + "ms");
		}
		finally
		{
			try
			{
				socket.Close();
			}
			catch
			{
			}
		}
		line("");
	}

	private static void TraceNeutralSection(Action<string> line)
	{
		line("[Connection trace -> neutral (to tell 'no internet' from 'server blocked')]");
		NeutralHost(line, "www.microsoft.com", doDns: true);
		NeutralHost(line, "1.1.1.1", doDns: false);
		line("");
	}

	private static void NeutralHost(Action<string> line, string host, bool doDns)
	{
		IPAddress address = null;
		long ms;
		if (doDns)
		{
			string err;
			IPAddress[] array = DnsResolve(host, 3000, out err, out ms);
			if (array == null || array.Length == 0)
			{
				line(host + ": DNS FAILED (" + (err ?? "?") + ") in " + ms + "ms");
				return;
			}
			address = array[0];
		}
		else
		{
			IPAddress.TryParse(host, out address);
			if (address == null)
			{
				line(host + ": bad ip");
				return;
			}
		}
		Socket socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
		try
		{
			string text = TcpConnect(socket, address, 443, 3000, out ms);
			line(host + ":443 TCP: " + text + " in " + ms + "ms");
		}
		finally
		{
			try
			{
				socket.Close();
			}
			catch
			{
			}
		}
	}

	private static void ClientStateSection(Action<string> line, bool online, string uid, bool versionBlocked)
	{
		line("[Client state]");
		line("Online: " + (online ? "yes" : "no"));
		line("UID: " + (string.IsNullOrEmpty(uid) ? "-" : uid));
		line("TLS note: " + (string.IsNullOrEmpty(ApiClient.LastApiTlsNote) ? "-" : ApiClient.LastApiTlsNote));
		line("Version blocked (426): " + (versionBlocked ? "yes" : "no"));
		string lastBootstrapError = ApiClient.LastBootstrapError;
		lastBootstrapError = ((!string.IsNullOrEmpty(lastBootstrapError)) ? Redact(lastBootstrapError) : "-");
		line("Last connection error: " + lastBootstrapError);
		string text = null;
		try
		{
			text = Identity.GetHardwareId();
		}
		catch
		{
		}
		line("Fingerprint: " + (string.IsNullOrEmpty(text) ? "n/a" : text));
		if (!string.IsNullOrEmpty(AppLog.LastErrorDetail))
		{
			line("");
			line("[Last error @ " + AppLog.LastErrorAt.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "]");
			line(AppLog.LastErrorDetail);
		}
		line("");
		line("[Read/Write failures]");
		List<DiagEvent> list = Diag.Snapshot();
		if (list == null || list.Count == 0)
		{
			line("  (none)");
		}
		else
		{
			foreach (DiagEvent item in list)
			{
				line("  - " + item.param + " @ " + item.target + ": " + item.reason);
			}
		}
		line("");
		line("[Session log]");
		string[] array = AppLog.Snapshot();
		if (array == null || array.Length == 0)
		{
			line("  (empty)");
			return;
		}
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			line("  " + text2);
		}
	}

	private static IPAddress[] DnsResolve(string host, int timeoutMs, out string err, out long ms)
	{
		string localErr = null;
		IPAddress[] result = null;
		Stopwatch stopwatch = Stopwatch.StartNew();
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				result = Dns.GetHostAddresses(host);
			}
			catch (Exception ex)
			{
				localErr = ex.Message;
			}
		});
		thread.IsBackground = true;
		thread.Start();
		bool num = thread.Join(timeoutMs);
		stopwatch.Stop();
		ms = stopwatch.ElapsedMilliseconds;
		if (!num)
		{
			err = "timeout";
			return null;
		}
		err = localErr;
		return result;
	}

	private static string TcpConnect(Socket sock, IPAddress ip, int port, int timeoutMs, out long ms)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		try
		{
			IAsyncResult asyncResult = sock.BeginConnect(ip, port, null, null);
			if (!asyncResult.AsyncWaitHandle.WaitOne(timeoutMs))
			{
				stopwatch.Stop();
				ms = stopwatch.ElapsedMilliseconds;
				return "timeout";
			}
			sock.EndConnect(asyncResult);
			stopwatch.Stop();
			ms = stopwatch.ElapsedMilliseconds;
			return "ok";
		}
		catch (SocketException ex)
		{
			stopwatch.Stop();
			ms = stopwatch.ElapsedMilliseconds;
			return ex.SocketErrorCode.ToString();
		}
		catch (Exception ex2)
		{
			stopwatch.Stop();
			ms = stopwatch.ElapsedMilliseconds;
			return "err:" + ex2.Message;
		}
	}

	private static void TlsHttp(Socket sock, string host, int tlsTimeout, int httpTimeout, out string root, out string tls, out string http, out long tlsMs, out long httpMs)
	{
		root = "?";
		tls = "?";
		http = "-";
		tlsMs = 0L;
		httpMs = 0L;
		string capturedRoot = "?";
		Stopwatch stopwatch = Stopwatch.StartNew();
		try
		{
			sock.ReceiveTimeout = tlsTimeout;
			sock.SendTimeout = tlsTimeout;
			SslStream sslStream = new SslStream(new NetworkStream(sock, ownsSocket: false), leaveInnerStreamOpen: true, delegate(object obj2, X509Certificate c, X509Chain chain, SslPolicyErrors errors)
			{
				try
				{
					if (chain != null && chain.ChainElements != null && chain.ChainElements.Count > 0)
					{
						capturedRoot = chain.ChainElements[chain.ChainElements.Count - 1].Certificate.GetNameInfo(X509NameType.SimpleName, forIssuer: false);
					}
				}
				catch
				{
				}
				return true;
			});
			sslStream.AuthenticateAsClient(host, null, SslProtocols.Tls12, checkCertificateRevocation: false);
			stopwatch.Stop();
			tlsMs = stopwatch.ElapsedMilliseconds;
			tls = "ok";
			root = Clip(capturedRoot, 40);
			Stopwatch stopwatch2 = Stopwatch.StartNew();
			try
			{
				sock.ReceiveTimeout = httpTimeout;
				sock.SendTimeout = httpTimeout;
				string s = "GET /v1/health HTTP/1.1\r\nHost: " + host + "\r\nUser-Agent: HwidChanger/3.9.1\r\nAccept: */*\r\nConnection: close\r\n\r\n";
				byte[] bytes = Encoding.ASCII.GetBytes(s);
				sslStream.Write(bytes, 0, bytes.Length);
				sslStream.Flush();
				byte[] array = new byte[512];
				int num = sslStream.Read(array, 0, array.Length);
				stopwatch2.Stop();
				httpMs = stopwatch2.ElapsedMilliseconds;
				if (num <= 0)
				{
					http = "no response";
					return;
				}
				string text = Encoding.ASCII.GetString(array, 0, num);
				int num2 = text.IndexOf('\n');
				http = ((num2 > 0) ? text.Substring(0, num2) : text).Trim();
			}
			catch (Exception ex)
			{
				stopwatch2.Stop();
				httpMs = stopwatch2.ElapsedMilliseconds;
				http = "err:" + Clip(ex.Message, 60);
			}
		}
		catch (IOException)
		{
			stopwatch.Stop();
			tlsMs = stopwatch.ElapsedMilliseconds;
			tls = "reset";
		}
		catch (AuthenticationException ex3)
		{
			stopwatch.Stop();
			tlsMs = stopwatch.ElapsedMilliseconds;
			tls = "cert_error:" + Clip(ex3.Message, 60);
		}
		catch (Exception ex4)
		{
			stopwatch.Stop();
			tlsMs = stopwatch.ElapsedMilliseconds;
			tls = "err:" + Clip(ex4.Message, 60);
		}
	}

	private static string Redact(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return s;
		}
		return s.Replace("api.hwidchange.com", "<server>").Replace("hwidchange.com", "<server>");
	}

	private static string Clip(string s, int max)
	{
		if (string.IsNullOrEmpty(s))
		{
			return s;
		}
		s = s.Replace("\0", "").Trim();
		if (s.Length <= max)
		{
			return s;
		}
		return s.Substring(0, max);
	}

	private static string RegStr(string path, string name)
	{
		return RegRaw(path, name)?.ToString();
	}

	private static object RegRaw(string path, string name)
	{
		try
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
			using RegistryKey registryKey2 = registryKey.OpenSubKey(path);
			return registryKey2?.GetValue(name);
		}
		catch
		{
			return null;
		}
	}

	private static string Wmi(string query, string field)
	{
		try
		{
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher(query);
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				object obj = item[field];
				if (obj != null)
				{
					return obj.ToString().Trim();
				}
			}
		}
		catch (Exception ex)
		{
			return "err:" + ex.Message;
		}
		return null;
	}
}
