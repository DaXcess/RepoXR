using HarmonyLib;
using UnityEngine.Localization.Operations;
using UnityEngine.Localization.Tables;

namespace RepoXR.Patches.UI;

[RepoXRPatch(RepoXRPatchTarget.Universal)]
internal static class LocalizationPatches
{
    /// <summary>
    /// Force Unity to always load fallback translations when dealing with RepoXR strings
    /// </summary>
    [HarmonyPatch(typeof(GetTableEntryOperation<StringTable, StringTableEntry>), nameof(GetTableEntryOperation<,>.HandleFallback))]
    [HarmonyPrefix]
    private static void EnableModFallbacks(GetTableEntryOperation<StringTable, StringTableEntry> __instance)
    {
        if (__instance.m_TableReference.TableCollectionName == nameof(RepoXR))
            __instance.m_UseFallback = true;
    }
}