using System;
using System.Threading;
using System.Windows.Forms;

namespace HwidChanger;

internal static class Program
{
	public const string VERSION = "3.9.1";

	private const string SI_MUTEX = "HwidChanger.SingleInstance.{8a3f4d2e-3d29-4d8b-bc91-93abc1d5c3f2}";

	private const string SI_EVENT = "HwidChanger.Show.{8a3f4d2e-3d29-4d8b-bc91-93abc1d5c3f2}";

	public static MainForm AppForm;

	[STAThread]
	private static void Main()
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		if (commandLineArgs != null && commandLineArgs.Length >= 4 && commandLineArgs[1] == "--apply-update")
		{
			SelfUpdate.RunApplyStage(commandLineArgs[2], commandLineArgs[3]);
			return;
		}
		AppLog.Init();
		AppLog.Info("Startup HwidChanger v3.9.1");
		bool createdNew;
		Mutex mutex = new Mutex(initiallyOwned: true, "HwidChanger.SingleInstance.{8a3f4d2e-3d29-4d8b-bc91-93abc1d5c3f2}", out createdNew);
		if (!createdNew)
		{
			try
			{
				EventWaitHandle eventWaitHandle = EventWaitHandle.OpenExisting("HwidChanger.Show.{8a3f4d2e-3d29-4d8b-bc91-93abc1d5c3f2}");
				eventWaitHandle.Set();
				eventWaitHandle.Close();
			}
			catch
			{
			}
			try
			{
				mutex.Close();
				return;
			}
			catch
			{
				return;
			}
		}
		EventWaitHandle showEvent = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "HwidChanger.Show.{8a3f4d2e-3d29-4d8b-bc91-93abc1d5c3f2}");
		Thread thread = new Thread((ThreadStart)delegate
		{
			while (true)
			{
				try
				{
					showEvent.WaitOne();
				}
				catch
				{
					break;
				}
				try
				{
					MainForm appForm = AppForm;
					if (appForm != null && !appForm.IsDisposed && appForm.IsHandleCreated)
					{
						appForm.BeginInvoke(new Action(appForm.RestoreFromTray));
					}
				}
				catch
				{
				}
			}
		});
		thread.IsBackground = true;
		thread.Start();
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		L.Load();
		try
		{
			AppForm = new MainForm();
			Application.Run(AppForm);
		}
		catch (Exception ex)
		{
			try
			{
				MessageBox.Show("Fatal: " + ex, "HwidChanger", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
			catch
			{
			}
		}
		finally
		{
			try
			{
				showEvent.Close();
			}
			catch
			{
			}
			GC.KeepAlive(mutex);
		}
	}
}
