using BaseLib.Abstracts;
using Godot;
using TwinDragonsMod.TwinDragonsModCode.Extensions;

namespace TwinDragonsMod.TwinDragonsModCode.Character;

public class TwinDragonsCardPool : CustomCardPoolModel
{
    public override string Title => TwinDragons.CharacterId; // 画面には出ない
    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();

    // カード枠の色。紫
    public override float H => 0.75f;
    public override float S => 0.9f;
    public override float V => 0.9f;
    public override Color DeckEntryCardColor => TwinDragons.Color;
    public override bool IsColorless => false;
}

public class TwinDragonsRelicPool : CustomRelicPoolModel
{
    public override Color LabOutlineColor => TwinDragons.Color;
    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}

public class TwinDragonsPotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => TwinDragons.Color;
    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}
