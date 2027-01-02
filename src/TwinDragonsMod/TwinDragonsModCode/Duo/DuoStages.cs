using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace TwinDragonsMod.TwinDragonsModCode.Duo;

/// <summary>戦闘画面の双龍と <see cref="DuoStage"/> をつなぐ。</summary>
internal static class DuoStages
{
    private static readonly ConditionalWeakTable<NCreature, DuoStage> Stages = new();

    /// <summary>画面に出ていない時(テストなど)や、双龍でない時は null。</summary>
    public static DuoStage? Of(Creature creature) => Of(NCombatRoom.Instance?.GetCreatureNode(creature));

    public static DuoStage? Of(NCreature? node)
    {
        if (node?.Entity?.Player?.Character is not Character.TwinDragons || !node.IsNodeReady()) return null;
        return Stages.GetValue(node, n => new DuoStage(n.Visuals.Body));
    }
}

/// <summary>ゲーム本体の動きの命令はSpine用なので、兄妹の時はこちらで受ける。</summary>
[HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
internal static class DuoAnimationPatch
{
    private static void Postfix(NCreature __instance, string trigger) => DuoStages.Of(__instance)?.Play(trigger);
}

[HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
internal static class DuoDeathPatch
{
    private static void Postfix(NCreature __instance, ref float __result)
    {
        if (DuoStages.Of(__instance) is not { IsDown: false } stage) return;
        SfxCmd.PlayDeath(__instance.Entity.Player!);
        stage.Play("Dead");
        __result = Math.Max(__result, DuoStage.DeathTime);
    }
}

[HarmonyPatch(typeof(NCreature), "AnimTempRevive")]
internal static class DuoRevivePatch
{
    private static bool Prefix(NCreature __instance)
    {
        if (DuoStages.Of(__instance) is not { } stage) return true;
        stage.Play("Revive");
        return false;
    }
}
