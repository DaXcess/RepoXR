using System;
using HarmonyLib;
using RepoXR.Assets;
using RepoXR.Input;
using RepoXR.Managers;
using RepoXR.Networking;
using RepoXR.Patches;
using RepoXR.Player.Camera;
using RepoXR.UI;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RepoXR;

[RepoXRPatch]
internal static class Entrypoint
{
    /// <summary>
    /// The default setup for VR for every scene
    /// </summary>
    internal static void SetupDefaultSceneVR(Scene scene)
    {
        // We grab all these references manually as most of the instances aren't set yet
        // Since most of them run in the "Start" lifetime function

        // Disable blocking UI
        Utils.FindSceneObject(scene, "UI/UI/Canvas")?.GetComponent<Canvas>().enabled = false;

        var canvas = Utils.FindSceneObject(scene, "UI/HUD/HUD Canvas")!.transform;
        var fade = canvas.Find("Fade");
        var video = canvas.Find("Render Texture Video");
        var loading = canvas.Find("Loading");
        var moon = canvas.Find("Moon UI");
        var splash = canvas.Find("Splash Screen");
        var result = canvas.Find("Result Screen");

        // The overlay camera is always in the same position in the hierarchy, in every scene
        var overlayCamera = canvas.parent.Find("Camera Overlay").GetComponent<Camera>();
        var mainCamera = Utils.FindSceneMainCamera(scene);

        if (mainCamera == null)
            throw new Exception("Could not find scene main camera");

        // Add tracking to camera
        mainCamera.gameObject.AddComponent<VRCameraTracker>();

        // Parent overlay to main camera
        overlayCamera.transform.SetParent(mainCamera.transform, false);
        overlayCamera.transform.localPosition = Vector3.zero;

        overlayCamera.depth = 2;
        overlayCamera.farClipPlane = 1000;
        overlayCamera.orthographic = false;
        overlayCamera.clearFlags = CameraClearFlags.Depth;
        overlayCamera.targetTexture = null;
        overlayCamera.nearClipPlane = 0.01f;
        overlayCamera.allowHDR = false;
        overlayCamera.allowMSAA = false;

        // Disable post-processing layer on UI camera (it's sort of broken)
        Object.Destroy(overlayCamera.GetComponent<PostProcessLayer>());

        // Make sure main camera renders to VR
        mainCamera.targetTexture = null;

        // Create blocking overlay (fade + static video)
        var overlayCanvas = new GameObject("VR Overlay Canvas") { layer = 5 }.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        overlayCanvas.worldCamera = overlayCamera;
        overlayCanvas.sortingOrder = 5; // Put a little higher up the order so it renders on top

        // Force move overlay canvas into new scene
        SceneManager.MoveGameObjectToScene(overlayCanvas.gameObject, scene);

        fade.SetParent(overlayCanvas.transform, false);
        video.SetParent(overlayCanvas.transform, false);

        // Replace original material since that one has some transparency issues
        video.GetComponent<RawImage>().material = AssetCollection.VideoOverlay;

        // Make sure the components on the overlay fill the entire screen
        overlayCanvas.transform.GetComponentsInChildren<RectTransform>(true).Do(rect =>
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
        });

        // Create loading canvas
        var loadingCanvas = new GameObject("VR Loading Canvas") { layer = 5 }.AddComponent<Canvas>();
        loadingCanvas.renderMode = RenderMode.WorldSpace;
        loadingCanvas.sortingOrder = 6; // Loading canvas needs to render on top of literally everything
        loadingCanvas.transform.localPosition = Vector3.zero;
        loadingCanvas.transform.localEulerAngles = Vector3.zero;
        loadingCanvas.transform.localScale = Vector3.one * 0.01f;
        loadingCanvas.transform.SetParent(mainCamera.transform.parent, false);
        loadingCanvas.gameObject.AddComponent<UI.LoadingUI>();
        loadingCanvas.GetComponent<RectTransform>().sizeDelta = new Vector2(720, 400); // For masking

        if (loadingCanvas.transform.parent == null)
            SceneManager.MoveGameObjectToScene(loadingCanvas.gameObject, scene);

        loading.SetParent(loadingCanvas.transform, false);

        // Moon UI stuff
        var moonMask = new GameObject("Moon Mask")
        {
            transform =
            {
                parent = loadingCanvas.transform,
                localScale = Vector3.one,
                localPosition = Vector3.zero,
                localRotation = Quaternion.identity
            }
        }.AddComponent<RectMask2D>().GetComponent<RectTransform>();
        moonMask.sizeDelta = new Vector2(800, 550);

        moon.SetParent(moonMask.transform, false);
        moon.localScale = Vector3.one * 0.8f;

        // Result screen stuff (Cosmetic tokens)
        var resultMask = new GameObject("Result Mask")
        {
            transform =
            {
                parent = loadingCanvas.transform,
                localScale = Vector3.one,
                localPosition = Vector3.zero,
                localRotation = Quaternion.identity
            }
        }.AddComponent<RectMask2D>().GetComponent<RectTransform>();
        resultMask.sizeDelta = new Vector2(720, 405);

        result.SetParent(resultMask.transform, false);

        splash.SetParent(loadingCanvas.transform, false);
        splash.SetAsFirstSibling(); // Prevent obscuring the loading UI

        // Create custom camera (if enabled)
        if (Plugin.Config.SpectatorCamera.Value)
            Object.Instantiate(AssetCollection.CustomCamera, mainCamera.transform.parent);

        // Create haptic feedback manager
        new GameObject("Haptic Manager").AddComponent<HapticManager>();

        // Create persistent data manager
        new GameObject("Data Manager").AddComponent<DataManager>();

        // Unity likes to disable actions for some reason
        AssetCollection.DefaultXRActions.Enable();
    }

    /// <summary>
    /// <see cref="GameDirector"/> is always present in the `Main` scene, so we use it as a base entrypoint
    /// </summary>
    [HarmonyPatch(typeof(GameDirector), nameof(GameDirector.Start))]
    [HarmonyPostfix]
    private static void OnStartup(GameDirector __instance)
    {
        VRInputSystem.Instance.ActivateInput();

        if (RunManager.instance.levelCurrent == RunManager.instance.levelMainMenu ||
            RunManager.instance.levelCurrent == RunManager.instance.levelSplashScreen)
            OnStartupMainMenu();

        // We have to do some magic for the Lobby Menu level because of ✨late join✨
    }

    /// <summary>
    /// Special custom entrypoint since we might swap levels shortly after GameDirector startup (Late join)
    /// </summary>
    [HarmonyPatch(typeof(LobbyMenuOpen), nameof(LobbyMenuOpen.Awake))]
    [HarmonyPostfix]
    private static void OnStartLobbyMenu()
    {
        if (RunManager.instance.levelCurrent == RunManager.instance.levelLobbyMenu)
            OnStartupMainMenu();
    }

    /// <summary>
    /// Use the Truck Start Room module to detect if we are in the actual game
    /// </summary>
    [HarmonyPatch(typeof(StartRoom), nameof(StartRoom.Start))]
    [HarmonyPostfix]
    private static void OnStartTruck(StartRoom __instance)
    {
        // The menu levels also have the truck so we should just ignore them
        if (__instance.name is "Start Room - Main Menu(Clone)" or "Start Room - Lobby Menu(Clone)"
            or "Start Room - Splash Screen(Clone)")
            return;

        OnStartupInGame();
    }

    [HarmonyPatch(typeof(SplashScreen), nameof(SplashScreen.Start))]
    [HarmonyPostfix]
    private static void OnStartupSplashScreen()
    {
        UI.LoadingUI.instance.ResetPosition();
    }

    private static void OnStartupMainMenu()
    {
        HUDCanvas.instance.gameObject.AddComponent<MainMenu>();
        DataManager.instance.ResetData();
    }

    private static void OnStartupInGame()
    {
        GameDirector.instance.gameObject.AddComponent<VRSession>();
    }
}

[RepoXRPatch(RepoXRPatchTarget.Universal)]
internal static class UniversalEntrypoint
{
    private static bool hasShownErrorMessage;
    
    public static void OnSceneLoad(Scene scene, LoadSceneMode mode)
    {
        if (Plugin.Flags.HasFlag(Flags.VR))
            Entrypoint.SetupDefaultSceneVR(scene);

        SetupDefaultSceneUniversal();
    }

    /// <summary>
    /// The default setup for every scene (including for non-vr players)
    /// </summary>
    private static void SetupDefaultSceneUniversal()
    {
        new GameObject("RepoXR Network System").AddComponent<NetworkSystem>();

        ShowVRFailedWarning();

#if DEBUG
        ShowEarlyAccessWarning();
#endif
    }

    private static void ShowVRFailedWarning()
    {
        if (!Plugin.Flags.HasFlag(Flags.StartupFailed) ||
            hasShownErrorMessage || RunManager.instance.levelCurrent != RunManager.instance.levelMainMenu)
            return;

        hasShownErrorMessage = true;
        MenuManager.instance.PagePopUpScheduled(Utils.Ls("POPUP.STARTUP_FAIL.HEADER"), Color.red,
            Utils.Ls("POPUP.STARTUP_FAIL.BODY"), Utils.Ls("POPUP.STARTUP_FAIL.BUTTON"), true);
    }

#if DEBUG
    private static bool earlyAccessWarningShown;

    private static void ShowEarlyAccessWarning()
    {
        if (earlyAccessWarningShown || !VRSession.InVR ||
            RunManager.instance.levelCurrent != RunManager.instance.levelMainMenu)
            return;

        earlyAccessWarningShown = true;
        MenuManager.instance.PagePopUpScheduled(Utils.Ls("POPUP.DEV_BUILD.HEADER"), Color.red,
            Utils.Ls("POPUP.DEV_BUILD.BODY"), Utils.Ls("POPUP.DEV_BUILD.BUTTON"), true);
    }
#endif
}