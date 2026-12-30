using BaseLib.Abstracts;
using Godot;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Extensions;

namespace TwinDragonsMod.TwinDragonsModCode.Ki;

/// <summary>気。上限を超えた分は失われ、戦闘が終わるまでターンをまたいで残る。</summary>
public abstract class KiResource(string id) : BasicCustomResource(id)
{
    public override int Amount
    {
        get => base.Amount;
        set => base.Amount = KiRules.Clamp(value);
    }

    public override string GetTextForAmount(int displayAmount) => $"{displayAmount}/{Balance.KiCap}";

    public override bool ShouldShowDisplay() => Owner?.Character is Character.TwinDragons || Amount > 0;
}

public sealed class RedKi() : KiResource("TWINDRAGONSMOD-RED_KI")
{
    public override string TexturePath => "charui/red_ki.png".ImagePath();
    public override string IconPath => TexturePath;
    public override Color MainColor => new("5c1410");
}

public sealed class BlueKi() : KiResource("TWINDRAGONSMOD-BLUE_KI")
{
    public override string TexturePath => "charui/blue_ki.png".ImagePath();
    public override string IconPath => TexturePath;
    public override Color MainColor => new("12305c");
}
