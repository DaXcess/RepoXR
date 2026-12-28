using HarmonyLib;

namespace RepoXR.Patches.UI;

[RepoXRPatch]
internal static class MenuManagerPatches
{
    /// <summary>
    /// Disable gamepad and keyboard UI navigation in menus
    /// </summary>
    [HarmonyPatch(typeof(MenuManager), nameof(MenuManager.StateOpen))]
    [HarmonyPrefix]
    private static bool DisableUINavigation() => false;
}