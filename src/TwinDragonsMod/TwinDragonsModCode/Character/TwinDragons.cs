using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Cards;
using TwinDragonsMod.TwinDragonsModCode.Extensions;
using TwinDragonsMod.TwinDragonsModCode.Relics;

namespace TwinDragonsMod.TwinDragonsModCode.Character;

/// <summary>双龍。休憩所や商人での見た目などは、絵ができるまでゲーム本体の仮素材を使う。</summary>
public class TwinDragons : PlaceholderCharacterModel
{
    public const string CharacterId = "TwinDragons";
    public static readonly Color Color = new("7a4fb5");

    public override Color NameColor => Color;
    // 地図に描く線。地図の上で見えるように、キャラクターの色より鮮やかにする
    public override Color MapDrawingColor => new("6f2dbd");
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
    /// <summary>戦闘中の兄妹。動かすのは <see cref="Duo.DuoStage"/>。</summary>
    public override string CustomVisualPath => $"{MainFile.ResPath}/scenes/combat.tres";
    /// <summary>選択画面の背景。中身はシーンだが、PckPackerが.tscnを受け付けないため.tresにしている。</summary>
    public override string CustomCharacterSelectBg => $"{MainFile.ResPath}/scenes/char_select_bg.tres";
    public override string CustomCharacterSelectIconPath => "char_select.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker.png".CharacterUiPath();
}
