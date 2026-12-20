using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace HwidChanger;

public class RestoreListForm : Form
{
	private readonly ApiClient _api;

	private int _page = 1;

	private const int PAGE_SIZE = 10;

	private int _total;

	private List<HistoryItem> _items = new List<HistoryItem>();

	private bool _loading;

	private string _err;

	private Rectangle _rectClose;

	private Rectangle _rectPrev;

	private Rectangle _rectNext;

	private Rectangle _rectCancel;

	private Rectangle _rectFilterBox;

	private bool _hoverPrev;

	private bool _hoverNext;

	private bool _hoverCancel;

	private bool _hoverClose;

	private bool _pressedPrev;

	private bool _pressedNext;

	private bool _pressedCancel;

	private int _hoverRow = -1;

	private Rectangle[] _rowRects = new Rectangle[0];

	private TextBox _filterBox;

	private const int W = 540;

	private const int TitleH = 40;

	private const int RowsTop = 116;

	private const int RowH = 36;

	public string SelectedId { get; private set; }

	public string SelectedLabel { get; private set; }

	public RestoreListForm(ApiClient api)
		: this(api, null)
	{
	}

	public RestoreListForm(ApiClient api, HistoryPage preloaded)
	{
		_api = api;
		int num = 596;
		base.FormBorderStyle = FormBorderStyle.None;
		base.ClientSize = new Size(540, num);
		base.StartPosition = FormStartPosition.CenterParent;
		BackColor = Theme.BgInner;
		DoubleBuffered = true;
		base.ShowInTaskbar = false;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Native.ApplyRoundRegion(this, 12);
		_rectFilterBox = new Rectangle(22, 72, 496, 30);
		_filterBox = new TextBox();
		_filterBox.BorderStyle = BorderStyle.None;
		_filterBox.BackColor = Theme.HwidBg;
		_filterBox.ForeColor = Theme.TextPrimary;
		_filterBox.Font = new Font("Consolas", 9.5f);
		_filterBox.Location = new Point(_rectFilterBox.X + 10, _rectFilterBox.Y + 7);
		_filterBox.Size = new Size(_rectFilterBox.Width - 20, 18);
		_filterBox.TabIndex = 0;
		_filterBox.TextChanged += delegate
		{
			Invalidate();
		};
		base.Controls.Add(_filterBox);
		base.MouseDown += OnMouseDown;
		base.MouseMove += OnMouseMove;
		base.MouseUp += OnMouseUp;
		base.MouseLeave += delegate
		{
			_hoverPrev = (_hoverNext = (_hoverCancel = (_hoverClose = false)));
			_hoverRow = -1;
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
		};
		if (preloaded != null)
		{
			_items = preloaded.Items ?? new List<HistoryItem>();
			_total = preloaded.Total;
			_page = ((preloaded.Page <= 0) ? 1 : preloaded.Page);
		}
		else
		{
			LoadPage(1);
		}
	}

	private List<HistoryItem> FilteredItems()
	{
		string value = ((_filterBox != null) ? (_filterBox.Text ?? "").Trim() : "");
		if (string.IsNullOrEmpty(value))
		{
			return _items;
		}
		List<HistoryItem> list = new List<HistoryItem>();
		foreach (HistoryItem item in _items)
		{
			if (item.Kind == "origin")
			{
				list.Add(item);
			}
			else if ((!string.IsNullOrEmpty(item.Label) && item.Label.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0) || (!string.IsNullOrEmpty(item.ComputerName) && item.ComputerName.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0))
			{
				list.Add(item);
			}
		}
		return list;
	}

	[DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
	private static extern IntPtr MainForm_CreateRoundRectRgn(int x1, int y1, int x2, int y2, int rw, int rh);

	private void LoadPage(int page)
	{
		_loading = true;
		_err = null;
		_items = new List<HistoryItem>();
		Invalidate();
		Thread thread = new Thread((ThreadStart)delegate
		{
			string err;
			HistoryPage p = _api.GetHistory(page, 10, out err);
			try
			{
				BeginInvoke((Action)delegate
				{
					_loading = false;
					if (p == null)
					{
						_err = err ?? "?";
					}
					else
					{
						_items = p.Items;
						_total = p.Total;
						_page = page;
					}
					Invalidate();
				});
			}
			catch
			{
			}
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
		if (_rectClose.Contains(e.Location))
		{
			base.DialogResult = DialogResult.Cancel;
			Close();
			return;
		}
		if (_rectCancel.Contains(e.Location))
		{
			_pressedCancel = true;
			Invalidate();
			return;
		}
		if (_rectPrev.Contains(e.Location) && _page > 1)
		{
			_pressedPrev = true;
			Invalidate();
			return;
		}
		int num = Math.Max(1, (_total + 10 - 1) / 10);
		if (_rectNext.Contains(e.Location) && _page < num)
		{
			_pressedNext = true;
			Invalidate();
			return;
		}
		List<HistoryItem> list = FilteredItems();
		for (int i = 0; i < _rowRects.Length; i++)
		{
			if (_rowRects[i].Contains(e.Location) && i < list.Count && list[i].Restorable)
			{
				SelectedId = list[i].Id;
				SelectedLabel = list[i].Label;
				base.DialogResult = DialogResult.OK;
				Close();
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
		bool hoverPrev = _hoverPrev;
		bool hoverNext = _hoverNext;
		bool hoverCancel = _hoverCancel;
		bool hoverClose = _hoverClose;
		int hoverRow = _hoverRow;
		int num = Math.Max(1, (_total + 10 - 1) / 10);
		_hoverPrev = _page > 1 && _rectPrev.Contains(e.Location);
		_hoverNext = _page < num && _rectNext.Contains(e.Location);
		_hoverCancel = _rectCancel.Contains(e.Location);
		_hoverClose = _rectClose.Contains(e.Location);
		_hoverRow = -1;
		for (int i = 0; i < _rowRects.Length; i++)
		{
			if (_rowRects[i].Contains(e.Location))
			{
				_hoverRow = i;
				break;
			}
		}
		if (hoverPrev != _hoverPrev || hoverNext != _hoverNext || hoverCancel != _hoverCancel || hoverClose != _hoverClose || hoverRow != _hoverRow)
		{
			Invalidate();
		}
		Cursor = ((_hoverPrev || _hoverNext || _hoverCancel || _hoverClose || _hoverRow >= 0) ? Cursors.Hand : Cursors.Default);
	}

	private void OnMouseUp(object sender, MouseEventArgs e)
	{
		bool num = _pressedPrev && _rectPrev.Contains(e.Location);
		bool flag = _pressedNext && _rectNext.Contains(e.Location);
		bool flag2 = _pressedCancel && _rectCancel.Contains(e.Location);
		_pressedPrev = (_pressedNext = (_pressedCancel = false));
		Invalidate();
		if (num && _page > 1)
		{
			LoadPage(_page - 1);
		}
		if (flag)
		{
			LoadPage(_page + 1);
		}
		if (flag2)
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
		_rectClose = Theme.DrawDialogTitleBar(graphics, base.ClientSize.Width, L.RestoreDlgTitle, showClose: true, _hoverClose);
		using (Font font = new Font("Segoe UI", 8.5f))
		{
			using SolidBrush brush2 = new SolidBrush(Theme.TextSecondary);
			graphics.DrawString(L.RestoreDlgSub, font, brush2, 22f, 50f);
		}
		using (GraphicsPath path = Theme.RoundedRect(_rectFilterBox, 7))
		{
			using (SolidBrush brush3 = new SolidBrush(Theme.HwidBg))
			{
				graphics.FillPath(brush3, path);
			}
			using Pen pen = new Pen(Theme.HwidBorder, 1f);
			graphics.DrawPath(pen, path);
		}
		int num = 22;
		int num2 = 496;
		if (_loading)
		{
			using (Font font2 = new Font("Segoe UI", 9.5f))
			{
				using SolidBrush brush4 = new SolidBrush(Theme.TextLabel);
				graphics.DrawString(L.Loading, font2, brush4, num, 124f);
			}
			_rowRects = new Rectangle[0];
		}
		else if (!string.IsNullOrEmpty(_err))
		{
			using (Font font3 = new Font("Segoe UI", 9.5f))
			{
				using SolidBrush brush5 = new SolidBrush(Color.FromArgb(255, 130, 100));
				graphics.DrawString(L.Error + _err, font3, brush5, num, 124f);
			}
			_rowRects = new Rectangle[0];
		}
		else
		{
			List<HistoryItem> list = FilteredItems();
			_rowRects = new Rectangle[list.Count];
			int num3 = 116;
			for (int i = 0; i < list.Count; i++)
			{
				HistoryItem it = list[i];
				Rectangle rectangle = new Rectangle(num, num3, num2, 32);
				_rowRects[i] = rectangle;
				DrawRow(graphics, rectangle, it, _hoverRow == i);
				num3 += 36;
			}
		}
		int num4 = base.ClientSize.Height - 54;
		int num5 = 36;
		_rectPrev = new Rectangle(num, num4, 84, num5);
		_rectNext = new Rectangle(num + 92, num4, 84, num5);
		int num6 = Math.Max(1, (_total + 10 - 1) / 10);
		Theme.DrawSecondaryButton(graphics, _rectPrev, "← " + L.PagePrev, _hoverPrev, _pressedPrev, _page > 1);
		Theme.DrawSecondaryButton(graphics, _rectNext, L.PageNext + " →", _hoverNext, _pressedNext, _page < num6);
		using (Font font4 = new Font("Segoe UI", 9f))
		{
			using SolidBrush brush6 = new SolidBrush(Theme.TextSecondary);
			string s = $"{_page} / {num6}";
			graphics.DrawString(s, font4, brush6, num + 92 + 84 + 12, (float)num4 + ((float)num5 - graphics.MeasureString(s, font4).Height) / 2f);
		}
		_rectCancel = new Rectangle(540 - num - 114, num4, 114, num5);
		Theme.DrawSecondaryButton(graphics, _rectCancel, L.DlgCancel, _hoverCancel, _pressedCancel, enabled: true);
		Theme.DrawWindowBorder(graphics, base.ClientSize);
	}

	private void DrawRow(Graphics g, Rectangle rect, HistoryItem it, bool hover)
	{
		using (GraphicsPath path = Theme.RoundedRect(rect, 7))
		{
			Color color = ((it.Kind == "origin") ? Color.FromArgb(24, 42, 64) : (hover ? Theme.SecondaryBtn : Theme.CardBg));
			Color color2 = ((it.Kind == "origin") ? Theme.AccentBlue : (hover ? Theme.SecondaryBorder : Theme.CardBorder));
			using (SolidBrush brush = new SolidBrush(color))
			{
				g.FillPath(brush, path);
			}
			using Pen pen = new Pen(color2, 1f);
			g.DrawPath(pen, path);
		}
		using (Font font = new Font("Segoe UI", 9f, FontStyle.Bold))
		{
			using SolidBrush brush2 = new SolidBrush((it.Kind == "origin") ? Theme.AccentBlue : Theme.TextLabel);
			string s = ((it.Kind == "origin") ? "★" : "•");
			g.DrawString(s, font, brush2, rect.Left + 10, rect.Top + (rect.Height - 14) / 2);
		}
		using (Font font2 = new Font((it.Kind == "origin") ? "Segoe UI" : "Consolas", 9.5f, (it.Kind == "origin") ? FontStyle.Bold : FontStyle.Regular))
		{
			using SolidBrush brush3 = new SolidBrush(it.Restorable ? Theme.TextPrimary : Theme.TextLabel);
			string text = ((it.Kind == "origin") ? "ORIGIN" : it.Label);
			if (!string.IsNullOrEmpty(it.ComputerName))
			{
				text = text + "  ·  " + it.ComputerName;
			}
			g.DrawString(text, font2, brush3, rect.Left + 32, rect.Top + (rect.Height - 16) / 2);
		}
		using Font font3 = new Font("Segoe UI", 8f);
		using SolidBrush brush4 = new SolidBrush(Theme.TextLabel);
		string s2 = (it.Restorable ? L.RestoreClickToApply : L.RestoreEmpty);
		SizeF sizeF = g.MeasureString(s2, font3);
		g.DrawString(s2, font3, brush4, (float)rect.Right - sizeF.Width - 12f, (float)rect.Top + ((float)rect.Height - sizeF.Height) / 2f);
	}

	private void DrawNavBtn(Graphics g, Rectangle rect, string text, bool enabled, bool hover, bool pressed)
	{
		Color color = ((!enabled) ? Color.FromArgb(28, 36, 50) : (hover ? Color.FromArgb(40, 56, 84) : Theme.SecondaryBtn));
		if (pressed && enabled)
		{
			color = Color.FromArgb(20, 28, 42);
		}
		using (GraphicsPath path = MainForm_RoundedRect(rect, 6))
		{
			using SolidBrush brush = new SolidBrush(color);
			g.FillPath(brush, path);
		}
		using (GraphicsPath path2 = MainForm_RoundedRect(rect, 6))
		{
			using Pen pen = new Pen(Theme.SecondaryBorder, 1f);
			g.DrawPath(pen, path2);
		}
		using Font font = new Font("Segoe UI", 9f, FontStyle.Regular);
		using SolidBrush brush2 = new SolidBrush(enabled ? Theme.TextPrimary : Theme.TextLabel);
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
}
