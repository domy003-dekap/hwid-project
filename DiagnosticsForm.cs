using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HwidChanger;

public class DiagnosticsForm : Form
{
	public delegate bool SendDiagDelegate(string report, out string error);

	private string _report = "";

	private bool _collected;

	private bool _sendEnabled;

	private readonly Func<Action<string>, string> _collector;

	private readonly SendDiagDelegate _send;

	private TextBox _box;

	private string _statusText = "";

	private Color _statusColor = Theme.TextLabel;

	private Rectangle _rectClose;

	private Rectangle _rectCard;

	private Rectangle _rectCopy;

	private Rectangle _rectSave;

	private Rectangle _rectSend;

	private Rectangle _rectBtnClose;

	private bool _hoverClose;

	private bool _hoverCopy;

	private bool _hoverSave;

	private bool _hoverSend;

	private bool _hoverBtnClose;

	private bool _pressedCopy;

	private bool _pressedSave;

	private bool _pressedSend;

	private bool _pressedBtnClose;

	private const int W = 600;

	private const int H = 486;

	private const int TitleH = 40;

	public DiagnosticsForm(Func<Action<string>, string> collector, SendDiagDelegate sendAction)
	{
		_collector = collector;
		_send = sendAction;
		Text = "HwidChanger";
		base.FormBorderStyle = FormBorderStyle.None;
		base.ControlBox = false;
		base.StartPosition = FormStartPosition.CenterParent;
		base.ShowInTaskbar = false;
		base.ClientSize = new Size(600, 486);
		BackColor = Theme.BgInner;
		DoubleBuffered = true;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Native.ApplyRoundRegion(this, 12);
		_rectCard = new Rectangle(20, 92, 560, 274);
		_box = new TextBox();
		_box.Multiline = true;
		_box.ReadOnly = true;
		_box.ScrollBars = ScrollBars.Vertical;
		_box.WordWrap = true;
		_box.BackColor = Theme.HwidBg;
		_box.ForeColor = Theme.TextPrimary;
		_box.BorderStyle = BorderStyle.None;
		_box.Font = new Font("Consolas", 9f);
		_box.TabStop = false;
		_box.Bounds = new Rectangle(_rectCard.X + 12, _rectCard.Y + 10, _rectCard.Width - 24, _rectCard.Height - 20);
		_box.Text = "";
		base.Controls.Add(_box);
		_statusColor = Theme.TextLabel;
		_statusText = L.DiagCollecting;
		_sendEnabled = false;
		base.MouseDown += OnMouseDown;
		base.MouseMove += OnMouseMove;
		base.MouseUp += OnMouseUp;
		base.MouseLeave += delegate
		{
			_hoverClose = (_hoverCopy = (_hoverSave = (_hoverSend = (_hoverBtnClose = false))));
			Invalidate();
		};
		base.KeyPreview = true;
		base.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Escape)
			{
				Close();
			}
		};
		base.Shown += delegate
		{
			StartCollect();
		};
	}

	private void OnMouseDown(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			if (_rectClose.Contains(e.Location))
			{
				Close();
			}
			else if (_rectCopy.Contains(e.Location))
			{
				_pressedCopy = true;
				Invalidate();
			}
			else if (_rectSave.Contains(e.Location))
			{
				_pressedSave = true;
				Invalidate();
			}
			else if (_sendEnabled && _rectSend.Contains(e.Location))
			{
				_pressedSend = true;
				Invalidate();
			}
			else if (_rectBtnClose.Contains(e.Location))
			{
				_pressedBtnClose = true;
				Invalidate();
			}
			else if (e.Y < 40)
			{
				Native.ReleaseCapture();
				Native.SendMessage(base.Handle, 161, 2, 0);
			}
		}
	}

	private void OnMouseMove(object sender, MouseEventArgs e)
	{
		bool hoverClose = _hoverClose;
		bool hoverCopy = _hoverCopy;
		bool hoverSave = _hoverSave;
		bool hoverSend = _hoverSend;
		bool hoverBtnClose = _hoverBtnClose;
		_hoverClose = _rectClose.Contains(e.Location);
		_hoverCopy = _rectCopy.Contains(e.Location);
		_hoverSave = _rectSave.Contains(e.Location);
		_hoverSend = _sendEnabled && _rectSend.Contains(e.Location);
		_hoverBtnClose = _rectBtnClose.Contains(e.Location);
		if (hoverClose != _hoverClose || hoverCopy != _hoverCopy || hoverSave != _hoverSave || hoverSend != _hoverSend || hoverBtnClose != _hoverBtnClose)
		{
			Invalidate();
		}
		Cursor = ((_hoverClose || _hoverCopy || _hoverSave || _hoverSend || _hoverBtnClose) ? Cursors.Hand : Cursors.Default);
	}

	private void OnMouseUp(object sender, MouseEventArgs e)
	{
		bool flag = _pressedCopy && _rectCopy.Contains(e.Location);
		bool flag2 = _pressedSave && _rectSave.Contains(e.Location);
		bool flag3 = _pressedSend && _sendEnabled && _rectSend.Contains(e.Location);
		bool num = _pressedBtnClose && _rectBtnClose.Contains(e.Location);
		_pressedCopy = (_pressedSave = (_pressedSend = (_pressedBtnClose = false)));
		Invalidate();
		if (flag)
		{
			DoCopy();
		}
		if (flag2)
		{
			DoSave();
		}
		if (flag3)
		{
			DoSend();
		}
		if (num)
		{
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
		_rectClose = Theme.DrawDialogTitleBar(graphics, base.ClientSize.Width, L.DiagTitle, showClose: true, _hoverClose);
		using (Font font = new Font("Segoe UI", 8.5f, FontStyle.Regular))
		{
			using SolidBrush brush2 = new SolidBrush(Theme.TextSecondary);
			graphics.DrawString(layoutRectangle: new RectangleF(20f, 50f, 560f, 36f), s: L.DiagIntro, font: font, brush: brush2);
		}
		using (GraphicsPath path = Theme.RoundedRect(_rectCard, 8))
		{
			using (SolidBrush brush3 = new SolidBrush(Theme.HwidBg))
			{
				graphics.FillPath(brush3, path);
			}
			using Pen pen = new Pen(Theme.HwidBorder, 1f);
			graphics.DrawPath(pen, path);
		}
		using (Font font2 = new Font("Segoe UI", 8.75f, FontStyle.Regular))
		{
			using SolidBrush brush4 = new SolidBrush(_statusColor);
			graphics.DrawString(layoutRectangle: new RectangleF(20f, _rectCard.Bottom + 10, 560f, 38f), s: _statusText ?? "", font: font2, brush: brush4);
		}
		int num = base.ClientSize.Height - 54;
		int num2 = 36;
		int num3 = 10;
		_rectCopy = new Rectangle(20, num, 124, num2);
		_rectSave = new Rectangle(_rectCopy.Right + num3, num, 124, num2);
		_rectSend = new Rectangle(_rectSave.Right + num3, num, 192, num2);
		_rectBtnClose = new Rectangle(490, num, 90, num2);
		Theme.DrawSecondaryButton(graphics, _rectCopy, L.DiagCopy, _hoverCopy, _pressedCopy, enabled: true);
		Theme.DrawSecondaryButton(graphics, _rectSave, L.DiagSave, _hoverSave, _pressedSave, enabled: true);
		Theme.DrawPrimaryButton(graphics, _rectSend, L.DiagSend, _hoverSend, _pressedSend, _sendEnabled);
		Theme.DrawSecondaryButton(graphics, _rectBtnClose, L.DiagClose, _hoverBtnClose, _pressedBtnClose, enabled: true);
		Theme.DrawWindowBorder(graphics, base.ClientSize);
	}

	private void SetStatus(string text, Color color)
	{
		_statusText = text ?? "";
		_statusColor = color;
		Invalidate();
	}

	private string CurrentReportText()
	{
		if (_collected && !string.IsNullOrEmpty(_report))
		{
			return _report;
		}
		if (_box == null)
		{
			return "";
		}
		return _box.Text ?? "";
	}

	private void StartCollect()
	{
		if (_collected)
		{
			return;
		}
		if (_collector == null)
		{
			OnCollected("");
			return;
		}
		Thread thread = new Thread((ThreadStart)delegate
		{
			Action<string> arg = delegate(string s)
			{
				try
				{
					BeginInvoke((MethodInvoker)delegate
					{
						if (!base.IsDisposed)
						{
							_box.AppendText(s + "\r\n");
						}
					});
				}
				catch
				{
				}
			};
			string text;
			try
			{
				text = _collector(arg);
			}
			catch (Exception ex)
			{
				text = "collect error: " + ex.Message;
			}
			string final = text;
			try
			{
				BeginInvoke((MethodInvoker)delegate
				{
					if (!base.IsDisposed)
					{
						OnCollected(final);
					}
				});
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void OnCollected(string report)
	{
		_report = report ?? "";
		_collected = true;
		_box.Text = _report;
		try
		{
			_box.Select(0, 0);
		}
		catch
		{
		}
		_sendEnabled = _send != null;
		SetStatus(L.DiagReady, Theme.TextLabel);
	}

	private void DoCopy()
	{
		string text = CurrentReportText();
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		for (int i = 0; i < 5; i++)
		{
			try
			{
				Clipboard.SetDataObject(text, copy: true, 3, 50);
				SetStatus(L.DiagCopied, Theme.SuccessGreen);
				return;
			}
			catch
			{
				Thread.Sleep(50);
			}
		}
		SetStatus(L.DiagCopyFailed, Color.FromArgb(255, 130, 100));
	}

	private void DoSave()
	{
		string contents = CurrentReportText();
		try
		{
			using SaveFileDialog saveFileDialog = new SaveFileDialog();
			saveFileDialog.Filter = "Text|*.txt";
			saveFileDialog.FileName = "hwidchanger-diagnostics.txt";
			if (saveFileDialog.ShowDialog(this) == DialogResult.OK)
			{
				File.WriteAllText(saveFileDialog.FileName, contents, Encoding.UTF8);
				SetStatus(L.DiagSaved, Theme.SuccessGreen);
			}
		}
		catch (Exception ex)
		{
			SetStatus(L.DiagSaveFailed + ex.Message, Color.FromArgb(255, 130, 100));
		}
	}

	private void DoSend()
	{
		if (_send == null || !_sendEnabled)
		{
			return;
		}
		string report = CurrentReportText();
		if (string.IsNullOrEmpty(report))
		{
			return;
		}
		_sendEnabled = false;
		SetStatus(L.DiagSending, Theme.TextLabel);
		Thread thread = new Thread((ThreadStart)delegate
		{
			bool ok = false;
			string error = null;
			try
			{
				ok = _send(report, out error);
			}
			catch (Exception ex)
			{
				ok = false;
				error = ex.Message;
			}
			string capturedErr = error;
			try
			{
				BeginInvoke((MethodInvoker)delegate
				{
					if (!base.IsDisposed)
					{
						if (ok)
						{
							SetStatus(L.DiagSent, Theme.SuccessGreen);
						}
						else
						{
							string text = (string.IsNullOrEmpty(capturedErr) ? "offline" : capturedErr);
							if (text.Length > 70)
							{
								text = text.Substring(0, 70) + "…";
							}
							_sendEnabled = true;
							SetStatus(string.Format(L.DiagSendFailed, text), Color.FromArgb(255, 130, 100));
						}
					}
				});
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}
}
