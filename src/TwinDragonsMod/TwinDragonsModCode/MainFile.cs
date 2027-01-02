using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace TwinDragonsMod.TwinDragonsModCode;

[ModInitializer(nameof(Initialize))]
public static class MainFile
{
    public const string ModId = "TwinDragonsMod";
    public const string ResPath = $"res://{ModId}";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } =
        new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        new Harmony(ModId).PatchAll(Assembly.GetExecutingAssembly());
        // カードが作られる前に、調整した数値を入れる
        Editor.TuningInGame.Start();
    }
}
