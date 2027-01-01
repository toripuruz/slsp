using BaseLib.Abstracts;
using Godot;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Extensions;

namespace TwinDragonsMod.TwinDragonsModCode.Duo;

/// <summary>
/// 兄妹それぞれの表示。前に立つ方にだけ「ため」の数が出て、後ろの方は「-」になる。
/// 表示のためだけのもので、カードのコストには使わない。数え場所は <see cref="DuoState"/>。
/// </summary>
public abstract class ChargeDisplay(string id, string texture) : BasicCustomResource(id)
{
    // 0は「後ろにいる」、1以上は「前にいて、ためはその数から1引いたもの」
    private const int Behind = 0;

    public void Show(bool inFront, int charge) => Amount = inFront ? charge + 1 : Behind;

    public override string GetTextForAmount(int displayAmount) => displayAmount <= Behind ? "-" : $"{displayAmount - 1}";
    public override bool ShouldShowDisplay() => Owner?.Character is Character.TwinDragons || Amount > Behind;
    public override string TexturePath => texture.ImagePath();
    public override string IconPath => TexturePath;
}

/// <summary>妹。戦闘は妹が前に立って始まる。</summary>
public sealed class SisterCharge() : ChargeDisplay("TWINDRAGONSMOD-SISTER_CHARGE", "charui/sister.png")
{
    public override Color MainColor => new("5c1410");

    public override void PrepForCombat<T>(MegaCrit.Sts2.Core.Entities.Players.PlayerCombatState playerCombatState)
    {
        base.PrepForCombat<T>(playerCombatState);
        Show(inFront: true, charge: 0);
    }
}

public sealed class BrotherCharge() : ChargeDisplay("TWINDRAGONSMOD-BROTHER_CHARGE", "charui/brother.png")
{
    public override Color MainColor => new("12305c");
}
