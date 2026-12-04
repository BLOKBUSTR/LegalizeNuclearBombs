using HarmonyLib;

namespace LegalizeNuclearBombs.Patches;

[HarmonyPatch(typeof(RoundDirector))]
internal static class RoundDirectorPatch
{
    [HarmonyPostfix, HarmonyPatch(nameof(RoundDirector.Start))]
    private static void StartPostfix()
    {
        ItemDronePatches.nukeObjects = [];
    }
}
