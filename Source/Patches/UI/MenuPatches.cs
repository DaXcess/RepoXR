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

        var gamepadButton = __instance.transform.Find("Menu Button - Gamepad").GetComponent<MenuButton>();
        var languageButton = __instance.transform.Find("Menu Button - Language").GetComponent<MenuButton>();
        var backButton = __instance.transform.Find("Menu Button - Back").GetComponent<MenuButton>();
        var vrButton = Object.Instantiate(AssetCollection.VRSettingsButton, __instance.transform)
            .GetComponent<MenuButton>();

        // Hide gamepad button in VR
        if (VRSession.InVR)
        {
            gamepadButton.gameObject.SetActive(false);

            vrButton.rectTransform.anchoredPosition = languageButton.rectTransform.anchoredPosition;
            languageButton.rectTransform.anchoredPosition = gamepadButton.rectTransform.anchoredPosition;
            languageButton.originalButtonPosition = gamepadButton.originalButtonPosition;
        }
        else
        {
            vrButton.rectTransform.anchoredPosition = new Vector2(126, 51);
            backButton.rectTransform.anchoredPosition = new Vector2(126, 20);
        }

        vrButton.originalButtonPosition = vrButton.transform.localPosition;
        backButton.originalButtonPosition = backButton.transform.localPosition;

        vrButton.button.onClick.AddListener(() =>
        {
            __instance.ButtonEventBack();
            MenuHelper.PageOpenOnTop(MenuHelper.RepoXRMenuPage.VRSettings);
        });
    }
}