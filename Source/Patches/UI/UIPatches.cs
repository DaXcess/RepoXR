using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RepoXR.Input;
using RepoXR.Player.Camera;
using RepoXR.UI;
using UnityEngine;
using UnityEngine.UI;

using static HarmonyLib.AccessTools;

namespace RepoXR.Patches.UI;

[RepoXRPatch]
internal static class UIPatches
{
    /// <summary>
    /// Disable menu cursor
    /// </summary>
    [HarmonyPatch(typeof(MenuCursor), nameof(MenuCursor.Update))]
    [HarmonyPrefix]
    private static bool MenuCursorVRPatch(MenuCursor __instance)
    {
        __instance.gameObject.SetActive(false);

        return false;
    }

    /// <summary>
    /// Disable the menu page intro animation
    /// </summary>
    [HarmonyPatch(typeof(MenuPageMain), nameof(MenuPageMain.Start))]
    [HarmonyPostfix]
    private static void DisableMainMenuAnimation(MenuPageMain __instance)
    {
        __instance.doIntroAnimation = true;
        __instance.transform.localPosition = Vector3.zero;
        __instance.waitTimer = 4f;
        __instance.introDone = true;
    }

    /// <summary>
    /// Disable UI detection code if the <see cref="XRRayInteractorManager"/> is not yet present
    /// </summary>
    [HarmonyPatch(typeof(SemiFunc), nameof(SemiFunc.UIMouseHover))]
    [HarmonyPrefix]
    private static bool DisableHoverOnEarly()
    {
        return XRRayInteractorManager.Instance is not null;
    }

    /// <summary>
    /// Block other UI hover logic if we're checking two different canvasses
    /// </summary>
    [HarmonyPatch(typeof(SemiFunc), nameof(SemiFunc.UIMouseHover))]
    [HarmonyPrefix]
    private static bool UIPointerHoverOtherCanvasPatch(RectTransform rectTransform, ref bool __result)
    {
        if (XRRayInteractorManager.Instance is not { } manager)
            return true;

        if (manager.ActiveInteractor.TryGetCurrentUIRaycastResult(out var result) &&
            result.gameObject.GetComponentInParent<Canvas>() ==
            rectTransform.GetComponentInParent<Canvas>()) return true;

        __result = false;
        return false;
    }

    /// <summary>
    /// Detect UI hits using VR pointers instead of mouse cursor
    /// </summary>
    [HarmonyPatch(typeof(SemiFunc), nameof(SemiFunc.UIMouseHover))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> UIPointerHoverPatch(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            // Get coords using VR interactor
            .MatchForward(false,
                new CodeMatch(OpCodes.Call, Method(typeof(SemiFunc), nameof(SemiFunc.UIMousePosToUIPos))))
            .SetOperandAndAdvance(PropertyGetter(typeof(XRRayInteractorManager),
                nameof(XRRayInteractorManager.Instance)))
            .InsertAndAdvance(
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Callvirt,
                    Method(typeof(XRRayInteractorManager), nameof(XRRayInteractorManager.GetUIHitPosition)))
            )
            // Fix scrollbox masking
            .MatchForward(false,
                new CodeMatch(OpCodes.Callvirt, PropertyGetter(typeof(Transform), nameof(Transform.position))))
            .SetOperandAndAdvance(PropertyGetter(typeof(Transform), nameof(Transform.localPosition)))
            // Fix scrollrect masking
            .MatchForward(false,
                new CodeMatch(OpCodes.Call,
                    Method(typeof(RectTransformUtility), nameof(RectTransformUtility.RectangleContainsScreenPoint),
                        [typeof(RectTransform), typeof(Vector2), typeof(Camera)])))
            .SetOperandAndAdvance(((Delegate)RectangleContainsCanvasPoint).Method)
            // Replace lossy scale multiplication
            .MatchForward(false,
                new CodeMatch(OpCodes.Call,
                    Method(typeof(SemiFunc), nameof(SemiFunc.UIGetRectTransformPositionOnScreen))))
            .Advance(1)
            .RemoveInstructions(51)
            .InsertAndAdvance(
                new CodeInstruction(OpCodes.Ldarg_1), // rectTransform
                new CodeInstruction(OpCodes.Ldarg_3), // xPadding
                new CodeInstruction(OpCodes.Ldarg_S, (byte)4), // yPadding
                new CodeInstruction(OpCodes.Ldloca_S, (byte)3), // xMin
                new CodeInstruction(OpCodes.Ldloca_S, (byte)4), // xMax
                new CodeInstruction(OpCodes.Ldloca_S, (byte)5), // yMin
                new CodeInstruction(OpCodes.Ldloca_S, (byte)6), // yMax
                new CodeInstruction(OpCodes.Call, ((Delegate)CalculateBounds).Method)
            )
            .InstructionEnumeration();

        static void CalculateBounds(Vector2 vector, RectTransform rectTransform, float xPadding, float yPadding, out float xMin,
            out float xMax, out float yMin, out float yMax)
        {
            var canvas = rectTransform.GetComponentInParent<Canvas>().transform;
            var scale = new Vector2(rectTransform.lossyScale.x / canvas.lossyScale.x,
                rectTransform.lossyScale.y / canvas.lossyScale.y);

            xMin = vector.x - xPadding;
            xMax = vector.x + rectTransform.rect.width * scale.x + xPadding;
            yMin = vector.y - yPadding;
            yMax = vector.y + rectTransform.rect.height * scale.y + yPadding;
        }

        static bool RectangleContainsCanvasPoint(RectTransform viewport, Vector2 localPos, Camera _unused)
        {
            var canvasTransform = viewport.GetComponentInParent<Canvas>().transform;
            var worldPoint = canvasTransform.TransformPoint(new Vector3(localPos.x, localPos.y, 0));
            var viewportLocal = viewport.InverseTransformPoint(worldPoint);

            return viewport.rect.Contains(new Vector2(viewportLocal.x, viewportLocal.y));
        }
    }

    /// <summary>
    /// Properly set the mouse hold position
    /// </summary>
    [HarmonyPatch(typeof(MenuManager), nameof(MenuManager.Update))]
    [HarmonyPrefix]
    private static void UpdateMouseHoldPosition(MenuManager __instance)
    {
        var manager = XRRayInteractorManager.Instance;
        if (manager is null)
            return;

        if (manager.GetTriggerButton())
        {
            if (__instance.mouseHoldPosition == Vector2.zero)
                __instance.mouseHoldPosition = manager.GetUIHitPosition(manager.GetUIHitRectTransform());
        }
        else
        {
            __instance.mouseHoldPosition = Vector2.zero;
        }
    }

    /// <summary>
    /// Detect UI hits using VR pointers instead of mouse cursor
    /// </summary>
    [HarmonyPatch(typeof(SemiFunc), nameof(SemiFunc.UIMouseGetLocalPositionWithinRectTransform), typeof(RectTransform),
        typeof(Vector2))]
    [HarmonyPrefix]
    private static bool UIMouseGetLocalPositionWithinRectTransformPatch(RectTransform rectTransform,
        ref Vector2 __result)
    {
        if (XRRayInteractorManager.Instance is not { } manager)
            return true;

        var pointer = manager.GetUIHitPosition(rectTransform);
        var rect = SemiFunc.UIGetRectTransformPositionOnScreen(rectTransform, false);
        var pivotOff = new Vector2(
            rectTransform.rect.width * rectTransform.pivot.x, rectTransform.rect.height * rectTransform.pivot.y);

        __result = new Vector2(pointer.x - rect.x, pointer.y - rect.y) + pivotOff;

        return false;
    }

    /// <summary>
    /// Calculate component position on canvasses in local space since screen space canvasses are disabled
    /// </summary>
    [HarmonyPatch(typeof(SemiFunc), nameof(SemiFunc.UIGetRectTransformPositionOnScreen))]
    [HarmonyPostfix]
    private static void UIGetRectTransformPositionOnCanvas(RectTransform rectTransform, ref Vector2 __result)
    {
        var canvas = rectTransform.GetComponentInParent<MenuPage>().transform;
        var local = canvas.InverseTransformPoint(rectTransform.position);

        local -= new Vector3(rectTransform.rect.width * rectTransform.pivot.x,
            rectTransform.rect.height * rectTransform.pivot.y, 0);

        __result = local;
    }

    /// <summary>
    /// Reset rotation on opened pages so it matches canvas rotation
    /// </summary>
    [HarmonyPatch(typeof(MenuManager), nameof(MenuManager.PageOpen))]
    [HarmonyPostfix]
    private static void OnPageOpen(MenuPage __result)
    {
        __result.transform.localEulerAngles = Vector3.zero;
    }

    /// <summary>
    /// Fix the button hover outline position
    /// </summary>
    [HarmonyPatch(typeof(MenuSelectionBoxTop), nameof(MenuSelectionBoxTop.Update))]
    [HarmonyPostfix]
    private static void FixButtonOverlayPosition(MenuSelectionBoxTop __instance)
    {
        if (!MenuManager.instance.activeSelectionBox)
            return;

        var currentScale = __instance.GetComponentInParent<Canvas>().transform.localScale;
        var targetScale = MenuManager.instance.activeSelectionBox.GetComponentInParent<Canvas>().transform.localScale;
        var scaleFactor = new Vector3(
            currentScale.x != 0f ? targetScale.x / currentScale.x : 0f,
            currentScale.y != 0f ? targetScale.y / currentScale.y : 0f,
            currentScale.z != 0f ? targetScale.z / currentScale.z : 0f
        );

        __instance.rectTransform.position = MenuManager.instance.activeSelectionBox.rectTransform.position;
        __instance.rectTransform.rotation = MenuManager.instance.activeSelectionBox.rectTransform.rotation;
        __instance.rectTransform.parent.localScale = scaleFactor;
    }

    /// <summary>
    /// Handle VR inputs for scroll boxes
    /// </summary>
    [HarmonyPatch(typeof(MenuScrollBox), nameof(MenuScrollBox.Update))]
    [HarmonyPostfix]
    private static void HandleVRScrollLogic(MenuScrollBox __instance)
    {
        var manager = XRRayInteractorManager.Instance;

        if (!__instance.scrollBar.activeSelf || !__instance.scrollBoxActive || manager == null)
            return;

        if (manager.GetTriggerButton() && SemiFunc.UIMouseHover(__instance.parentPage, __instance.scrollBarBackground,
                __instance.menuSelectableElement.menuID))
        {
            var pos = SemiFunc.UIMouseGetLocalPositionWithinRectTransform(__instance.scrollBarBackground).y;

            if (pos < __instance.scrollHandle.sizeDelta.y / 2)
                pos = __instance.scrollHandle.sizeDelta.y / 2;

            if (pos > __instance.scrollBarBackground.rect.height - __instance.scrollHandle.sizeDelta.y / 2)
                pos = __instance.scrollBarBackground.rect.height - __instance.scrollHandle.sizeDelta.y / 2;

            __instance.scrollHandleTargetPosition = pos;
        }

        if (manager.GetUIScrollY() != 0 && SemiFunc.NoTextInputsActive())
        {
            __instance.scrollHandleTargetPosition += manager.GetUIScrollY() * 20 / (__instance.scrollHeight * 0.01f);

            if (__instance.scrollHandleTargetPosition < __instance.scrollHandle.sizeDelta.y / 2f)
                __instance.scrollHandleTargetPosition = __instance.scrollHandle.sizeDelta.y / 2f;
            if (__instance.scrollHandleTargetPosition >
                __instance.scrollBarBackground.rect.height - __instance.scrollHandle.sizeDelta.y / 2f)
                __instance.scrollHandleTargetPosition = __instance.scrollBarBackground.rect.height -
                                                        __instance.scrollHandle.sizeDelta.y / 2f;
        }
    }

    /// <summary>
    /// Disable scrolling using the built-in keybinds (Movement and Scroll), in favor of XR UI Scroll
    /// </summary>
    [HarmonyPatch(typeof(MenuScrollBox), nameof(MenuScrollBox.Update))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ScrollDisableInputs(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false, new CodeMatch(OpCodes.Call, Method(typeof(SemiFunc), nameof(SemiFunc.InputMovementY))))
            .Set(OpCodes.Ldc_R4, 0.0f)
            .MatchForward(false, new CodeMatch(OpCodes.Call, Method(typeof(SemiFunc), nameof(SemiFunc.InputScrollY))))
            .Set(OpCodes.Ldc_R4, 0.0f)
            .InstructionEnumeration();
    }

    /// <summary>
    /// Detect when the controls settings page is opened
    /// </summary>
    [HarmonyPatch(typeof(MenuPageSettingsControls), nameof(MenuPageSettingsControls.Start))]
    [HarmonyPostfix]
    private static void OnControlsPageOpened(MenuPageSettingsControls __instance)
    {
        // For some reason the language page also contains the MenuPageSettingsControls script. CTRL+C CTRL+V moment?
        if (__instance.menuPage.name != "Menu Page Settings Controls(Clone)")
            return;

        __instance.gameObject.AddComponent<RebindManager>();
    }

    /// <summary>
    /// Prevent the vanilla controls page from running its wire setup code
    /// </summary>
    [HarmonyPatch(typeof(MenuPageSettingsControls), nameof(MenuPageSettingsControls.Start))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> DisableControlsPageWireSetup(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Stfld,
                    Field(typeof(MenuPageSettingsControls), nameof(MenuPageSettingsControls.menuPage))))
            .Advance(1)
            .RemoveInstructions(5)
            .InstructionEnumeration();
    }

    /// <summary>
    /// Also hide the custom camera tumble UI (if used)
    /// </summary>
    [HarmonyPatch(typeof(SemiFunc), nameof(SemiFunc.UIHideTumble))]
    [HarmonyPostfix]
    private static void HideCustomCameraTumble()
    {
        CustomTumbleUI.instance?.Hide();
    }

    /// <summary>
    /// Also forward tumble disable override to the custom tumble UI (if used)
    /// </summary>
    [HarmonyPatch(typeof(PlayerTumble), nameof(PlayerTumble.OverrideTumbleUIDisable))]
    [HarmonyPostfix]
    private static void OverrideCustomTumbleUI(PlayerTumble __instance, float _time)
    {
        if (__instance.playerAvatar.isLocal)
            CustomTumbleUI.instance?.HideOverride(_time);
    }

    /// <summary>
    /// Fix rotation issue with loading graphics
    /// </summary>
    [HarmonyPatch(typeof(MenuLoadingGraphics), nameof(MenuLoadingGraphics.Update))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> MenuGraphicsRotationFix(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Callvirt, PropertySetter(typeof(Transform), nameof(Transform.eulerAngles))))
            .SetOperandAndAdvance(PropertySetter(typeof(Transform), nameof(Transform.localEulerAngles)))
            .InstructionEnumeration();
    }

    /// <summary>
    /// Fixes region element positioning since in VR the UI is scaled down
    /// </summary>
    [HarmonyPatch(typeof(MenuPageRegions), nameof(MenuPageRegions.GetRegions), MethodType.Enumerator)]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> FixRegionUIPositioning(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false, new CodeMatch(OpCodes.Ldc_R4, 32f))
            .SetOperandAndAdvance(1f)
            .InstructionEnumeration();
    }

    /// <summary>
    /// Disable the raycast target on the raw image of the menu selection box
    /// </summary>
    [HarmonyPatch(typeof(MenuSelectionBoxTop), nameof(MenuSelectionBoxTop.Start))]
    [HarmonyPostfix]
    private static void DisableRaycastSelectionBox(MenuSelectionBoxTop __instance)
    {
        __instance.GetComponentInChildren<RawImage>().raycastTarget = false;
    }

    /// <summary>
    /// Prevent OnDestroy from running and erroring whenever certain references aren't set up yet
    /// </summary>
    [HarmonyPatch(typeof(MenuKeybind), nameof(MenuKeybind.OnDestroy))]
    [HarmonyPrefix]
    private static bool KeybindSuppressError(MenuKeybind __instance)
    {
        return __instance.menuBigButton != null;
    }

    /// <summary>
    /// Remove horizontal button padding as in VR we are much more precise due to the lack of a fisheye lens effect
    /// </summary>
    [HarmonyPatch(typeof(MenuButton), nameof(MenuButton.RegisterHover))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> RemoveButtonPadding(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false, new CodeMatch(OpCodes.Ldc_I4_S, (sbyte)10))
            .SetOperandAndAdvance(0)
            .InstructionEnumeration();
    }
}