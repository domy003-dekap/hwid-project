using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace HwidChanger;

public class UpdateRequiredForm : Form
{
	private readonly string _downloadUrl;

	private Rectangle _rectUpdate;

	private Rectangle _rectExit;

	private bool _hoverUpdate;

	private bool _hoverExit;

	private bool _pressedUpdate;

	private bool _pressedExit;

	private const int W = 460;

	private const int H = 204;

	public UpdateRequiredForm(string downloadUrl)
	{
		_downloadUrl = downloadUrl;
		base.FormBorderStyle = FormBorderStyle.None;
		base.ControlBox = false;
		base.ClientSize = new Size(460, 204);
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
			_hoverUpdate = (_hoverExit = false);
			Invalidate();
		};
		base.KeyPreview = true;
		base.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Escape)
			{
				Application.Exit();
			}
		};
	}

	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		if (e.CloseReason == CloseReason.UserClosing && base.DialogResult == DialogResult.None)
		{
			e.Cancel = true;
		}
		else
		{
			base.OnFormClosing(e);
		}
	}

	private void OnMouseDown(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			if (_rectUpdate.Contains(e.Location))
			{
				_pressedUpdate = true;
				Invalidate();
			}
			else if (_rectExit.Contains(e.Location))
			{
				_pressedExit = true;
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
		bool hoverUpdate = _hoverUpdate;
		bool hoverExit = _hoverExit;
		_hoverUpdate = _rectUpdate.Contains(e.Location);
		_hoverExit = _rectExit.Contains(e.Location);
		if (hoverUpdate != _hoverUpdate || hoverExit != _hoverExit)
		{
			Invalidate();
		}
		Cursor = ((_hoverUpdate || _hoverExit) ? Cursors.Hand : Cursors.Default);
	}

	private void OnMouseUp(object sender, MouseEventArgs e)
	{
		bool num = _pressedUpdate && _rectUpdate.Contains(e.Location);
		bool flag = _pressedExit && _rectExit.Contains(e.Location);
		_pressedUpdate = (_pressedExit = false);
		Invalidate();
		if (num)
		{
			base.DialogResult = DialogResult.OK;
			Close();
		}
		if (flag)
		{
			Application.Exit();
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
		Theme.DrawDialogTitleBar(graphics, base.ClientSize.Width, "HwidChanger", showClose: false, hoverClose: false);
		using (Font font = new Font("Segoe UI", 10.5f, FontStyle.Regular))
		{
			using SolidBrush brush2 = new SolidBrush(Theme.TextPrimary);
			RectangleF layoutRectangle = new RectangleF(28f, 60f, base.ClientSize.Width - 56, 62f);
			StringFormat stringFormat = new StringFormat();
			stringFormat.Alignment = StringAlignment.Center;
			stringFormat.LineAlignment = StringAlignment.Near;
			graphics.DrawString(L.UpdateRequired, font, brush2, layoutRectangle, stringFormat);
		}
		int num = 180;
		int num2 = 38;
		int num3 = 14;
		int num4 = num * 2 + num3;
		int num5 = base.ClientSize.Height - num2 - 20;
		int num6 = (base.ClientSize.Width - num4) / 2;
		_rectExit = new Rectangle(num6, num5, num, num2);
		_rectUpdate = new Rectangle(num6 + num + num3, num5, num, num2);
		Theme.DrawSecondaryButton(graphics, _rectExit, L.Exit, _hoverExit, _pressedExit, enabled: true);
		Theme.DrawPrimaryButton(graphics, _rectUpdate, L.UpdateNow, _hoverUpdate, _pressedUpdate, enabled: true);
		Theme.DrawWindowBorder(graphics, base.ClientSize);
	}
}
