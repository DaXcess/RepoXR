using System;
using BepInEx.Configuration;
using RepoXR.Assets;
using RepoXR.Managers;
using RepoXR.Player.Camera;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR;
using Object = UnityEngine.Object;

namespace RepoXR;

public class Config(string assemblyPath, ConfigFile file)
{
    public string AssemblyPath { get; } = assemblyPath;
    public ConfigFile File { get; } = file;

    // General configuration

    [ConfigDescriptor(nameKey: "ENABLE_VR", trueKey: "DISABLE", falseKey: "ENABLE")]
    public ConfigEntry<bool> DisableVR { get; } = file.Create("General", nameof(DisableVR), false,
        "Disables the main functionality of this mod, can be used if you want to play without VR while keeping the mod installed.");

    [ConfigDescriptor(nameKey: "EXTENDED_DEBUGGING", trueKey: "ON", falseKey: "OFF")]
    public ConfigEntry<bool> ExtendedDebugging { get; } = file.Create("General", nameof(ExtendedDebugging), false,
        "Enables verbose debug logging during OpenXR initialization and loads symbols during startup");

    [ConfigDescriptor(nameKey: "VR_PRESENCE", trueKey: "HIDDEN", falseKey: "SHOWN")]
    public ConfigEntry<bool> DisableVRPresence { get; } = file.Create("General", nameof(DisableVRPresence), false,
        "Disable the addition of VR status to Discord and Steam presence.");

    // Gameplay configuration

    [ConfigDescriptor(nameKey: "REDUCED_MOTION", trueKey: "ON", falseKey: "OFF")]
    public ConfigEntry<bool> ReducedMotion { get; } = file.Create("Gameplay", nameof(ReducedMotion), false,
        "When enabled, lowers the severity of force-look events (like the ceiling eye), which can be helpful for people with motion sickness");

    [ConfigDescriptor(nameKey: "ROOMSCALE_CROUCH", trueKey: "ON", falseKey: "OFF")]
    public ConfigEntry<bool> RoomscaleCrouch { get; } = file.Create("Gameplay", nameof(RoomscaleCrouch), true,
        "When enabled, allows for the player to physically crouch to also crouch in-game");

    [ConfigDescriptor(nameKey: "DOMINANT_HAND", trueKey: "LEFT", falseKey: "RIGHT")]
    public ConfigEntry<bool> LeftHandDominant { get; } = file.Create("Gameplay", nameof(LeftHandDominant), false,
        "Whether to use the left or right hand as dominant hand (the hand used to pick up items)");

    [ConfigDescriptor(nameKey: "ARMS", trueKey: "DETACHED", falseKey: "ATTACHED")]
    public ConfigEntry<bool> DetachedArms { get; } = file.Create("Gameplay", nameof(DetachedArms), false,
        "Whether your arms are attached to your body, or if they are separate");

    [ConfigDescriptor(nameKey: "HAPTIC_FEEDBACK")]
    public ConfigEntry<HapticFeedbackOption> HapticFeedback { get; } =
        file.Create("Gameplay", nameof(HapticFeedback), HapticFeedbackOption.All,
            new ConfigDescription(
                "Controls how much haptic feedback you will experience while playing with the VR mod.",
                new AcceptableValueEnum<HapticFeedbackOption>()));

    [ConfigDescriptor(nameKey: "HAPTIC_STRENGTH", percentage: true, pointerSize: 0.01f, stepSize: 0.05f)]
    public ConfigEntry<float> HapticStrength { get; } = file.Create("Gameplay", nameof(HapticStrength), 1f,
        new ConfigDescription("Controls how strong the haptic feedback should be.",
            new AcceptableValueRange<float>(0.0f, 1.0f)));

    [ConfigDescriptor(nameKey: "EYE_TRACKING", trueKey: "ENABLED", falseKey: "DISABLED")]
    public ConfigEntry<bool> EnableEyeTracking { get; } = file.Create("Gameplay", nameof(EnableEyeTracking), true,
        "If supported by the headset, use eye tracking to move your characters pupils for other players and for checking line of sight with enemies.");

    // Interface configuration

    [ConfigDescriptor(nameKey: "HUD_HEIGHT", pointerSize: 0.01f, stepSize: 0.05f)]
    public ConfigEntry<float> HUDPlaneOffset { get; } = file.Create("Interface", nameof(HUDPlaneOffset), -0.45f,
        new ConfigDescription("The default height offset for the HUD", new AcceptableValueRange<float>(-1f, 0.5f)));

    [ConfigDescriptor(nameKey: "HUD_SECONDARY_HEIGHT", pointerSize: 0.01f, stepSize: 0.05f)]
    public ConfigEntry<float> HUDGazePlaneOffset { get; } = file.Create("Interface", nameof(HUDGazePlaneOffset), -0.25f,
        new ConfigDescription("The height offset for the HUD when looking at it",
            new AcceptableValueRange<float>(-1f, 0.5f)));

    [ConfigDescriptor(nameKey: "CANVAS_DISTANCE", pointerSize: 0.05f, stepSize: 0.25f)]
    public ConfigEntry<float> SmoothCanvasDistance { get; } = file.Create("Interface", nameof(SmoothCanvasDistance), 1.5f,
        new ConfigDescription("The distance that the smooth canvas should be away from the main camera",
            new AcceptableValueRange<float>(1.25f, 3)));

    // Input configuration

    [ConfigDescriptor(nameKey: "TURN_PROVIDER", enumDisableBar: true)]
    public ConfigEntry<TurnProviderOption> TurnProvider { get; } = file.Create("Input", nameof(TurnProvider),
        TurnProviderOption.Smooth,
        new ConfigDescription("Specify which turning provider your player uses, if any.",
            new AcceptableValueEnum<TurnProviderOption>()));

    [ConfigDescriptor(nameKey: "SMOOTH_TURN_SPEED", stepSize: 0.05f, pointerSize: 0.01f, suffix: "x")]
    public ConfigEntry<float> SmoothTurnSpeed { get; } = file.Create("Input", nameof(SmoothTurnSpeed),
        1f,
        new ConfigDescription(
            "A multiplier that is added to the smooth turning speed. Requires turn provider to be set to smooth.",
            new AcceptableValueRange<float>(0.25f, 5)));

    [ConfigDescriptor(nameKey: "SMOOTH_TURN_MODE", trueKey: "NORMALIZED", falseKey: "ANALOG")]
    public ConfigEntry<bool> NormalizeSmoothTurn { get; } = file.Create("Input", nameof(NormalizeSmoothTurn), false,
        "When enabled, any smooth rotation will always be applied at full speed, regardless of how far the stick has been pushed.");

    [ConfigDescriptor(nameKey: "SNAP_TURN_DEGREES", stepSize: 5, suffix: "°")]
    public ConfigEntry<float> SnapTurnDegrees { get; } = file.Create("Input", nameof(SnapTurnDegrees), 45f,
        new ConfigDescription(
            "The amount of rotation that is applied when performing a snap turn. Requires turn provider to be set to snap.",
            new AcceptableValueRange<float>(10, 180)));

    [ConfigDescriptor(nameKey: "MOVEMENT_MODE", trueKey: "NORMALIZED", falseKey: "ANALOG")]
    public ConfigEntry<bool> NormalizeMovement { get; } = file.Create("Input", nameof(NormalizeMovement), false,
        "When enabled, any direction you move in will always be at full speed, even when the stick is only pushed slightly.");

    [ConfigDescriptor(nameKey: "VEHICLE_DIRECTION", trueKey: "HEAD", falseKey: "HAND")]
    public ConfigEntry<bool> VehicleHeadForward { get; } = file.Create("Input", nameof(VehicleHeadForward), false,
        "When enabled, will make the scooters go forward based on head rotation instead of hand rotation.");

    [ConfigDescriptor(nameKey: "ROTATION_SENSITIVITY", stepSize: 5)]
    public ConfigEntry<int> RotationSensitivity { get; } = file.Create("Input", nameof(RotationSensitivity), 50,
        new ConfigDescription("The sensitivity modifier applied when rotating held items.",
            new AcceptableValueRange<int>(0, 100)));

    // Rendering configuration

    [ConfigDescriptor(nameKey: "RENDER_RESOLUTION", stepSize: 5f, suffix: "%")]
    public ConfigEntry<int> RenderResolution { get; } = file.Create("Rendering", nameof(RenderResolution), 100,
        new ConfigDescription(
            "This setting configures the resolution scale of the game, lower values are more performant, but will make the game look worse.",
            new AcceptableValueRange<int>(5, 200)));

    [ConfigDescriptor(nameKey: "SIMPLIFIED_GRAPHICS", trueKey: "ON", falseKey: "OFF")]
    public ConfigEntry<bool> SimplifiedGraphics { get; } =
        file.Create("Rendering", nameof(SimplifiedGraphics), false,
            "Disables some of the post-processing effects to improve performance");

    [ConfigDescriptor(nameKey: "VIGNETTE", trueKey: "ON", falseKey: "OFF")]
    public ConfigEntry<bool> Vignette { get; } = file.Create("Rendering", nameof(Vignette), true,
        "Enables the vignette shader used in certain scenarios and levels in the game.");

    [ConfigDescriptor(nameKey: "SPECTATOR_CAMERA", trueKey: "ON", falseKey: "OFF")]
    public ConfigEntry<bool> SpectatorCamera { get; } =
        file.Create("Rendering", nameof(SpectatorCamera), false,
            "Adds a second camera mounted on top of the VR camera that will render separately from the VR camera to the display. This requires extra GPU power!");

    [ConfigDescriptor(nameKey: "CAMERA_FRAMERATE", stepSize: 15, pointerSize: 5)]
    public ConfigEntry<float> CustomCameraFramerate { get; } = file.Create("Rendering", nameof(CustomCameraFramerate),
        144f,
        new ConfigDescription(
            "The maximum frequency that the custom camera can render at. The custom camera framerate is limited to the VR headset's refresh rate, so setting this higher won't have any effect.",
            new AcceptableValueRange<float>(15, 144)));

    [ConfigDescriptor(nameKey: "CAMERA_FOV", stepSize: 5)]
    public ConfigEntry<float> CustomCameraFOV { get; } = file.Create("Rendering", nameof(CustomCameraFOV), 75f,
        new ConfigDescription("The field of view that the custom camera should have.",
            new AcceptableValueRange<float>(45, 120)));

    [ConfigDescriptor(nameKey: "CAMERA_SMOOTHING", percentage: true, stepSize: 0.1f, pointerSize: 0.05f)]
    public ConfigEntry<float> CustomCameraSmoothing { get; } = file.Create("Rendering", nameof(CustomCameraSmoothing),
        0.5f,
        new ConfigDescription("The amount of smoothing that is applied to the custom camera.",
            new AcceptableValueRange<float>(0, 1)));

    public ConfigEntry<bool> SinglePassRendering { get; } = file.Create("Rendering", nameof(SinglePassRendering), false,
        "Whether to render this game in Single Pass mode, which is more optimized but may not be supported by other mods or shaders. Do not enable unless you know what you're doing!");

    // Internal configuration

    public ConfigEntry<string> ControllerBindingsOverride { get; } = file.Create("Internal",
        nameof(ControllerBindingsOverride), "", "FOR INTERNAL USE ONLY, DO NOT EDIT");

    public ConfigEntry<string> ControllerBindingsOverrideLeft { get; } = file.Create("Internal",
        nameof(ControllerBindingsOverrideLeft), "", "FOR INTERNAL USE ONLY, DO NOT EDIT");

    public ConfigEntry<string> InputToggleBindings { get; } = file.Create("Internal", nameof(InputToggleBindings), "",
        "FOR INTERNAL USE ONLY, DO NOT EDIT");

    public ConfigEntry<string> OpenXRRuntimeFile { get; } = file.Create("Internal", nameof(OpenXRRuntimeFile), "",
        "FOR INTERNAL USE ONLY, DO NOT EDIT");

    /// <summary>
    /// Create persistent callbacks that persist for the entire duration of the application
    /// </summary>
    public void SetupGlobalCallbacks()
    {
        RenderResolution.SettingChanged += (_, _) =>
        {
            XRSettings.eyeTextureResolutionScale = RenderResolution.Value / 100f;
        };

        SpectatorCamera.SettingChanged += (_, _) =>
        {
            if (!VRSession.InVR)
                return;

            if (SpectatorCamera.Value)
                Object.Instantiate(AssetCollection.CustomCamera, Camera.main!.transform.parent);
            else
                Object.Destroy(VRCustomCamera.instance.gameObject);
        };

        DisableVRPresence.SettingChanged += (_, _) =>
        {
            if (!VRSession.InVR)
                return;

            if (RunManager.instance is {} runManager)
                runManager.UpdateSteamRichPresence();
        };

        SinglePassRendering.SettingChanged += (_, _) =>
        {
            OpenXRSettings.Instance.renderMode = SinglePassRendering.Value
                ?  OpenXRSettings.RenderMode.SinglePassInstanced
                : OpenXRSettings.RenderMode.MultiPass;
        };

        SimplifiedGraphics.SettingChanged += (_, _) =>
        {
            if (VRSession.Instance is not { } instance)
                return;

            instance.UpdateTopCameraPostProcess();
        };
    }

    public enum HapticFeedbackOption
    {
        [LocaleKey("OFF")]
        Off,

        [LocaleKey("REDUCED")]
        Reduced,

        [LocaleKey("ALL")]
        All
    }

    public enum TurnProviderOption
    {
        [LocaleKey("SNAP")]
        Snap,

        [LocaleKey("SMOOTH")]
        Smooth,

        [LocaleKey("DISABLED")]
        Disabled
    }
}

internal class AcceptableValueEnum<T>() : AcceptableValueBase(typeof(T))
    where T: Enum
{
    private readonly string[] names = Enum.GetNames(typeof(T));

    public override object Clamp(object value) => value;
    public override bool IsValid(object value) => true;
    public override string ToDescriptionString() => $"# Acceptable values: {string.Join(", ", names)}";
}

[AttributeUsage(AttributeTargets.Property)]
public class ConfigDescriptorAttribute(
    string? customName = null,
    string? nameKey = null,
    bool percentage = false,
    float stepSize = 1.0f,
    float pointerSize = 1.0f,
    string suffix = "",
    string trueText = "On",
    string falseText = "Off",
    string? trueKey = null,
    string? falseKey = null,
    bool enumDisableBar = false) : Attribute
{
    public string? CustomName => customName;
    public string? NameKey => nameKey;
    public bool Percentage => percentage;
    public float StepSize => stepSize;
    public float PointerSize => pointerSize;
    public string Suffix => suffix;
    public string TrueText => trueText;
    public string FalseText => falseText;
    public string? TrueKey => trueKey;
    public string? FalseKey => falseKey;
    public bool EnumDisableBar => enumDisableBar;
}

[AttributeUsage(AttributeTargets.Field)]
internal class LocaleKeyAttribute(string key) : Attribute
{
    public string Key => key;
}

internal static class ConfigExtensions
{
    extension(ConfigFile file)
    {
        internal ConfigEntry<T> Create<T>(string section, string key, T defaultValue,
            string description)
        {
            return file.Bind(section, key, defaultValue,
                new ConfigDescription(description, null, "HideFromREPOConfig"));
        }

        internal ConfigEntry<T> Create<T>(string section, string key, T defaultValue,
            ConfigDescription description)
        {
            return file.Bind(section, key, defaultValue,
                new ConfigDescription(description.Description, description.AcceptableValues,
                    ["HideFromREPOConfig", ..description.Tags]));
        }
    }
}