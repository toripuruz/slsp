using System.Reflection;
using MegaCrit.Sts2.Core.Modding;
using TestTheSpire;

namespace TwinDragonsMod.GameTests;

[ModInitializer(nameof(Init))]
public static class Entry
{
    public static void Init() => CombatTestBootstrap.Initialize(
        Assembly.GetExecutingAssembly(), new CombatTestOptions { LogPrefix = "TwinDragons.Tests" });
}
