using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using JetBrains.Annotations;
using RepoXR.Assets;
using RepoXR.Input.Processors;
using RepoXR.Patches;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace RepoXR;

[PublicAPI]
[BepInPlugin(PLUGIN_GUID, PLUGIN_NAME, VersionInfo.VERSION)]
public class Plugin : BaseUnityPlugin
{
    public const string PLUGIN_GUID = "io.daxcess.repoxr";
    public const string PLUGIN_NAME = "RepoXR";
    public const string PLUGIN_VERSION = VersionInfo.VERSION_FULL;

    public const string SUPPORTED_GAME_VERSION = "v0.5.4";

    public new static Config Config { get; private set; } = null!;
    public static Flags Flags { get; private set; } = 0;

    public static string GameVersion => Environment.GetEnvironmentVariable("REPO_VERSION") ?? "v?";

    public static bool GameDebugBuild => !Env.Contains("--repoxr-force-release-build") && Debug.isDebugBuild;

    private void Awake()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        InputSystem.PerformDefaultPluginInitialization();

        RepoXR.Logger.source = Logger;

        Config = new Config(Info.Location, base.Config);

        // Debug symbols are automatically embedded in debug builds, so we only load them in release builds
#if RELEASE
        if (Config.ExtendedDebugging.Value)
            LoadDebugSymbols();
#endif

        Logger.LogInfo($"Starting {PLUGIN_NAME} v{PLUGIN_VERSION} ({GetCommitHash()})");

        // Allow disabling VR via config and command line
        var disableVr = Config.DisableVR.Value || Env.Contains("--disable-vr");

        if (disableVr)
            Logger.LogWarning("VR has been disabled by config or the `--disable-vr` command line flag");

        if (!PreloadRuntimeDependencies())
        {
            Logger.LogError("Disabling mod because required runtime dependencies could not be loaded!");
            return;
        }

        if (!AssetCollection.Initialize())
        {
            Logger.LogError("Disabling mod because assets could not be loaded!");
            return;
        }

        if (!disableVr && InitializeVR())
            Flags |= Flags.VR;

        HarmonyPatcher.PatchUniversal();
        HarmonyPatcher.PatchNetworkRPCs();

        Logger.LogDebug("Inserted universal patches using Harmony");

#if DEBUG
        if (Env.Contains("--repoxr-enable-experiments"))
            HarmonyPatcher.PatchClass(typeof(Experiments));
#endif

        if (Env.Contains("--repoxr-debug-eyetracking"))
            Flags |= Flags.EyeTrackingDebug;

        if (Env.TryGetValue("--repoxr-crowdin-key", out var crowdinApiKey) &&
            Env.TryGetValue("--repoxr-crowdin-lang", out var crowdinLangId))
            Crowdin.SetupLocaleOverride(crowdinLangId, crowdinApiKey);

        Native.BringGameWindowToFront();
        Config.SetupGlobalCallbacks();

        SceneManager.sceneLoaded += UniversalEntrypoint.OnSceneLoad;
    }

    public static string GetCommitHash()
    {
        try
        {
            var attribute = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>();

            return attribute?.InformationalVersion.Split('+')[1][..7] ?? "unknown";
        }
        catch
        {
            RepoXR.Logger.LogWarning("Failed to retrieve commit hash (compiled outside of git repo?).");

            return "unknown";
        }
    }

    private bool PreloadRuntimeDependencies()
    {
        try
        {
            var deps = Path.Combine(Path.GetDirectoryName(Info.Location)!, "RuntimeDeps");

            foreach (var file in Directory.GetFiles(deps, "*.dll"))
            {
                var filename = Path.GetFileName(file);

                try
                {
                    Assembly.LoadFile(file);
                }
                catch (Exception ex)
                {
                    Logger.LogWarning($"Failed to preload '{filename}': {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(
                $"Unexpected error occured while preloading runtime dependencies (incorrect folder structure?): {ex.Message}");

            return false;
        }

        return true;
    }

    private static bool InitializeVR()
    {
        RepoXR.Logger.LogInfo("Loading VR...");

        if (!OpenXR.Loader.InitializeXR())
        {
            RepoXR.Logger.LogError("Failed to start in VR Mode! Only Non-VR features are available!");
            RepoXR.Logger.LogError("Make sure your headset is turned on and connected before starting the game.");
            RepoXR.Logger.LogWarning("You may ignore the previous error if you meant to play without VR");

            Flags |= Flags.StartupFailed;

            return false;
        }

        if (OpenXR.GetActiveRuntimeName(out var name) &&
            OpenXR.GetActiveRuntimeVersion(out var major, out var minor, out var patch))
            RepoXR.Logger.LogInfo($"OpenXR runtime being used: {name} ({major}.{minor}.{patch})");
        else
            RepoXR.Logger.LogError("Could not get OpenXR runtime info?");

        HarmonyPatcher.PatchVR();

        RepoXR.Logger.LogDebug("Inserted VR patches using Harmony");

        // Change render pipeline settings if needed
        XRSettings.eyeTextureResolutionScale = Config.RenderResolution.Value / 100f;

        // Input settings
        InputSystem.settings.backgroundBehavior =
            InputSettings.BackgroundBehavior.IgnoreFocus; // Prevent VR from getting disabled when losing focus

        // Register input processors
        Vector2AxisDeadzone.Initialize();

        return true;
    }

    public static MethodInfo GetConfigGetter()
    {
        return typeof(Plugin).GetProperty(nameof(Config),
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!
            .GetGetMethod(true);
    }

#if RELEASE
    private void LoadDebugSymbols()
    {
        // This URL automatically downloads the symbols from this version's GitHub release
        const string debugSymbolsPath = $"https://repoxr.daxcess.io/api/symbols/{PLUGIN_VERSION}";

        if (!Config.ExtendedDebugging.Value)
            return;

        try
        {
            Mono.LoadSymbolsForAssembly(Assembly.GetExecutingAssembly(), debugSymbolsPath);
        }
        catch
        {
            Logger.LogWarning("Failed to load debug symbols: error information will be limited");
        }
    }
#endif
}

internal static class Env
{
    private static readonly string[] Args = Environment.GetCommandLineArgs();

    public static bool Contains(string arg) => Args.Contains(arg, StringComparer.OrdinalIgnoreCase);

    public static bool TryGetValue(string param, out string value)
    {
        var search = $"{param}=";
        value = "";

        foreach (var arg in Args)
        {
            if (!arg.StartsWith(search, StringComparison.OrdinalIgnoreCase)) continue;
            value = arg.Split('=', 2)[1];
            return true;
        }

        return false;
    }
}

[Flags]
public enum Flags
{
    VR = 1 << 0,
    StartupFailed = 1 << 1,
    EyeTrackingDebug = 1 << 2
}