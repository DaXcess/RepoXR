using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RepoXR.Assets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static HarmonyLib.AccessTools;

namespace RepoXR.Patches.UI;

[RepoXRPatch]
internal static class SplashScreenPatches
{
    private static RectTransform logoTransform;
    
    /// <summary>
    /// Shameless self promo
    /// </summary>
    [HarmonyPatch(typeof(SplashScreenUI), nameof(SplashScreenUI.Awake))]
    [HarmonyPostfix]
    private static void AddRepoXRLogoPatch(SplashScreenUI __instance)
    {
        var logoObject = new GameObject("RepoXR Logo")
        {
            transform =
            {
                parent = __instance.semiworkTransform.parent,
                localPosition = Vector3.zero,
                localRotation = Quaternion.identity,
                localScale = Vector3.one * 0.8f
            }
        };
        
        logoObject.AddComponent<Image>().sprite = AssetCollection.Logo;
        logoObject.SetActive(false);
        
        logoTransform = logoObject.GetComponent<RectTransform>();
        logoTransform.sizeDelta = new Vector2(530, 155) * 0.4f;

        __instance.gameObject.AddComponent<SplashScreenSkipMonitor>();
    }

    [HarmonyPatch(typeof(SplashScreen), nameof(SplashScreen.SemiworkAnimation))]
    [HarmonyPostfix]
    private static void LogoAnimationPatch(SplashScreen __instance)
    {
        logoTransform.localPosition = SplashScreenUI.instance.semiworkTransform.localPosition + Vector3.down * 80;
    }
    
    /// <summary>
    /// Make sure to darken the rest of the scene while the splash screen is showing
    /// </summary>
    [HarmonyPatch(typeof(SplashScreen), nameof(SplashScreen.Update))]
    [HarmonyPostfix]
    private static void SetFadeOverlayPatch(SplashScreen __instance)
    {
        logoTransform.gameObject.SetActive(SplashScreenUI.instance.semiworkTransform.gameObject.activeSelf);
        
        FadeOverlay.Instance.Image.color = new Color(0, 0, 0, 1);
    }

    /// <summary>
    /// Prevent some buttons from skipping the splash screen
    /// </summary>
    [HarmonyPatch(typeof(SplashScreen), nameof(SplashScreen.SkipLogic))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> SplashScreenSkipButtonsPatch(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Call,
                    PropertyGetter(typeof(UnityEngine.Input), nameof(UnityEngine.Input.anyKeyDown))))
            .SetOperandAndAdvance(((Delegate)AnyButtonPressed).Method)
            .InstructionEnumeration();

        static bool AnyButtonPressed() => SplashScreenSkipMonitor.instance.triggered;
    }

    private class SplashScreenSkipMonitor : MonoBehaviour
    {
        public static SplashScreenSkipMonitor instance;

        public bool triggered;

        private void Awake()
        {
            instance = this;
        }

        private void OnEnable()
        {
            InputSystem.onActionChange += OnActionChange;
        }

        private void OnDisable()
        {
            InputSystem.onActionChange -= OnActionChange;
        }

        private void OnActionChange(object arg, InputActionChange type)
        {
            if (type != InputActionChange.ActionPerformed)
                return;

            if (arg is not InputAction action)
                return;

            // Only accept VR actions
            if (action.actionMap?.name is not "VR Actions")
                return;

            // Disable certain specific actions
            if (action.name is "Turn" or "Rotation" or "Push" or "Pull" or "Scroll" or "Movement")
                return;

            triggered = true;
        }
    }
}