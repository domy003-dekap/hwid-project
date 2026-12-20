using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace HwidChanger;

public class EulaForm : Form
{
	private readonly TextBox _body;

	private bool _accepted;

	private Rectangle _rectClose;

	private Rectangle _rectCard;

	private Rectangle _rectLink;

	private Rectangle _rectCheck;

	private Rectangle _rectAccept;

	private Rectangle _rectDecline;

	private bool _hoverClose;

	private bool _hoverAccept;

	private bool _hoverDecline;

	private bool _hoverCheck;

	private bool _hoverLink;

	private bool _pressedAccept;

	private bool _pressedDecline;

	private const int W = 520;

	private const int H = 528;

	private const int TitleH = 40;

	public EulaForm()
	{
		base.FormBorderStyle = FormBorderStyle.None;
		base.ControlBox = false;
		base.ClientSize = new Size(520, 528);
		base.StartPosition = FormStartPosition.CenterParent;
		BackColor = Theme.BgInner;
		DoubleBuffered = true;
		base.ShowInTaskbar = false;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Native.ApplyRoundRegion(this, 12);
		_rectCard = new Rectangle(20, 72, 480, 294);
		_body = new TextBox();
		_body.Multiline = true;
		_body.ReadOnly = true;
		_body.WordWrap = true;
		_body.ScrollBars = ScrollBars.Vertical;
		_body.BorderStyle = BorderStyle.None;
		_body.BackColor = Theme.HwidBg;
		_body.ForeColor = Theme.TextSecondary;
		_body.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
		_body.TabStop = false;
		_body.Bounds = new Rectangle(_rectCard.X + 12, _rectCard.Y + 12, _rectCard.Width - 24, _rectCard.Height - 24);
		_body.Text = Eula.Body;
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
			_hoverClose = (_hoverAccept = (_hoverDecline = (_hoverCheck = (_hoverLink = false))));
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
		if (_rectLink.Contains(e.Location))
		{
			try
			{
				Process.Start(Eula.Url);
				return;
			}
			catch
			{
				return;
			}
		}
		if (_rectCheck.Contains(e.Location))
		{
			_accepted = !_accepted;
			Invalidate();
		}
		else if (_accepted && _rectAccept.Contains(e.Location))
		{
			_pressedAccept = true;
			Invalidate();
		}
		else if (_rectDecline.Contains(e.Location))
		{
			_pressedDecline = true;
			Invalidate();
		}
		else if (e.Y < 40)
		{
			Native.ReleaseCapture();
			Native.SendMessage(base.Handle, 161, 2, 0);
		}
	}

	private void OnMouseMove(object sender, MouseEventArgs e)
	{
		bool hoverClose = _hoverClose;
		bool hoverAccept = _hoverAccept;
		bool hoverDecline = _hoverDecline;
		bool hoverCheck = _hoverCheck;
		bool hoverLink = _hoverLink;
		_hoverClose = _rectClose.Contains(e.Location);
		_hoverAccept = _rectAccept.Contains(e.Location);
		_hoverDecline = _rectDecline.Contains(e.Location);
		_hoverCheck = _rectCheck.Contains(e.Location);
		_hoverLink = _rectLink.Contains(e.Location);
		if (hoverClose != _hoverClose || hoverAccept != _hoverAccept || hoverDecline != _hoverDecline || hoverCheck != _hoverCheck || hoverLink != _hoverLink)
		{
			Invalidate();
		}
		bool flag = _hoverClose || _hoverDecline || _hoverCheck || _hoverLink || (_accepted && _hoverAccept);
		Cursor = (flag ? Cursors.Hand : Cursors.Default);
	}

	private void OnMouseUp(object sender, MouseEventArgs e)
	{
		bool num = _pressedAccept && _accepted && _rectAccept.Contains(e.Location);
		bool flag = _pressedDecline && _rectDecline.Contains(e.Location);
		_pressedAccept = (_pressedDecline = false);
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
		_rectClose = Theme.DrawDialogTitleBar(graphics, base.ClientSize.Width, L.EulaTitle, showClose: true, _hoverClose);
		using (Font font = new Font("Segoe UI", 8.5f, FontStyle.Regular))
		{
			using SolidBrush brush2 = new SolidBrush(Theme.TextSecondary);
			graphics.DrawString(L.EulaSub, font, brush2, 22f, 50f);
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
		using (Font font2 = new Font("Segoe UI", 8.75f, _hoverLink ? FontStyle.Underline : FontStyle.Regular))
		{
			string eulaFullLink = L.EulaFullLink;
			SizeF sizeF = graphics.MeasureString(eulaFullLink, font2);
			_rectLink = new Rectangle(22, _rectCard.Bottom + 12, (int)sizeF.Width + 2, (int)sizeF.Height + 2);
			using SolidBrush brush4 = new SolidBrush(Theme.AccentBlue);
			graphics.DrawString(eulaFullLink, font2, brush4, _rectLink.X, _rectLink.Y);
		}
		_rectCheck = new Rectangle(20, _rectLink.Bottom + 10, 480, 30);
		if (_hoverCheck)
		{
			using GraphicsPath path2 = Theme.RoundedRect(_rectCheck, 6);
			using SolidBrush brush5 = new SolidBrush(Color.FromArgb(18, 255, 255, 255));
			graphics.FillPath(brush5, path2);
		}
		int num = 18;
		Rectangle r = new Rectangle(_rectCheck.Left + 6, _rectCheck.Top + (_rectCheck.Height - num) / 2, num, num);
		using (GraphicsPath path3 = Theme.RoundedRect(r, 4))
		{
			Color color = (_accepted ? Theme.AccentBlue : Theme.HwidBg);
			Color color2 = (_accepted ? Theme.AccentBlue : Theme.CardBorder);
			using (SolidBrush brush6 = new SolidBrush(color))
			{
				graphics.FillPath(brush6, path3);
			}
			using Pen pen2 = new Pen(color2, 1.3f);
			graphics.DrawPath(pen2, path3);
		}
		if (_accepted)
		{
			using Pen pen3 = new Pen(Theme.AccentBlueText, 2f)
			{
				StartCap = LineCap.Round,
				EndCap = LineCap.Round
			};
			graphics.DrawLine(pen3, r.Left + 4, r.Top + 9, r.Left + 7, r.Top + 12);
			graphics.DrawLine(pen3, r.Left + 7, r.Top + 12, r.Right - 4, r.Top + 5);
		}
		using (Font font3 = new Font("Segoe UI", 9.5f, FontStyle.Regular))
		{
			using SolidBrush brush7 = new SolidBrush(Theme.TextPrimary);
			graphics.DrawString(L.EulaCheckbox, font3, brush7, r.Right + 10, _rectCheck.Top + 6);
		}
		int num2 = 38;
		int num3 = 12;
		int num4 = 210;
		int num5 = 140;
		int num6 = base.ClientSize.Height - num2 - 18;
		_rectAccept = new Rectangle(498 - num4, num6, num4, num2);
		_rectDecline = new Rectangle(_rectAccept.Left - num3 - num5, num6, num5, num2);
		Theme.DrawSecondaryButton(graphics, _rectDecline, L.EulaDecline, _hoverDecline, _pressedDecline, enabled: true);
		Theme.DrawPrimaryButton(graphics, _rectAccept, L.EulaAccept, _hoverAccept, _pressedAccept, _accepted);
		Theme.DrawWindowBorder(graphics, base.ClientSize);
	}
}
