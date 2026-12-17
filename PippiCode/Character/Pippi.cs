using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Pippi.PippiCode.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Character;

public class Pippi : PlaceholderCharacterModel
{
    public const string CharacterId = "Pippi";
    internal const string EnergyIconPath = MainFile.ResPath + "/images/ui/energy.tres";
    internal const string TextEnergyIconPath = MainFile.ResPath + "/images/ui/energy_text.png";
    
    public static readonly Color Color = new("ffffff");

    private static readonly Color OsuPink = new("ff66aa");

    public override Color NameColor => Color;
    public override Color MapDrawingColor => OsuPink;
    public override Color RemoteTargetingLineColor => OsuPink;
    public override CharacterGender Gender => CharacterGender.Neutral;
    public override int StartingHp => 70;
    internal const float AttackContactTime = 0.30f;
    public override float AttackAnimDelay => AttackContactTime;
    public override float CastAnimDelay => 0.35f;
    public override float PowerUpAnimDelay => 0.55f;
    public override float DeathAnimTime => 2.1f;
    public override List<string> GetArchitectAttackVfx() =>
    [
        "vfx/vfx_attack_slash", "vfx/vfx_starry_impact", "vfx/vfx_attack_blunt",
        "vfx/vfx_starry_impact", "vfx/vfx_attack_slash", "vfx/vfx_attack_blunt", "vfx/vfx_starry_impact"
    ];
    public override string CustomVisualPath =>
        $"{MainFile.ResPath}/scenes/creature_visuals/pippi_battle_visuals.tscn";
    public override string CustomEnergyCounterPath =>
        $"{MainFile.ResPath}/scenes/ui/pippi_energy_counter.tscn";
    public override string CustomMerchantAnimPath =>
        $"{MainFile.ResPath}/scenes/merchant/pippi_merchant.tscn";
    public override string CustomRestSiteAnimPath =>
        $"{MainFile.ResPath}/scenes/rest_site/pippi_rest_site.tscn";
    private const string TreasureHands = MainFile.ResPath + "/images/ui/hands/pippi_";
    public override string CustomArmPointingTexturePath => TreasureHands + "point.png";
    public override string CustomArmRockTexturePath => TreasureHands + "rock.png";
    public override string CustomArmPaperTexturePath => TreasureHands + "paper.png";
    public override string CustomArmScissorsTexturePath => TreasureHands + "scissors.png";
    
    public override IEnumerable<CardModel> StartingDeck => [
        ModelDb.Card<StrikePippi>(),
        ModelDb.Card<StrikePippi>(),
        ModelDb.Card<StrikePippi>(),
        ModelDb.Card<StrikePippi>(),
        ModelDb.Card<DefendPippi>(),
        ModelDb.Card<DefendPippi>(),
        ModelDb.Card<DefendPippi>(),
        ModelDb.Card<DefendPippi>(),
        ModelDb.Card<Combo>(),
        ModelDb.Card<HandSpeed>(),
        ..(LightMode.Current ? new CardModel[] { ModelDb.Card<NewBeginnings>(), ModelDb.Card<Circles>() } : [])
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<OneNote>()
    ];
    
    public override CardPoolModel CardPool => ModelDb.CardPool<PippiCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<PippiRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<PippiPotionPool>();
    
    /*  PlaceholderCharacterModel will utilize placeholder basegame assets for most of your character assets until you
        override all the other methods that define those assets. 
        These are just some of the simplest assets, given some placeholders to differentiate your character with. 
        You don't have to, but you're suggested to rename these images. */
    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }
    public override string CustomIconTexturePath => "character_icon_char_name.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_char_name.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_char_name_locked.png".CharacterUiPath();
    public override string CustomCharacterSelectBg =>
        $"{MainFile.ResPath}/scenes/screens/char_select/char_select_bg_pippi_motion.tscn";
    public override string CharacterSelectSfx => $"{MainFile.ResPath}/audio/pippi_select.wav";
    public override string CustomAttackSfx
    {
        get
        {
            const string audio = MainFile.ResPath + "/audio/";
            if (RunManager.Instance.DebugOnlyGetState()?.BaseRoom is not EventRoom { CanonicalEvent: TheArchitect })
                return audio + "pippi_attack.tres";

            return SaveManager.Instance.PrefsSave.FastMode == FastModeType.Normal
                ? audio + "pippi_summit_attack.res"
                : audio + "pippi_summit_attack_fast.res";
        }
    }
    public override string CustomMapMarkerPath => CustomIconTexturePath;
}
