using HarmonyLib;
using RepoXR.Assets;
using RepoXR.Managers;
using RepoXR.UI.Menu;
using UnityEngine;

namespace RepoXR.Patches.UI;

[RepoXRPatch(RepoXRPatchTarget.Universal)]
internal static class MenuPatches
{
    /// <summary>
    /// Register custom menus when the menu managers boots up
    /// </summary>
    [HarmonyPatch(typeof(MenuManager), nameof(MenuManager.Awake))]
    [HarmonyPrefix]
    private static void OnMenuManagerStart(MenuManager __instance)
    {
        if (MenuManager.instance)
            return;
        
        MenuHelper.RegisterCustomMenus(__instance);
    }
    
    /// <summary>
    /// Insert VR settings into the settings menu
    /// </summary>
    [HarmonyPatch(typeof(MenuPageSettings), nameof(MenuPageSettings.Start))]
    [HarmonyPostfix]
    private static void AddVRSettingsPatch(MenuPageSettings __instance)
    {
        // On PC, only add the VR settings menu on the main menu
        if (!SemiFunc.MenuLevel() && !VRSession.InVR)
            return;
        
        var vrButton = Object.Instantiate(AssetCollection.VRSettingsButton, __instance.transform)
            .GetComponent<MenuButton>();

        // Brute forcing element positions
        vrButton.rectTransform.anchoredPosition = new Vector2(126, 76);
        vrButton.originalButtonPosition = vrButton.transform.localPosition;
        vrButton.button.onClick.AddListener(() =>
        {
            __instance.ButtonEventBack();
            MenuHelper.PageOpenOnTop(MenuHelper.RepoXRMenuPage.VRSettings);
        });

        // Move back button a bit down
        var backButton = __instance.transform.Find("Menu Button - Back").GetComponent<MenuButton>();
        backButton.rectTransform.anchoredPosition = new Vector2(126, 25);
        backButton.originalButtonPosition = backButton.transform.localPosition;
    }
}