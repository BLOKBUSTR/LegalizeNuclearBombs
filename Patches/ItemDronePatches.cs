using System.Collections.Generic;
using HarmonyLib;

// ReSharper disable InconsistentNaming
namespace LegalizeNuclearBombs.Patches;

internal static class ItemDronePatches
{
    internal static List<PhysGrabObject> nukeObjects = [];
    
    internal static void SetBatteryDrain(this ItemDrone drone, float drain)
    {
        drone.itemBattery.batteryDrainRate =
            drain > 1f && !drone.itemEquippable.isEquipped && drone.magnetActive &&
            nukeObjects.Contains(drone.magnetTargetPhysGrabObject)
                ? drone.batteryDrainRate * drain
                : drone.batteryDrainRate;
    }
}

[HarmonyPatch(typeof(ItemDroneFeather))]
internal static class ItemDroneFeatherPatch
{
    [HarmonyPostfix, HarmonyPatch(nameof(ItemDroneFeather.FixedUpdate))]
    private static void FixedUpdatePostfix(ItemDroneFeather __instance)
    {
        if (SemiFunc.IsMasterClientOrSingleplayer())
            __instance.itemDrone.SetBatteryDrain(LegalizeNuclearBombs.configFeatherDroneBatteryDrain.Value);
    }
}

// I wish ItemDroneIndestructible had FixedUpdate but eh
[HarmonyPatch(typeof(ItemDroneIndestructible))]
internal static class ItemDroneIndestructiblePatch
{
    [HarmonyPostfix, HarmonyPatch(nameof(ItemDroneIndestructible.Update))]
    private static void UpdatePatch(ItemDroneIndestructible __instance)
    {
        if (SemiFunc.IsMasterClientOrSingleplayer())
            __instance.itemDrone.SetBatteryDrain(LegalizeNuclearBombs.configIndestructibleDroneBatteryDrain.Value);
    }
}

[HarmonyPatch(typeof(ItemDroneTorque))]
internal static class ItemDroneTorquePatch
{
    [HarmonyPostfix, HarmonyPatch(nameof(ItemDroneTorque.FixedUpdate))]
    private static void FixedUpdatePatch(ItemDroneTorque __instance)
    {
        if (SemiFunc.IsMasterClientOrSingleplayer())
            __instance.itemDrone.SetBatteryDrain(LegalizeNuclearBombs.configRollDroneBatteryDrain.Value);
    }
}

[HarmonyPatch(typeof(ItemDroneZeroGravity))]
internal static class ItemDroneZeroGravityPatch
{
    [HarmonyPostfix, HarmonyPatch(nameof(ItemDroneZeroGravity.FixedUpdate))]
    private static void FixedUpdatePatch(ItemDroneZeroGravity __instance)
    {
        if (SemiFunc.IsMasterClientOrSingleplayer())
            __instance.itemDrone.SetBatteryDrain(LegalizeNuclearBombs.configZeroGravityDroneBatteryDrain.Value);
    }
}
