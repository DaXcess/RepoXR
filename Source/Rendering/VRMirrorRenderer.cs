using System;
using System.Collections.Generic;
using RepoXR.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace RepoXR.Rendering;

public class VRMirrorRenderer : MonoBehaviour
{
    private const float ReflectionNearClip = 0.01f;
    private const float ObliqueFarClipMultiplier = 2f;
    private const float CullingNearClip = 0.05f;
    private const float CullFogMargin = 2f;
    private const float MaxCullingHalfAngle = 89.5f;
    private const int WaterLayerMask = 1 << 4;
    private const int SlotTimeoutFrames = 120;

    private static readonly int ReflectionTexId = Shader.PropertyToID("_ReflectionTex");
    private static readonly int ReflectionDepthTexId = Shader.PropertyToID("_ReflectionDepthTex");
    private static readonly int InverseViewProjectionId = Shader.PropertyToID("_ReflectionInverseViewProjection");
    private static readonly int CameraPositionId = Shader.PropertyToID("_ReflectionCameraPosition");
    private static readonly int FogColorId = Shader.PropertyToID("_MirrorFogColor");
    private static readonly int FogParamsId = Shader.PropertyToID("_MirrorFogParams");
    private static readonly int DistanceFadeId = Shader.PropertyToID("_MirrorDistanceFade");

    private readonly Plane[] frustumPlanes = new Plane[6];
    private readonly Dictionary<Camera, ViewSlot> slots = new();
    private readonly List<Camera> slotsToRemove = [];

    private MirrorReflection original;
    private Renderer mirrorRenderer;
    private Camera reflectionCamera;
    private Skybox reflectionSkybox;
    private MaterialPropertyBlock? propertyBlock;

    private RenderTexture fogRawTexture;
    private RenderTexture fogDepthTexture;
    private int fogTextureSize;
    private Material fogMaterial;

    private int layerMirrorReflection = -1;
    private int layerTopLayer = -1;
    private int layerTopLayerOnly = -1;
    private bool layersResolved;

    private void Awake()
    {
        original = GetComponent<MirrorReflection>();
        mirrorRenderer = GetComponent<Renderer>();

        if (!original)
            Destroy(this);
    }

    private void Update()
    {
        if (!original.isActiveAndEnabled)
        {
            ReleaseAll();
            return;
        }

        PruneSlots();
    }

    private void OnDisable()
    {
        ReleaseAll();
    }

    private void OnWillRenderObject()
    {
        if (MirrorReflection.insideRendering) return;

        var cam = Camera.current;
        if (!ShouldRender(cam)) return;
        if (!TryGetEyeView(cam, out var eye) || !EyeSeesMirror(eye)) return;

        var slot = GetSlot(cam);
        var fade = ComputeDistanceFade(cam);
        var skipThisFrame = ShouldSkipThisFrame(slot, cam, fade);
        EnsureEyeTex(slot, eye.index);

        var needsRender = fade < 1 && (!skipThisFrame || !slot.eyeValid[eye.index]);
        if (needsRender)
        {
            MirrorReflection.insideRendering = true;

            try
            {
                if (RenderEye(cam, eye, slot.eyeTextures[eye.index]))
                    slot.eyeValid[eye.index] = true;
            }
            catch (Exception ex)
            {
                Logger.LogWarning($"Reflection rendering failed: {ex.Message}");
            }
            finally
            {
                MirrorReflection.insideRendering = false;
            }
        }

        ApplyToRenderer(slot, eye.index, fade);
    }

    private bool RenderEye(Camera sourceCamera, EyeView eye, RenderTexture target)
    {
        EnsureReflectionCamera();
        ResolveLayers();
        original.ResolveLayers();
        ConfigureReflectionCamera(sourceCamera);

        if (original.fogEnabled)
            EnsureFogResources(target.width);

        var mirrorPosition = transform.position;
        var normal = GetSurfaceNormal();
        var surfaceDistance = Mathf.Abs(Vector3.Dot(normal, eye.position - mirrorPosition));

        var farClip = sourceCamera.farClipPlane;
        var cullDistanceMax = farClip;
        if (original.fogEnabled)
            cullDistanceMax = Mathf.Min(farClip,
                surfaceDistance + original.fogEndDistance * QualityFogDistanceScale() + CullFogMargin);

        var planeDistance = -Vector3.Dot(normal, mirrorPosition) - original.clipPlaneOffset;
        var reflection = PlaneReflectionMatrix(new Vector4(normal.x, normal.y, normal.z, planeDistance));
        var reflectedPosition = reflection.MultiplyPoint(eye.position);
        var reflectedForward = Vector3.Reflect(eye.forward, normal);
        var reflectedUp = Vector3.Reflect(eye.up, normal);

        reflectionCamera.transform.SetPositionAndRotation(reflectedPosition,
            Quaternion.LookRotation(reflectedForward, reflectedUp));
        reflectionCamera.ResetWorldToCameraMatrix();
        var worldToCamera = reflectionCamera.worldToCameraMatrix;

        var eyeFrustum = eye.projection.decomposeProjection;
        var projection = BuildMirroredFrustum(eyeFrustum, ReflectionNearClip, farClip);
        if (original.clipBehindSurface)
        {
            var clipPlane = CameraSpacePlane(worldToCamera, mirrorPosition, normal);
            clipPlane.w = Mathf.Min(clipPlane.w, -ReflectionNearClip);
            if (!ObliqueClipHasView(projection, clipPlane))
                return false;

            var extended = BuildMirroredFrustum(eyeFrustum, ReflectionNearClip, farClip * ObliqueFarClipMultiplier);
            if (!TryMakeOblique(extended, clipPlane, out projection))
                return false;
        }

        reflectionCamera.projectionMatrix = projection;

        reflectionCamera.cullingMatrix =
            BuildCullingProjection(eyeFrustum, cullDistanceMax, target.width) * worldToCamera;

        if (original.fogEnabled)
        {
            SetFogProperties(surfaceDistance);
            reflectionCamera.targetTexture = null;
            reflectionCamera.SetTargetBuffers(fogRawTexture.colorBuffer, fogDepthTexture.depthBuffer);
        }
        else
            reflectionCamera.targetTexture = target;

        var oldPixelLights = QualitySettings.pixelLightCount;
        var oldSoftParticles = QualitySettings.softParticles;
        var oldShadowDistance = QualitySettings.shadowDistance;
        var oldFog = RenderSettings.fog;
        var localVisualsShown = false;

        try
        {
            if (original.disablePixelLights || QualityPixelLightsDisabled())
                QualitySettings.pixelLightCount = 0;
            QualitySettings.softParticles = false;
            QualitySettings.shadowDistance = Mathf.Min(oldShadowDistance, cullDistanceMax);
            RenderSettings.fog = false;

            if (original.showLocalPlayer)
            {
                LocalVisualsShowStart();
                localVisualsShown = true;
            }

            reflectionCamera.Render();

            if (original.fogEnabled)
                ApplyFogPass(target);
        }
        finally
        {
            if (localVisualsShown)
                LocalVisualsShowStop();

            RenderSettings.fog = oldFog;
            QualitySettings.pixelLightCount = oldPixelLights;
            QualitySettings.softParticles = oldSoftParticles;
            QualitySettings.shadowDistance = oldShadowDistance;
        }

        return true;
    }

    private void LocalVisualsShowStart()
    {
        original.activeLocalPlayer = SemiFunc.PlayerAvatarLocal();
        original.GatherLocalVisualRenderers();

        for (var i = 0; i < original.localVisualRenderers.Length; i++)
        {
            var renderer = original.localVisualRenderers[i];
            if (!renderer) continue;

            original.localVisualModes[i] = renderer.shadowCastingMode;
            original.localVisualLayersOriginal[i] = renderer.gameObject.layer;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.gameObject.layer = original.layerMirrorReflection;
        }

        // Move claw to multiplayer arm
        VRSession.Instance.Player.StartLocalReflection();
    }

    private void LocalVisualsShowStop()
    {
        if (original.localVisualRenderers != null)
        {
            for (var i = 0; i < original.localVisualRenderers.Length; i++)
            {
                var renderer = original.localVisualRenderers[i];
                if (!renderer) continue;

                renderer.shadowCastingMode = original.localVisualModes[i];
                renderer.gameObject.layer = original.localVisualLayersOriginal[i];
            }
        }

        // Move the claw back to the local rig
        VRSession.Instance.Player.EndLocalReflection();
    }

    private void ApplyToRenderer(ViewSlot slot, int eyeIndex, float fade)
    {
        propertyBlock ??= new MaterialPropertyBlock();
        mirrorRenderer.GetPropertyBlock(propertyBlock);

        Texture tex = slot.eyeValid[eyeIndex] ? slot.eyeTextures[eyeIndex] : Texture2D.blackTexture;
        propertyBlock.SetTexture(ReflectionTexId, tex);
        propertyBlock.SetFloat(DistanceFadeId, fade);
        propertyBlock.SetColor(FogColorId, original.fogColor);

        mirrorRenderer.SetPropertyBlock(propertyBlock);
    }

    private void EnsureReflectionCamera()
    {
        if (reflectionCamera) return;

        var cameraObject =
            new GameObject($"VR Mirror Reflection cam {GetInstanceID()}", typeof(Camera), typeof(Skybox))
            {
                hideFlags = HideFlags.HideAndDontSave
            };

        reflectionCamera = cameraObject.GetComponent<Camera>();
        reflectionCamera.enabled = false;
        reflectionCamera.cameraType = CameraType.Reflection;
        reflectionCamera.stereoTargetEye = StereoTargetEyeMask.None;

        reflectionSkybox = cameraObject.GetComponent<Skybox>();
    }

    private void EnsureFogResources(int size)
    {
        if (fogTextureSize != size || !fogRawTexture || !fogDepthTexture)
        {
            ReleaseFogTextures();

            fogRawTexture = new RenderTexture(size, size, 0)
            {
                name = $"VR Mirror Reflection raw {GetInstanceID()}",
                hideFlags = HideFlags.DontSave
            };

            fogDepthTexture = new RenderTexture(size, size, 24, RenderTextureFormat.Depth)
            {
                name = $"VR Mirror Reflection depth {GetInstanceID()}",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point
            };

            fogTextureSize = size;
        }

        EnsureFogMaterial();
    }

    private void EnsureFogMaterial()
    {
        if (fogMaterial) return;

        // ReSharper disable once ShaderLabShaderReferenceNotResolved
        var shader = original.fogBlitShader ? original.fogBlitShader : Shader.Find("Hidden/Semiwork/MirrorFog");
        if (!shader) return;

        fogMaterial = new Material(shader)
        {
            hideFlags = HideFlags.HideAndDontSave
        };
    }

    private void ResolveLayers()
    {
        if (layersResolved) return;

        layerMirrorReflection = LayerMask.NameToLayer("MirrorReflection");
        layerTopLayer = LayerMask.NameToLayer("TopLayer");
        layerTopLayerOnly = LayerMask.NameToLayer("TopLayerOnly");
        layersResolved = true;
    }

    private void SetFogProperties(float surfaceDistance)
    {
        if (!fogMaterial) return;

        var gpuProjection = GL.GetGPUProjectionMatrix(reflectionCamera.projectionMatrix, true);
        var inverseViewProjection = (gpuProjection * reflectionCamera.worldToCameraMatrix).inverse;
        var scale = QualityFogDistanceScale();

        fogMaterial.SetTexture(ReflectionDepthTexId, fogDepthTexture);
        fogMaterial.SetMatrix(InverseViewProjectionId, inverseViewProjection);
        fogMaterial.SetVector(CameraPositionId, reflectionCamera.transform.position);
        fogMaterial.SetColor(FogColorId, original.fogColor);
        fogMaterial.SetVector(FogParamsId,
            new Vector4(surfaceDistance + original.fogStartDistance * scale,
                surfaceDistance + original.fogEndDistance * scale, 1, 0));
    }

    private void ApplyFogPass(RenderTexture target)
    {
        var previous = RenderTexture.active;
        if (fogMaterial)
            Graphics.Blit(fogRawTexture, target, fogMaterial);
        else
            Graphics.Blit(fogRawTexture, target);
        RenderTexture.active = previous;
    }

    private void ConfigureReflectionCamera(Camera sourceCamera)
    {
        reflectionCamera.orthographic = false;
        reflectionCamera.nearClipPlane = ReflectionNearClip;
        reflectionCamera.farClipPlane = sourceCamera.farClipPlane;

        var mask = ~WaterLayerMask & original.reflectLayers.value;
        if (layerMirrorReflection >= 0)
            mask |= 1 << layerMirrorReflection;

        if (layerTopLayer >= 0)
            mask &= ~(1 << layerTopLayer);

        if (layerTopLayerOnly >= 0)
            mask &= ~(1 << layerTopLayerOnly);

        reflectionCamera.cullingMask = mask;

        reflectionCamera.allowHDR = false;
        reflectionCamera.allowMSAA = false;
        reflectionCamera.renderingPath = RenderingPath.Forward;
        reflectionCamera.depthTextureMode = DepthTextureMode.Depth;
        reflectionCamera.useOcclusionCulling = false;

        reflectionCamera.backgroundColor = sourceCamera.backgroundColor;
        if (original.fogEnabled)
        {
            reflectionCamera.clearFlags = CameraClearFlags.Color;
            reflectionCamera.backgroundColor = original.fogColor;
        }
        else if (original.reflectSkybox)
        {
            reflectionCamera.clearFlags = CameraClearFlags.Skybox;
            var sourceSkybox = sourceCamera.GetComponent<Skybox>();
            if (sourceSkybox && sourceSkybox.material && reflectionSkybox)
                reflectionSkybox.material = sourceSkybox.material;
        }
        else
            reflectionCamera.clearFlags = sourceCamera.clearFlags;
    }

    private bool ShouldRender(Camera cam)
    {
        if (!cam) return false;
        if (cam.cameraType is CameraType.Reflection or CameraType.Preview) return false;
        if (!original || !original.isActiveAndEnabled) return false;
        if (!mirrorRenderer || !mirrorRenderer.enabled || !mirrorRenderer.sharedMaterial) return false;
        return (cam.cullingMask & (1 << gameObject.layer)) != 0;
    }

    private bool EyeSeesMirror(EyeView eye)
    {
        if (Vector3.Dot(GetSurfaceNormal(), eye.position - transform.position) <= 0)
            return false;

        GeometryUtility.CalculateFrustumPlanes(eye.projection * eye.view, frustumPlanes);
        return GeometryUtility.TestPlanesAABB(frustumPlanes, mirrorRenderer.bounds);
    }

    private Vector3 GetSurfaceNormal()
    {
        switch (original.surfaceNormal)
        {
            case MirrorReflection.NormalAxis.Up: return transform.up;
            case MirrorReflection.NormalAxis.Down: return -transform.up;
            case MirrorReflection.NormalAxis.Forward: return transform.forward;
            case MirrorReflection.NormalAxis.Back: return -transform.forward;
            case MirrorReflection.NormalAxis.Right: return transform.right;
            default: return -transform.right;
        }
    }

    private ViewSlot GetSlot(Camera cam)
    {
        if (!slots.TryGetValue(cam, out var slot))
        {
            slot = new ViewSlot();
            slots.Add(cam, slot);
        }

        slot.lastUsedFrame = Time.frameCount;
        return slot;
    }

    private bool ShouldSkipThisFrame(ViewSlot slot, Camera cam, float fade)
    {
        var frame = Time.frameCount;
        if (slot.decisionFrame == frame)
            return slot.skipThisFrame;
        slot.decisionFrame = frame;

        bool skip;
        if (fade >= 1 || original.renderEveryNthFrame > 1 && !HeadMoved(slot, cam) &&
            frame < slot.lastRenderFrame + original.renderEveryNthFrame)
            skip = true;
        else
        {
            skip = false;
            slot.lastRenderFrame = frame;
            slot.lastPosition = cam.transform.position;
            slot.lastRotation = cam.transform.rotation;
        }

        slot.skipThisFrame = skip;
        return skip;
    }

    private float ComputeDistanceFade(Camera cam)
    {
        if (original.renderDistanceMax <= 0 || !QualityDistanceCulling())
            return 0;

        var fadeStart = original.renderDistanceMax * 0.7f;
        var fadeEnd = original.renderDistanceMax * 0.9f;
        var distance = Vector3.Distance(cam.transform.position, transform.position);

        return Mathf.InverseLerp(fadeStart, fadeEnd, distance);
    }

    private int WantedTextureSize()
    {
        return Mathf.Max(16,
            Mathf.RoundToInt(original.textureSize * original.resolutionScale * QualityResolutionScale()));
    }

    private void EnsureEyeTex(ViewSlot slot, int eyeIndex)
    {
        var size = WantedTextureSize();
        var fog = original.fogEnabled;

        if (slot.textureSize != size || slot.textureForFog != fog)
        {
            ReleaseSlotTextures(slot);
            slot.textureSize = size;
            slot.textureForFog = fog;
        }

        var tex = slot.eyeTextures[eyeIndex];
        if (!tex)
        {
            tex = new RenderTexture(size, size, fog ? 0 : 24)
            {
                name = $"VR Mirror Reflection {GetInstanceID()} eye:{eyeIndex}",
                hideFlags = HideFlags.DontSave
            };

            slot.eyeTextures[eyeIndex] = tex;
            slot.eyeValid[eyeIndex] = false;
        } else if (!tex.IsCreated())
            slot.eyeValid[eyeIndex] = false;
    }

    private void ReleaseSlotTextures(ViewSlot slot)
    {
        for (var i = 0; i < slot.eyeTextures.Length; i++)
        {
            if (slot.eyeTextures[i])
                Destroy(slot.eyeTextures[i]);

            slot.eyeTextures[i] = null!;
            slot.eyeValid[i] = false;
        }
    }

    private void ReleaseFogTextures()
    {
        if (fogRawTexture)
            Destroy(fogRawTexture);
        if (fogDepthTexture)
            Destroy(fogDepthTexture);

        fogRawTexture = null!;
        fogDepthTexture = null!;
        fogTextureSize = 0;
    }

    private void PruneSlots()
    {
        var frame = Time.frameCount;
        slotsToRemove.Clear();

        foreach (var (cam, slot) in slots)
        {
            if (cam == null || frame - slot.lastUsedFrame > SlotTimeoutFrames)
                slotsToRemove.Add(cam!);
        }

        foreach (var cam in slotsToRemove)
        {
            ReleaseSlotTextures(slots[cam]);
            slots.Remove(cam);
        }
    }

    private Vector4 CameraSpacePlane(Matrix4x4 worldToCamera, Vector3 position, Vector3 normal)
    {
        var offsetPosition = position + normal * original.clipPlaneOffset;
        var cameraPosition = worldToCamera.MultiplyPoint(offsetPosition);
        var cameraNormal = worldToCamera.MultiplyVector(normal).normalized;
        return new Vector4(cameraNormal.x, cameraNormal.y, cameraNormal.z, -Vector3.Dot(cameraPosition, cameraNormal));
    }

    private Matrix4x4 BuildCullingProjection(FrustumPlanes eyeFrustum, float far, int textureSize)
    {
        var tanHalfX = Mathf.Max(Mathf.Abs(eyeFrustum.left), Mathf.Abs(eyeFrustum.right)) / eyeFrustum.zNear;
        var tanHalfY = Mathf.Max(Mathf.Abs(eyeFrustum.bottom), Mathf.Abs(eyeFrustum.top)) / eyeFrustum.zNear;

        var boost = original.cullingFovBoost * 0.5f * Mathf.Deg2Rad;
        const float maxHalf = MaxCullingHalfAngle * Mathf.Deg2Rad;
        tanHalfX = Mathf.Tan(Mathf.Min(Mathf.Atan(tanHalfX) + boost, maxHalf));
        tanHalfY = Mathf.Tan(Mathf.Min(Mathf.Atan(tanHalfY) + boost, maxHalf));

        var padding = 1 - 2 / textureSize;
        tanHalfX /= padding;
        tanHalfY /= padding;

        var x = tanHalfX * CullingNearClip;
        var y = tanHalfY * CullingNearClip;
        return Matrix4x4.Frustum(-x, x, -y, y, CullingNearClip, far);
    }

    private void ReleaseAll()
    {
        foreach (var slot in slots.Values)
            ReleaseSlotTextures(slot);
        slots.Clear();

        ReleaseFogTextures();

        if (fogMaterial)
        {
            Destroy(fogMaterial);
            fogMaterial = null!;
        }

        if (reflectionCamera)
        {
            Destroy(reflectionCamera.gameObject);
            reflectionCamera = null!;
            reflectionSkybox = null!;
        }
    }

    private static bool HeadMoved(ViewSlot slot, Camera cam)
    {
        return (cam.transform.position - slot.lastPosition).sqrMagnitude > 1e-06 ||
               Quaternion.Angle(cam.transform.rotation, slot.lastRotation) > 0.01f;
    }

    private static bool TryGetEyeView(Camera cam, out EyeView eye)
    {
        eye = default;

        if (cam.stereoEnabled)
        {
            var activeEye = cam.stereoActiveEye;
            if (activeEye == Camera.MonoOrStereoscopicEye.Mono)
            {
                Logger.LogWarning("Stereo camera reported Mono eye");
                return false;
            }

            var stereoEye = activeEye == Camera.MonoOrStereoscopicEye.Left
                ? Camera.StereoscopicEye.Left
                : Camera.StereoscopicEye.Right;

            eye.index = (int)stereoEye;
            eye.view = cam.GetStereoViewMatrix(stereoEye);
            eye.projection = cam.GetStereoProjectionMatrix(stereoEye);
        }
        else if (cam.orthographic)
        {
            return false;
        }
        else
        {
            eye.index = 0;
            eye.view = cam.worldToCameraMatrix;
            eye.projection = cam.projectionMatrix;
        }

        var eyeToWorld = eye.view.inverse;
        eye.position = eyeToWorld.GetColumn(3);
        eye.up = ((Vector3)eyeToWorld.GetColumn(1)).normalized;
        eye.forward = -((Vector3)eyeToWorld.GetColumn(2)).normalized;

        return true;
    }

    private static Matrix4x4 PlaneReflectionMatrix(Vector4 plane)
    {
        var n = new Vector3(plane.x, plane.y, plane.z);
        var d = plane.w;
        var matrix = Matrix4x4.identity;
        matrix.SetColumn(0, new Vector4(1 - 2 * n.x * n.x, -2 * n.x * n.y, -2 * n.x * n.z, 0));
        matrix.SetColumn(1, new Vector4(-2 * n.x * n.y, 1 - 2 * n.y * n.y, -2 * n.y * n.z, 0));
        matrix.SetColumn(2, new Vector4(-2 * n.x * n.z, -2 * n.y * n.z, 1 - 2 * n.z * n.z, 0));
        matrix.SetColumn(3, new Vector4(-2 * d * n.x, -2 * d * n.y, -2 * d * n.z, 1));
        return matrix;
    }

    private static Matrix4x4 BuildMirroredFrustum(FrustumPlanes eyeFrustum, float near, float far)
    {
        var scale = near / eyeFrustum.zNear;
        var left = eyeFrustum.left * scale;
        var right = eyeFrustum.right * scale;
        var bottom = eyeFrustum.bottom * scale;
        var top = eyeFrustum.top * scale;

        var mirroredLeft = -right;
        var mirroredRight = -left;

        return Matrix4x4.Frustum(mirroredLeft, mirroredRight, bottom, top, near, far);
    }

    private static bool ObliqueClipHasView(Matrix4x4 projection, Vector4 clipPlane)
    {
        var farCorner = projection.inverse * new Vector4(Mathf.Sign(clipPlane.x), Mathf.Sign(clipPlane.y), 1, 1);
        return Vector4.Dot(clipPlane, farCorner) > 0;
    }

    private static bool TryMakeOblique(Matrix4x4 projection, Vector4 clipPlane, out Matrix4x4 result)
    {
        result = projection;
        var q = projection.inverse * new Vector4(Mathf.Sign(clipPlane.x), Mathf.Sign(clipPlane.y), 1, 1);
        var dot = Vector4.Dot(clipPlane, q);
        if (dot <= 0) return false;

        var c = clipPlane * (2 / dot);
        result.m20 = c.x - projection.m30;
        result.m21 = c.y - projection.m31;
        result.m22 = c.z - projection.m32;
        result.m23 = c.w - projection.m33;

        return true;
    }

    private static float QualityFogDistanceScale() => GraphicsManager.instance?.mirrorFogDistanceScale ?? 1;
    private static bool QualityPixelLightsDisabled() => GraphicsManager.instance?.mirrorPixelLightsDisabled ?? false;
    private static bool QualityDistanceCulling() => GraphicsManager.instance?.mirrorDistanceCulling ?? false;
    private static float QualityResolutionScale() => GraphicsManager.instance?.mirrorResolutionScale ?? 1;

    private struct EyeView
    {
        public int index;
        public Matrix4x4 view;
        public Matrix4x4 projection;
        public Vector3 position;
        public Vector3 forward;
        public Vector3 up;
    }

    private class ViewSlot
    {
        public readonly RenderTexture[] eyeTextures = new RenderTexture[2];
        public readonly bool[] eyeValid = new bool[2];
        public int textureSize;
        public bool textureForFog;

        public int decisionFrame = -1;
        public bool skipThisFrame;
        public int lastRenderFrame = -1000;
        public Vector3 lastPosition;
        public Quaternion lastRotation = Quaternion.identity;

        public int lastUsedFrame;
    }
}