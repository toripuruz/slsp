using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Cards;
using TwinDragonsMod.TwinDragonsModCode.Extensions;
using TwinDragonsMod.TwinDragonsModCode.Relics;

namespace TwinDragonsMod.TwinDragonsModCode.Character;

/// <summary>双龍。音や画面の切り替わりなどは、ゲーム本体の仮素材を使う。</summary>
public class TwinDragons : PlaceholderCharacterModel
{
    public const string CharacterId = "TwinDragons";
    public static readonly Color Color = new("7a4fb5");

    public override Color NameColor => Color;
    // 地図に描く線。地図の上で見えるように、キャラクターの色より鮮やかにする
    public override Color MapDrawingColor => new("6f2dbd");
    // 協力プレイで、仲間の画面に出る狙いの線
    public override Color RemoteTargetingLineColor => new("a47be8ff");
    public override Color RemoteTargetingLineOutline => new("3b2068ff");
    public override Color EnergyLabelOutlineColor => new("3b2068ff");
    public override Color DialogueColor => new("46307a");
    public override VfxColor SpeechBubbleColor => VfxColor.Purple;
    public override CharacterGender Gender => CharacterGender.Neutral;
    public override int StartingHp => DuoCards.StartingHp;
    public override int StartingGold => DuoCards.StartingGold;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<DuoStrike>(), ModelDb.Card<DuoStrike>(), ModelDb.Card<DuoStrike>(), ModelDb.Card<DuoStrike>(),
        ModelDb.Card<DuoDefend>(), ModelDb.Card<DuoDefend>(), ModelDb.Card<DuoDefend>(), ModelDb.Card<DuoDefend>(),
        ModelDb.Card<DuoVanguard>(), ModelDb.Card<DuoRearguard>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<PairedDragonPendant>()];

    public override CardPoolModel CardPool => ModelDb.CardPool<TwinDragonsCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<TwinDragonsRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<TwinDragonsPotionPool>();

    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }
    public override string CustomIconTexturePath => "character_icon.png".CharacterUiPath();
    public override string CustomIconOutlineTexturePath => "character_icon_outline.png".CharacterUiPath();
    /// <summary>休憩所と商人では、戦闘中の兄妹の絵を並べて立たせる。</summary>
    public override string CustomRestSiteAnimPath => $"{MainFile.ResPath}/scenes/rest_site.tres";
    public override string CustomMerchantAnimPath => $"{MainFile.ResPath}/scenes/merchant.tres";
    public override string CustomEnergyCounterPath => $"{MainFile.ResPath}/scenes/energy_counter.tres";
    /// <summary>カードが飛ぶ時の軌跡。動かすのは、シーンから呼ぶゲーム本体のスクリプト。</summary>
    public override string CustomTrailPath => $"{MainFile.ResPath}/scenes/card_trail.tres";
    /// <summary>戦闘中の兄妹。動かすのは <see cref="Duo.DuoStage"/>。</summary>
    public override string CustomVisualPath => $"{MainFile.ResPath}/scenes/combat.tres";
    /// <summary>選択画面の背景。中身はシーンだが、PckPackerが.tscnを受け付けないため.tresにしている。</summary>
    public override string CustomCharacterSelectBg => $"{MainFile.ResPath}/scenes/char_select_bg.tres";
    public override string CustomCharacterSelectIconPath => "char_select.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker.png".CharacterUiPath();
}
