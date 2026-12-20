using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace HwidChanger;

public class SelectComponentsForm : Form
{
	private class Row
	{
		public string Label;

		public string Sub;

		public Func<bool> Get;

		public Action<bool> Set;

		public bool Enabled = true;

		public Rectangle Hit;
	}

	private readonly List<Row> _rows;

	private Row _diskIdRow;

	private Rectangle _rectAll;

	private Rectangle _rectApply;

	private Rectangle _rectCancel;

	private Rectangle _rectClose;

	private bool _hoverApply;

	private bool _hoverCancel;

	private bool _hoverClose;

	private bool _pressedApply;

	private bool _pressedCancel;

	private int _hoverRowIdx = -1;

	private bool _hoverAll;

	private const int W = 490;

	private const int TitleH = 40;

	private const int RowsTop = 94;

	private const int RowH = 32;

	public ChangeOptions Options { get; private set; }

	public SelectComponentsForm(ChangeOptions current)
	{
		Options = current;
		_rows = new List<Row>();
		AddRow("MachineGUID", "SOFTWARE\\Microsoft\\Cryptography", () => Options.MachineGuid, delegate(bool v)
		{
			Options.MachineGuid = v;
		});
		AddRow("HwProfileGUID", "IDConfigDB Hardware Profile", () => Options.HwProfile, delegate(bool v)
		{
			Options.HwProfile = v;
		});
		AddRow("ProductID", "Windows NT CurrentVersion", () => Options.ProductId, delegate(bool v)
		{
			Options.ProductId = v;
		});
		AddRow("SQM MachineID", "SQMClient", () => Options.Sqm, delegate(bool v)
		{
			Options.Sqm = v;
		});
		AddRow("SusClientID", "Windows Update", () => Options.SusClient, delegate(bool v)
		{
			Options.SusClient = v;
		});
		AddRow(L.DlgComputerName, "ComputerName + Tcpip Hostname", () => Options.ComputerName, delegate(bool v)
		{
			Options.ComputerName = v;
		});
		AddRow(L.DlgMacAddresses, L.DlgMacHint, () => Options.Macs, delegate(bool v)
		{
			Options.Macs = v;
		});
		AddRow(L.DlgDiskSerials, "NTFS BPB sector 0 offset 0x48", () => Options.Volumes, delegate(bool v)
		{
			Options.Volumes = v;
		});
		Options.DiskIds = false;
		int cachedEligibleDataDisks = DiskId.CachedEligibleDataDisks;
		if (cachedEligibleDataDisks > 0)
		{
			_diskIdRow = AddRow(L.DlgDiskId, string.Format(L.DlgDiskIdReadyFmt, cachedEligibleDataDisks), () => Options.DiskIds, delegate(bool v)
			{
				Options.DiskIds = v;
			});
		}
		AddRow(L.DlgRestartNet, L.DlgRestartNetHint, () => Options.RestartNet, delegate(bool v)
		{
			Options.RestartNet = v;
		});
		int num = 94 + 32 * (_rows.Count + 1) + 80;
		base.FormBorderStyle = FormBorderStyle.None;
		base.ClientSize = new Size(490, num);
		base.StartPosition = FormStartPosition.CenterParent;
		BackColor = Theme.BgInner;
		DoubleBuffered = true;
		base.ShowInTaskbar = false;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Native.ApplyRoundRegion(this, 12);
		base.MouseDown += OnMouseDown;
		base.MouseMove += OnMouseMove;
		base.MouseUp += OnMouseUp;
		base.MouseLeave += delegate
		{
			_hoverApply = (_hoverCancel = (_hoverClose = (_hoverAll = false)));
			_hoverRowIdx = -1;
			Invalidate();
		};
		base.KeyPreview = true;
		base.KeyDown += delegate(object s, KeyEventArgs e2)
		{
			if (e2.KeyCode == Keys.Escape)
			{
				base.DialogResult = DialogResult.Cancel;
				Close();
			}
			else if (e2.KeyCode == Keys.Return && Options.Any)
			{
				base.DialogResult = DialogResult.OK;
				Close();
			}
		};
		if (cachedEligibleDataDisks < 0)
		{
			base.Shown += delegate
			{
				StartDiskProbe();
			};
		}
	}

	private void StartDiskProbe()
	{
		Thread thread = new Thread((ThreadStart)delegate
		{
			int eligibleCount = 0;
			bool bitlockerBlocked = false;
			try
			{
				DiskId.ProbeEligibleDataDisks(out eligibleCount, out bitlockerBlocked);
			}
			catch
			{
				eligibleCount = 0;
			}
			int capEligible = eligibleCount;
			try
			{
				if (capEligible > 0 && !base.IsDisposed && base.IsHandleCreated)
				{
					BeginInvoke((Action)delegate
					{
						if (!base.IsDisposed && _diskIdRow == null)
						{
							Row row = new Row
							{
								Label = L.DlgDiskId,
								Sub = string.Format(L.DlgDiskIdReadyFmt, capEligible),
								Get = () => Options.DiskIds,
								Set = delegate(bool v)
								{
									Options.DiskIds = v;
								}
							};
							int index = Math.Max(0, _rows.Count - 1);
							_rows.Insert(index, row);
							_diskIdRow = row;
							Options.DiskIds = false;
							int num = 94 + 32 * (_rows.Count + 1) + 80;
							base.ClientSize = new Size(490, num);
							Native.ApplyRoundRegion(this, 12);
							Invalidate();
						}
					});
				}
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private Row AddRow(string label, string sub, Func<bool> get, Action<bool> set)
	{
		Row row = new Row();
		row.Label = label;
		row.Sub = sub;
		row.Get = get;
		row.Set = set;
		_rows.Add(row);
		return row;
	}

	[DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
	private static extern IntPtr MainForm_CreateRoundRectRgn(int x1, int y1, int x2, int y2, int rw, int rh);

	private void OnMouseDown(object sender, MouseEventArgs e)
	{
		if (e.Button != MouseButtons.Left)
		{
			return;
		}
		if (_rectClose.Contains(e.Location))
		{
			base.DialogResult = DialogResult.Cancel;
			Close();
			return;
		}
		if (_rectAll.Contains(e.Location))
		{
			bool flag = !Options.All;
			Options.SetAll(flag);
			if (!flag)
			{
				Options.DiskIds = false;
			}
			Invalidate();
			return;
		}
		for (int i = 0; i < _rows.Count; i++)
		{
			if (_rows[i].Enabled && _rows[i].Hit.Contains(e.Location))
			{
				_rows[i].Set(!_rows[i].Get());
				Invalidate();
				return;
			}
		}
		if (Options.Any && _rectBtnApplyHit().Contains(e.Location))
		{
			_pressedApply = true;
			Invalidate();
		}
		else if (_rectBtnCancelHit().Contains(e.Location))
		{
			_pressedCancel = true;
			Invalidate();
		}
		else if (e.Y < 40)
		{
			Native.ReleaseCapture();
			Native.SendMessage(base.Handle, 161, 2, 0);
		}
	}

	private Rectangle _rectBtnApplyHit()
	{
		return _rectApply;
	}

	private Rectangle _rectBtnCancelHit()
	{
		return _rectCancel;
	}

	private void OnMouseMove(object sender, MouseEventArgs e)
	{
		bool hoverApply = _hoverApply;
		bool hoverCancel = _hoverCancel;
		bool hoverClose = _hoverClose;
		bool hoverAll = _hoverAll;
		int hoverRowIdx = _hoverRowIdx;
		_hoverApply = _rectApply.Contains(e.Location);
		_hoverCancel = _rectCancel.Contains(e.Location);
		_hoverClose = _rectClose.Contains(e.Location);
		_hoverAll = _rectAll.Contains(e.Location);
		_hoverRowIdx = -1;
		for (int i = 0; i < _rows.Count; i++)
		{
			if (_rows[i].Enabled && _rows[i].Hit.Contains(e.Location))
			{
				_hoverRowIdx = i;
				break;
			}
		}
		if (hoverApply != _hoverApply || hoverCancel != _hoverCancel || hoverClose != _hoverClose || hoverAll != _hoverAll || hoverRowIdx != _hoverRowIdx)
		{
			Invalidate();
		}
		Cursor = ((_hoverApply || _hoverCancel || _hoverClose || _hoverAll || _hoverRowIdx >= 0) ? Cursors.Hand : Cursors.Default);
	}

	private void OnMouseUp(object sender, MouseEventArgs e)
	{
		bool num = _pressedApply && _rectApply.Contains(e.Location);
		bool flag = _pressedCancel && _rectCancel.Contains(e.Location);
		_pressedApply = (_pressedCancel = false);
		Invalidate();
		if (num)
		{
			base.DialogResult = DialogResult.OK;
			Close();
		}
		if (flag)
		{
			base.DialogResult = DialogResult.Cancel;
			Close();
		}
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
		_rectClose = Theme.DrawDialogTitleBar(graphics, base.ClientSize.Width, L.DlgTitle, showClose: true, _hoverClose);
		using (Font font = new Font("Segoe UI", 8.5f, FontStyle.Regular))
		{
			using SolidBrush brush2 = new SolidBrush(Theme.TextSecondary);
			graphics.DrawString(L.DlgSub, font, brush2, 22f, 52f);
		}
		int num = 22;
		int num2 = 446;
		_rectAll = new Rectangle(num, 90, num2, 32);
		DrawCheckRow(graphics, _rectAll, Options.All, L.DlgSelectAll, null, _hoverAll, master: true, enabled: true);
		using (Pen pen = new Pen(Theme.CardBorder, 1f))
		{
			graphics.DrawLine(pen, num + 6, _rectAll.Bottom + 6, num + num2 - 6, _rectAll.Bottom + 6);
		}
		int num3 = _rectAll.Bottom + 14;
		for (int i = 0; i < _rows.Count; i++)
		{
			Row row = _rows[i];
			row.Hit = new Rectangle(num, num3, num2, 32);
			DrawCheckRow(graphics, row.Hit, row.Get(), row.Label, row.Sub, _hoverRowIdx == i, master: false, row.Enabled);
			num3 += 32;
		}
		int num4 = 136;
		int num5 = 38;
		int num6 = 12;
		int num7 = base.ClientSize.Height - num5 - 16;
		_rectApply = new Rectangle(468 - num4, num7, num4, num5);
		_rectCancel = new Rectangle(_rectApply.Left - num6 - num4, num7, num4, num5);
		Theme.DrawSecondaryButton(graphics, _rectCancel, L.DlgCancel, _hoverCancel, _pressedCancel, enabled: true);
		Theme.DrawPrimaryButton(graphics, _rectApply, Options.All ? L.DlgChangeAll : L.DlgChange, _hoverApply, _pressedApply, Options.Any);
		Theme.DrawWindowBorder(graphics, base.ClientSize);
	}

	private void DrawCheckRow(Graphics g, Rectangle rect, bool checkedV, string label, string sub, bool hover, bool master, bool enabled)
	{
		if (hover && enabled)
		{
			using GraphicsPath path = MainForm_RoundedRect(rect, 6);
			using SolidBrush brush = new SolidBrush(Color.FromArgb(18, 255, 255, 255));
			g.FillPath(brush, path);
		}
		int num = 18;
		Rectangle r = new Rectangle(rect.Left + 8, rect.Top + (rect.Height - num) / 2, num, num);
		using (GraphicsPath path2 = MainForm_RoundedRect(r, 4))
		{
			Color color = ((!enabled) ? Color.FromArgb(24, 30, 40) : (checkedV ? Theme.AccentBlue : Theme.HwidBg));
			Color color2 = ((!enabled) ? Color.FromArgb(42, 50, 64) : (checkedV ? Theme.AccentBlue : Theme.CardBorder));
			using (SolidBrush brush2 = new SolidBrush(color))
			{
				g.FillPath(brush2, path2);
			}
			using Pen pen = new Pen(color2, 1.3f);
			g.DrawPath(pen, path2);
		}
		if (checkedV && enabled)
		{
			using Pen pen2 = new Pen(Theme.AccentBlueText, 2f)
			{
				StartCap = LineCap.Round,
				EndCap = LineCap.Round
			};
			g.DrawLine(pen2, r.Left + 4, r.Top + 9, r.Left + 7, r.Top + 12);
			g.DrawLine(pen2, r.Left + 7, r.Top + 12, r.Right - 4, r.Top + 5);
		}
		int num2 = r.Right + 12;
		using (Font font = new Font("Segoe UI", master ? 10.5f : 9.5f, master ? FontStyle.Bold : FontStyle.Regular))
		{
			using SolidBrush brush3 = new SolidBrush(enabled ? Theme.TextPrimary : Theme.TextLabel);
			g.DrawString(label, font, brush3, num2, rect.Top + (master ? 6 : 6));
		}
		if (string.IsNullOrEmpty(sub))
		{
			return;
		}
		float num3;
		using (Font font2 = new Font("Segoe UI", master ? 10.5f : 9.5f, master ? FontStyle.Bold : FontStyle.Regular))
		{
			num3 = g.MeasureString(label, font2).Width;
		}
		using Font font3 = new Font("Consolas", 7.5f, FontStyle.Regular);
		using SolidBrush brush4 = new SolidBrush(enabled ? Theme.TextLabel : Color.FromArgb(95, 108, 128));
		SizeF sizeF = g.MeasureString(sub, font3);
		float num4 = (float)rect.Right - sizeF.Width - 10f;
		float num5 = (float)num2 + num3 + 12f;
		if (num4 >= num5)
		{
			g.DrawString(sub, font3, brush4, num4, (float)rect.Top + ((float)rect.Height - sizeF.Height) / 2f);
		}
	}

	private void DrawPrimary(Graphics g, Rectangle rect, string text, bool hover, bool pressed, bool enabled)
	{
		Color color = (enabled ? Theme.AccentBlue : Color.FromArgb(50, 70, 100));
		if (enabled && hover)
		{
			color = LightenC(color, 10);
		}
		if (enabled && pressed)
		{
			color = DarkenC(color, 12);
		}
		using (GraphicsPath path = MainForm_RoundedRect(rect, 8))
		{
			using SolidBrush brush = new SolidBrush(color);
			g.FillPath(brush, path);
		}
		using Font font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
		using SolidBrush brush2 = new SolidBrush(enabled ? Theme.AccentBlueText : Color.FromArgb(120, 140, 170));
		SizeF sizeF = g.MeasureString(text, font);
		g.DrawString(text, font, brush2, (float)rect.Left + ((float)rect.Width - sizeF.Width) / 2f, (float)rect.Top + ((float)rect.Height - sizeF.Height) / 2f);
	}

	private void DrawSecondary(Graphics g, Rectangle rect, string text, bool hover, bool pressed)
	{
		using (GraphicsPath path = MainForm_RoundedRect(rect, 8))
		{
			Color color = (hover ? LightenC(Theme.SecondaryBtn, 10) : Theme.SecondaryBtn);
			if (pressed)
			{
				color = DarkenC(color, 8);
			}
			using (SolidBrush brush = new SolidBrush(color))
			{
				g.FillPath(brush, path);
			}
			using Pen pen = new Pen(Theme.SecondaryBorder, 1f);
			g.DrawPath(pen, path);
		}
		using Font font = new Font("Segoe UI", 10f, FontStyle.Regular);
		using SolidBrush brush2 = new SolidBrush(Theme.TextPrimary);
		SizeF sizeF = g.MeasureString(text, font);
		g.DrawString(text, font, brush2, (float)rect.Left + ((float)rect.Width - sizeF.Width) / 2f, (float)rect.Top + ((float)rect.Height - sizeF.Height) / 2f);
	}

	private static GraphicsPath MainForm_RoundedRect(Rectangle r, int radius)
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

	private static Color LightenC(Color c, int amount)
	{
		return Color.FromArgb(c.A, Math.Min(255, c.R + amount), Math.Min(255, c.G + amount), Math.Min(255, c.B + amount));
	}

	private static Color DarkenC(Color c, int amount)
	{
		return Color.FromArgb(c.A, Math.Max(0, c.R - amount), Math.Max(0, c.G - amount), Math.Max(0, c.B - amount));
	}
}
