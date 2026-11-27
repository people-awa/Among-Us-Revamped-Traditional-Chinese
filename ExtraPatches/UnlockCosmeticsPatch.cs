using AmongUs.Data;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using UnityEngine;

namespace AmongUsRevamped;

[HarmonyPatch]
internal static class UnlockCosmeticsPatch
{
    private const string Tag = "UnlockCosmetics";

    [HarmonyPatch(typeof(HatManager), nameof(HatManager.GetUnlockedHats))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool GetUnlockedHatsPrefix(ref Il2CppReferenceArray<HatData> __result)
    {
        if (!Main.UnlockAllCosmetics.Value) return true;
        try
        {
            var manager = DestroyableSingleton<HatManager>.Instance;
            if (manager == null || manager.allHats == null) return true;
            __result = manager.allHats;
            return false;
        }
        catch (Exception e) { Logger.Exception(e, Tag); return true; }
    }

    [HarmonyPatch(typeof(HatManager), nameof(HatManager.GetUnlockedVisors))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool GetUnlockedVisorsPrefix(ref Il2CppReferenceArray<VisorData> __result)
    {
        if (!Main.UnlockAllCosmetics.Value) return true;
        try
        {
            var manager = DestroyableSingleton<HatManager>.Instance;
            if (manager == null || manager.allVisors == null) return true;
            __result = manager.allVisors;
            return false;
        }
        catch (Exception e) { Logger.Exception(e, Tag); return true; }
    }

    [HarmonyPatch(typeof(HatManager), nameof(HatManager.GetUnlockedSkins))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool GetUnlockedSkinsPrefix(ref Il2CppReferenceArray<SkinData> __result)
    {
        if (!Main.UnlockAllCosmetics.Value) return true;
        try
        {
            var manager = DestroyableSingleton<HatManager>.Instance;
            if (manager == null || manager.allSkins == null) return true;
            __result = manager.allSkins;
            return false;
        }
        catch (Exception e) { Logger.Exception(e, Tag); return true; }
    }

    [HarmonyPatch(typeof(HatManager), nameof(HatManager.GetUnlockedPets))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool GetUnlockedPetsPrefix(ref Il2CppReferenceArray<PetData> __result)
    {
        if (!Main.UnlockAllCosmetics.Value) return true;
        try
        {
            var manager = DestroyableSingleton<HatManager>.Instance;
            if (manager == null || manager.allPets == null) return true;
            __result = manager.allPets;
            return false;
        }
        catch (Exception e) { Logger.Exception(e, Tag); return true; }
    }

    [HarmonyPatch(typeof(HatManager), nameof(HatManager.GetUnlockedNamePlates))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool GetUnlockedNamePlatesPrefix(ref Il2CppReferenceArray<NamePlateData> __result)
    {
        if (!Main.UnlockAllCosmetics.Value) return true;
        try
        {
            var manager = DestroyableSingleton<HatManager>.Instance;
            if (manager == null || manager.allNamePlates == null) return true;
            __result = manager.allNamePlates;
            return false;
        }
        catch (Exception e) { Logger.Exception(e, Tag); return true; }
    }
}