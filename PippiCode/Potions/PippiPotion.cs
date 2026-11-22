using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Extensions;

namespace Pippi.PippiCode.Potions;

[Pool(typeof(PippiPotionPool))]
public abstract class PippiPotion : CustomPotionModel
{
	public override string? CustomPackedImagePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionImagePath();
	public override string? CustomPackedOutlinePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionOutlineImagePath();
}