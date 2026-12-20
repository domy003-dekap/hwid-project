using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace HwidChanger;

internal static class Theme
{
	public static readonly Color BgOuter = Color.FromArgb(20, 26, 36);

	public static readonly Color BgInner = Color.FromArgb(20, 26, 36);

	public static readonly Color WindowBorder = Color.FromArgb(46, 58, 76);

	public static readonly Color TitleBarBg = Color.FromArgb(25, 32, 44);

	public static readonly Color TitleBarBorder = Color.FromArgb(36, 46, 62);

	public static readonly Color CardBg = Color.FromArgb(26, 34, 48);

	public static readonly Color CardBorder = Color.FromArgb(42, 54, 72);

	public static readonly Color HwidBg = Color.FromArgb(14, 19, 28);

	public static readonly Color HwidBorder = Color.FromArgb(38, 49, 66);

	public static readonly Color TextPrimary = Color.FromArgb(234, 240, 248);

	public static readonly Color TextSecondary = Color.FromArgb(148, 163, 184);

	public static readonly Color TextLabel = Color.FromArgb(110, 126, 148);

	public static readonly Color AccentBlue = Color.FromArgb(59, 167, 240);

	public static readonly Color AccentBlueText = Color.FromArgb(10, 20, 32);

	public static readonly Color SuccessGreen = Color.FromArgb(74, 222, 164);

	public static readonly Color SecondaryBtn = Color.FromArgb(30, 39, 54);

	public static readonly Color SecondaryBorder = Color.FromArgb(50, 63, 84);

	public static readonly Color DisabledBg = Color.FromArgb(24, 31, 43);

	public static readonly Color DisabledBorder = Color.FromArgb(38, 48, 64);

	public static readonly Color DisabledText = Color.FromArgb(88, 100, 118);

	public const int DialogTitleH = 40;

	public const int CornerRadius = 12;

	public static GraphicsPath RoundedRect(Rectangle r, int radius)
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

	public static Color Lighten(Color c, int amount)
	{
		return Color.FromArgb(c.A, Math.Min(255, c.R + amount), Math.Min(255, c.G + amount), Math.Min(255, c.B + amount));
	}

	public static Color Darken(Color c, int amount)
	{
		return Color.FromArgb(c.A, Math.Max(0, c.R - amount), Math.Max(0, c.G - amount), Math.Max(0, c.B - amount));
	}

	public static GraphicsPath TopRightRoundedRect(Rectangle r, int radius)
	{
		int num = radius * 2;
		GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddLine(r.X, r.Y, r.Right - radius, r.Y);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddLine(r.Right, r.Y + radius, r.Right, r.Bottom);
		graphicsPath.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static Rectangle DrawDialogTitleBar(Graphics g, int width, string title, bool showClose, bool hoverClose)
	{
		using (SolidBrush brush = new SolidBrush(TitleBarBg))
		{
			g.FillRectangle(brush, 0, 0, width, 40);
		}
		using (Pen pen = new Pen(TitleBarBorder, 1f))
		{
			g.DrawLine(pen, 0, 39, width, 39);
		}
		using (Font font = new Font("Segoe UI", 10f, FontStyle.Bold))
		{
			using SolidBrush brush2 = new SolidBrush(TextPrimary);
			g.DrawString(title ?? "", font, brush2, 18f, 10f);
		}
		if (!showClose)
		{
			return Rectangle.Empty;
		}
		Rectangle rectangle = new Rectangle(width - 40, 7, 30, 26);
		if (hoverClose)
		{
			using GraphicsPath path = RoundedRect(rectangle, 6);
			using SolidBrush brush3 = new SolidBrush(Color.FromArgb(205, 58, 62));
			g.FillPath(brush3, path);
		}
		using Pen pen2 = new Pen(hoverClose ? Color.White : TextSecondary, 1.35f)
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round
		};
		float num = (float)rectangle.Left + (float)rectangle.Width / 2f;
		float num2 = (float)rectangle.Top + (float)rectangle.Height / 2f;
		g.DrawLine(pen2, num - 4.5f, num2 - 4.5f, num + 4.5f, num2 + 4.5f);
		g.DrawLine(pen2, num - 4.5f, num2 + 4.5f, num + 4.5f, num2 - 4.5f);
		return rectangle;
	}

	public static void DrawWindowBorder(Graphics g, Size clientSize)
	{
		using GraphicsPath path = RoundedRect(new Rectangle(0, 0, clientSize.Width - 1, clientSize.Height - 1), 12);
		using Pen pen = new Pen(WindowBorder, 1f);
		g.DrawPath(pen, path);
	}

	public static void DrawPrimaryButton(Graphics g, Rectangle rect, string text, bool hover, bool pressed, bool enabled)
	{
		Color color = (enabled ? AccentBlue : DisabledBg);
		if (enabled && hover)
		{
			color = Lighten(color, 12);
		}
		if (enabled && pressed)
		{
			color = Darken(color, 12);
		}
		using (GraphicsPath path = RoundedRect(rect, 8))
		{
			using (SolidBrush brush = new SolidBrush(color))
			{
				g.FillPath(brush, path);
			}
			if (!enabled)
			{
				using Pen pen = new Pen(DisabledBorder, 1f);
				g.DrawPath(pen, path);
			}
		}
		using Font font = new Font("Segoe UI", 10f, FontStyle.Bold);
		using SolidBrush brush2 = new SolidBrush(enabled ? AccentBlueText : DisabledText);
		SizeF sizeF = g.MeasureString(text ?? "", font);
		g.DrawString(text ?? "", font, brush2, (float)rect.Left + ((float)rect.Width - sizeF.Width) / 2f, (float)rect.Top + ((float)rect.Height - sizeF.Height) / 2f);
	}

	public static void DrawSecondaryButton(Graphics g, Rectangle rect, string text, bool hover, bool pressed, bool enabled)
	{
		Color color = (enabled ? SecondaryBtn : DisabledBg);
		if (enabled && hover)
		{
			color = Lighten(color, 10);
		}
		if (enabled && pressed)
		{
			color = Darken(color, 8);
		}
		Color color2 = ((!enabled) ? DisabledBorder : (hover ? Lighten(SecondaryBorder, 12) : SecondaryBorder));
		using (GraphicsPath path = RoundedRect(rect, 8))
		{
			using (SolidBrush brush = new SolidBrush(color))
			{
				g.FillPath(brush, path);
			}
			using Pen pen = new Pen(color2, 1f);
			g.DrawPath(pen, path);
		}
		using Font font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
		using SolidBrush brush2 = new SolidBrush(enabled ? TextPrimary : DisabledText);
		SizeF sizeF = g.MeasureString(text ?? "", font);
		g.DrawString(text ?? "", font, brush2, (float)rect.Left + ((float)rect.Width - sizeF.Width) / 2f, (float)rect.Top + ((float)rect.Height - sizeF.Height) / 2f);
	}
}
