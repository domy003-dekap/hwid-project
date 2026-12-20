using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace HwidChanger;

public class ConfirmForm : Form
{
	private readonly TextBox _body;

	private readonly string _title;

	private readonly string _confirmText;

	private readonly string _cancelText;

	private Rectangle _rectClose;

	private Rectangle _rectCard;

	private Rectangle _rectConfirm;

	private Rectangle _rectCancel;

	private bool _hoverClose;

	private bool _hoverConfirm;

	private bool _hoverCancel;

	private bool _pressedConfirm;

	private bool _pressedCancel;

	private const int W = 520;

	private const int H = 434;

	private const int TitleH = 40;

	public ConfirmForm(string title, string body, string confirmText, string cancelText)
	{
		_title = title;
		_confirmText = confirmText;
		_cancelText = cancelText;
		base.FormBorderStyle = FormBorderStyle.None;
		base.ControlBox = false;
		base.ClientSize = new Size(520, 434);
		base.StartPosition = FormStartPosition.CenterParent;
		BackColor = Theme.BgInner;
		DoubleBuffered = true;
		base.ShowInTaskbar = false;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Native.ApplyRoundRegion(this, 12);
		_rectCard = new Rectangle(20, 58, 480, 300);
		_body = new TextBox();
		_body.Multiline = true;
		_body.ReadOnly = true;
		_body.WordWrap = true;
		_body.ScrollBars = ScrollBars.Vertical;
		_body.BorderStyle = BorderStyle.None;
		_body.BackColor = Theme.HwidBg;
		_body.ForeColor = Theme.TextSecondary;
		_body.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
		_body.TabStop = false;
		_body.Bounds = new Rectangle(_rectCard.X + 12, _rectCard.Y + 12, _rectCard.Width - 24, _rectCard.Height - 24);
		_body.Text = body;
		try
		{
			_body.Select(0, 0);
		}
		catch
		{
		}
		base.Controls.Add(_body);
		base.MouseDown += OnMouseDown;
		base.MouseMove += OnMouseMove;
		base.MouseUp += OnMouseUp;
		base.MouseLeave += delegate
		{
			_hoverClose = (_hoverConfirm = (_hoverCancel = false));
			Invalidate();
		};
		base.KeyPreview = true;
		base.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Escape)
			{
				base.DialogResult = DialogResult.Cancel;
				Close();
			}
		};
	}

	private void OnMouseDown(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			if (_rectClose.Contains(e.Location))
			{
				base.DialogResult = DialogResult.Cancel;
				Close();
			}
			else if (_rectConfirm.Contains(e.Location))
			{
				_pressedConfirm = true;
				Invalidate();
			}
			else if (_rectCancel.Contains(e.Location))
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
	}

	private void OnMouseMove(object sender, MouseEventArgs e)
	{
		bool hoverClose = _hoverClose;
		bool hoverConfirm = _hoverConfirm;
		bool hoverCancel = _hoverCancel;
		_hoverClose = _rectClose.Contains(e.Location);
		_hoverConfirm = _rectConfirm.Contains(e.Location);
		_hoverCancel = _rectCancel.Contains(e.Location);
		if (hoverClose != _hoverClose || hoverConfirm != _hoverConfirm || hoverCancel != _hoverCancel)
		{
			Invalidate();
		}
		Cursor = ((_hoverClose || _hoverConfirm || _hoverCancel) ? Cursors.Hand : Cursors.Default);
	}

	private void OnMouseUp(object sender, MouseEventArgs e)
	{
		bool num = _pressedConfirm && _rectConfirm.Contains(e.Location);
		bool flag = _pressedCancel && _rectCancel.Contains(e.Location);
		_pressedConfirm = (_pressedCancel = false);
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
		_rectClose = Theme.DrawDialogTitleBar(graphics, base.ClientSize.Width, _title, showClose: true, _hoverClose);
		using (GraphicsPath path = Theme.RoundedRect(_rectCard, 8))
		{
			using (SolidBrush brush2 = new SolidBrush(Theme.HwidBg))
			{
				graphics.FillPath(brush2, path);
			}
			using Pen pen = new Pen(Theme.HwidBorder, 1f);
			graphics.DrawPath(pen, path);
		}
		int num = 38;
		int num2 = 12;
		int num3 = 210;
		int num4 = 120;
		int num5 = base.ClientSize.Height - num - 18;
		_rectConfirm = new Rectangle(498 - num3, num5, num3, num);
		_rectCancel = new Rectangle(_rectConfirm.Left - num2 - num4, num5, num4, num);
		Theme.DrawSecondaryButton(graphics, _rectCancel, _cancelText, _hoverCancel, _pressedCancel, enabled: true);
		Theme.DrawPrimaryButton(graphics, _rectConfirm, _confirmText, _hoverConfirm, _pressedConfirm, enabled: true);
		Theme.DrawWindowBorder(graphics, base.ClientSize);
	}
}
