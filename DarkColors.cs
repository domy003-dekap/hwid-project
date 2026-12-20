using System.Drawing;
using System.Windows.Forms;

namespace HwidChanger;

internal class DarkColors : ProfessionalColorTable
{
	public override Color MenuItemSelected => Theme.SecondaryBtn;

	public override Color MenuItemSelectedGradientBegin => Theme.SecondaryBtn;

	public override Color MenuItemSelectedGradientEnd => Theme.SecondaryBtn;

	public override Color MenuItemPressedGradientBegin => Theme.SecondaryBtn;

	public override Color MenuItemPressedGradientEnd => Theme.SecondaryBtn;

	public override Color MenuItemBorder => Theme.CardBorder;

	public override Color MenuBorder => Theme.CardBorder;

	public override Color ImageMarginGradientBegin => Theme.CardBg;

	public override Color ImageMarginGradientMiddle => Theme.CardBg;

	public override Color ImageMarginGradientEnd => Theme.CardBg;

	public override Color ToolStripDropDownBackground => Theme.CardBg;

	public override Color SeparatorDark => Theme.CardBorder;

	public override Color SeparatorLight => Theme.CardBorder;
}
