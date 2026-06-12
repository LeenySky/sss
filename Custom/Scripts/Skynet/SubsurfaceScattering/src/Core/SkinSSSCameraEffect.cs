using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using UnityEngine.XR;

public class SkinSSSCameraEffect : MonoBehaviour
{
    private const CameraEvent PreImageEffectCaptureEvent = CameraEvent.BeforeImageEffects;
    private const int MaxInternalRenderTextureDimension = 8192;
    private const long MaxInternalRenderTexturePixels = 8192L * 4096L;
    private const int MaxStereoInternalRenderTextureDimension = 16384;
    private const long MaxStereoInternalRenderTexturePixels = 16384L * 8192L;
    private const int DepthMaskAnisoLevel = 16;
    // SSS blur radius is texel-relative, so it shrinks visually as render resolution
    // grows. We compensate by scaling the per-pass texel multiplier by
    // pow(currentHeight / ReferenceResolutionHeight, ResolutionScaleExponent).
    // Linear (exponent 1.0) compensates exact texel size but still feels weak at 4K+
    // because higher pixel density makes each tap cover less screen area; a mild
    // super-linear curve restores perceived strength at high resolutions while keeping
    // 1440p (the reference) at 1.0.
    private const float ReferenceResolutionHeight = 1440f;
    private const float ResolutionScaleExponent = 1.25f;
    private const int XBlurPass = 0;
    private const int YBlurPass = 1;
    private const int XBlurNoMaskPass = 12;
    private const int YBlurNoMaskPass = 13;
    private const int OpaqueCopyPass = 10;
    private const int OpaqueCopySkinStencilPass = 14;
    private const int RejectBlackForegroundStencilPass = 15;
    private const int SceneDepthDebugPass = 16;
    private const int SkinDepthDebugPass = 17;
    private const int SubdivisionDepthPass = 0;
    private const int SubdivisionColorPass = 1;

    private Camera targetCamera;
    private CommandBuffer sssBuffer;
    private CommandBuffer preAlphaCaptureBuffer;
    private CommandBuffer subdivisionWireframeBuffer;
    private SkinSSS ownerPlugin;
    private string currentDebugView = "Composite";
    private Material imageEffectMaterial;
    private RenderTexture preAlphaSceneRT;

    // Aux camera for skin-only depth capture
    private Camera auxCamera;
    private RenderTexture skinDepthRT;
    private RenderTexture skinMaskRT;
    private RenderTexture wireframeRT;
    private RenderTexture stereoSkinDepthEyeRT;
    private RenderTexture stereoSkinMaskEyeRT;
    private RenderTexture stereoWireframeEyeRT;
    private RenderTexture imageEffectPingRT;
    private RenderTexture imageEffectPongRT;
    private RenderTexture imageEffectOrigRT;
    private RenderTexture imageEffectSceneDepthRT;
    private RenderTexture imageEffectRawOcclusionRT;
    private RenderTexture imageEffectExpandedOcclusionRT;
    private RenderTexture imageEffectCombinedOcclusionRT;
    private int appliedSharedKernelVersion = -1;
    private int appliedSharedKernelMaterialId;
    private int appliedImageEffectKernelVersion = -1;
    private int appliedImageEffectKernelMaterialId;
    private int lastClampWarningRequestedWidth;
    private int lastClampWarningRequestedHeight;
    private int lastClampWarningSafeWidth;
    private int lastClampWarningSafeHeight;
    private List<MaterialPropertyBlock> subdivisionWireframePropertyBlocks = new List<MaterialPropertyBlock>(4);
    private List<MaterialPropertyBlock> subdivisionWireframeDrawPropertyBlocks = new List<MaterialPropertyBlock>(16);
    private List<int> subdivisionWireframeDrawVertexCounts = new List<int>(16);

    private static readonly int KernelID               = Shader.PropertyToID("_Kernel");
    private static readonly int SSSScaleID             = Shader.PropertyToID("_SSSScale");
    private static readonly int SSSBlendID             = Shader.PropertyToID("_SSSBlend");
    private static readonly int SampleCountID          = Shader.PropertyToID("_SampleCount");
    private static readonly int JitterStrengthID       = Shader.PropertyToID("_JitterStrength");
    private static readonly int BilateralStrengthID    = Shader.PropertyToID("_BilateralStrength");
    private static readonly int AtrousStepScaleID      = Shader.PropertyToID("_AtrousStepScale");
    private static readonly int DistanceToProjID       = Shader.PropertyToID("_DistanceToProjectionWindow");
    private static readonly int SkinDepthThresholdID   = Shader.PropertyToID("_SkinDepthThreshold");
    private static readonly int SSSResolutionScaleID   = Shader.PropertyToID("_SSSResolutionScale");
    private static readonly int BlackForegroundThresholdID = Shader.PropertyToID("_BlackForegroundThreshold");
    private static readonly int DisableMasksID         = Shader.PropertyToID("_DisableSSSMasks");
    private static readonly int SkinDepthTexID         = Shader.PropertyToID("_SkinDepthTex");
    private static readonly int SkinDepthTexValidID    = Shader.PropertyToID("_SkinDepthTexValid");
    private static readonly int SceneDepthSkinSlopeScaleID = Shader.PropertyToID("_SSSSceneDepthSkinSlopeScale");
    private static readonly int SceneDepthSkinFloorID  = Shader.PropertyToID("_SSSSceneDepthSkinFloor");
    private static readonly int SceneDepthSkinRelativeID = Shader.PropertyToID("_SSSSceneDepthSkinRelative");
    private static readonly int OriginalSceneID        = Shader.PropertyToID("_SSSOriginalScene");
    private static readonly int DepthOcclusionThreshID = Shader.PropertyToID("_DepthOcclusionThreshold");
    private static readonly int RefinedMaskExpandID    = Shader.PropertyToID("_RefinedMaskExpand");
    private static readonly int OcclusionMaskID        = Shader.PropertyToID("_SSSOcclusionMask");
    private static readonly int UseOcclusionMaskID     = Shader.PropertyToID("_UseSSSOcclusionMask");
    private static readonly int PaintMaskTexID         = Shader.PropertyToID("_SSSPaintMask");
    private static readonly int UsePaintMaskID         = Shader.PropertyToID("_UseSSSPaintMask");
    private static readonly int UseBaseOcclusionID     = Shader.PropertyToID("_UseSSSBaseOcclusion");
    private static readonly int SceneDepthTexID        = Shader.PropertyToID("_SSSSceneDepth");
    private static readonly int UseSceneDepthTexID     = Shader.PropertyToID("_UseSSSSceneDepth");
    private static readonly int ExpandedOcclusionTexID = Shader.PropertyToID("_SSSOcclusionExpanded");
    private static readonly int PreAlphaSceneID        = Shader.PropertyToID("_SSSPreAlphaScene");
    private static readonly int UsePreAlphaGuideID     = Shader.PropertyToID("_UseSSSPreAlphaGuide");
    private static readonly int CompositeSceneID       = Shader.PropertyToID("_SSSCompositeScene");
    private static readonly int SkinDepthTexSizeID     = Shader.PropertyToID("_SkinDepthTex_TexelSize");
    private static readonly int WireframeTexID         = Shader.PropertyToID("_SSSWireframeTex");

    public void SetOwner(SkinSSS owner)
    {
        if (ownerPlugin != owner)
        {
            appliedSharedKernelVersion = -1;
            appliedSharedKernelMaterialId = 0;
            appliedImageEffectKernelVersion = -1;
            appliedImageEffectKernelMaterialId = 0;
        }

        ownerPlugin = owner;
        if (owner != null)
            currentDebugView = owner.GetDebugView();
    }

    public void SetDebugView(string view)
    {
        currentDebugView = view;
    }

    Camera GetCachedCamera()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();

        return targetCamera;
    }

    void OnEnable()
    {
        targetCamera = GetCachedCamera();
        if (targetCamera == null) { enabled = false; return; }

        UpdateRenderPath();
        EnsureAuxCamera();
    }

    void OnDisable()
    {
        CleanupCommandBuffer();
        CleanupPreAlphaCapture();
        CleanupSubdivisionWireframeBuffer();
        CleanupImageEffectMaterial();
        CleanupImageEffectRenderTextures();
        CleanupAuxCamera();
        CleanupSkinDepthRT();
        CleanupSkinMaskRT();
        CleanupWireframeRT();
        CleanupStereoSkinDepthEyeRT();
        CleanupStereoSkinMaskEyeRT();
        CleanupStereoWireframeEyeRT();
    }

    void OnDestroy()
    {
        CleanupCommandBuffer();
        CleanupPreAlphaCapture();
        CleanupSubdivisionWireframeBuffer();
        CleanupImageEffectMaterial();
        CleanupImageEffectRenderTextures();
        CleanupAuxCamera();
        CleanupSkinDepthRT();
        CleanupSkinMaskRT();
        CleanupWireframeRT();
        CleanupStereoSkinDepthEyeRT();
        CleanupStereoSkinMaskEyeRT();
        CleanupStereoWireframeEyeRT();
    }

    void CleanupCommandBuffer()
    {
        if (targetCamera != null && sssBuffer != null)
            targetCamera.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha, sssBuffer);
        if (sssBuffer != null)
        {
            sssBuffer.Release();
            sssBuffer.Dispose();
            sssBuffer = null;
        }
    }

    void CleanupPreAlphaCapture()
    {
        if (targetCamera != null && preAlphaCaptureBuffer != null)
            targetCamera.RemoveCommandBuffer(PreImageEffectCaptureEvent, preAlphaCaptureBuffer);

        if (preAlphaCaptureBuffer != null)
        {
            preAlphaCaptureBuffer.Release();
            preAlphaCaptureBuffer.Dispose();
            preAlphaCaptureBuffer = null;
        }

        if (preAlphaSceneRT != null)
        {
            preAlphaSceneRT.Release();
            Destroy(preAlphaSceneRT);
            preAlphaSceneRT = null;
        }
    }

    void CleanupSubdivisionWireframeBuffer()
    {
        if (subdivisionWireframeBuffer != null)
        {
            subdivisionWireframeBuffer.Release();
            subdivisionWireframeBuffer.Dispose();
            subdivisionWireframeBuffer = null;
        }

        if (subdivisionWireframePropertyBlocks != null)
            subdivisionWireframePropertyBlocks.Clear();
        if (subdivisionWireframeDrawPropertyBlocks != null)
            subdivisionWireframeDrawPropertyBlocks.Clear();
        if (subdivisionWireframeDrawVertexCounts != null)
            subdivisionWireframeDrawVertexCounts.Clear();
    }

    void CleanupImageEffectMaterial()
    {
        if (imageEffectMaterial != null)
        {
            Destroy(imageEffectMaterial);
            imageEffectMaterial = null;
        }

        appliedImageEffectKernelVersion = -1;
        appliedImageEffectKernelMaterialId = 0;
    }

    void CleanupReusableRenderTexture(ref RenderTexture rt)
    {
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
            rt = null;
        }
    }

    void CleanupImageEffectRenderTextures()
    {
        CleanupReusableRenderTexture(ref imageEffectPingRT);
        CleanupReusableRenderTexture(ref imageEffectPongRT);
        CleanupReusableRenderTexture(ref imageEffectOrigRT);
        CleanupReusableRenderTexture(ref imageEffectSceneDepthRT);
        CleanupReusableRenderTexture(ref imageEffectRawOcclusionRT);
        CleanupReusableRenderTexture(ref imageEffectExpandedOcclusionRT);
        CleanupReusableRenderTexture(ref imageEffectCombinedOcclusionRT);
    }

    void EnsureReusableRenderTexture(ref RenderTexture rt, int width, int height, int depth, RenderTextureFormat format, FilterMode filterMode, int anisoLevel = 1)
    {
        long heapBefore = ownerPlugin != null ? ownerPlugin.GetHeapDebugBytes() : 0L;
        try
        {
            if (rt != null && rt.width == width && rt.height == height && rt.format == format)
            {
                rt.filterMode = filterMode;
                rt.anisoLevel = anisoLevel;
                rt.wrapMode = TextureWrapMode.Clamp;
                if (!rt.IsCreated())
                    rt.Create();
                return;
            }

            CleanupReusableRenderTexture(ref rt);
            rt = new RenderTexture(width, height, depth, format);
            rt.filterMode = filterMode;
            rt.anisoLevel = anisoLevel;
            rt.wrapMode = TextureWrapMode.Clamp;
            rt.Create();
        }
        finally
        {
            if (ownerPlugin != null)
                ownerPlugin.RecordHeapEnsureRTAlloc(heapBefore);
        }
    }

    Material GetImageEffectMaterial()
    {
        if (ownerPlugin == null)
            return null;

        Material sharedBlurMaterial = ownerPlugin.GetBlurMaterial();
        if (sharedBlurMaterial == null || sharedBlurMaterial.shader == null)
            return null;

        if (imageEffectMaterial == null || imageEffectMaterial.shader != sharedBlurMaterial.shader)
        {
            CleanupImageEffectMaterial();
            imageEffectMaterial = new Material(sharedBlurMaterial.shader);
        }

        return imageEffectMaterial;
    }

    void ApplySharedKernelArrayIfNeeded(Material blurMaterial)
    {
        ApplyKernelArrayIfNeeded(blurMaterial, false);
    }

    void ApplyImageEffectKernelArrayIfNeeded(Material blurMaterial)
    {
        ApplyKernelArrayIfNeeded(blurMaterial, true);
    }

    void ApplyKernelArrayIfNeeded(Material blurMaterial, bool imageEffectPath)
    {
        if (ownerPlugin == null || blurMaterial == null)
            return;

        Vector4[] kernelArray = ownerPlugin.GetKernelArray();
        if (kernelArray == null)
            return;

        int kernelVersion = ownerPlugin.GetKernelVersion();
        int materialId = blurMaterial.GetInstanceID();

        if (imageEffectPath)
        {
            if (appliedImageEffectKernelMaterialId != materialId)
            {
                appliedImageEffectKernelMaterialId = materialId;
                appliedImageEffectKernelVersion = -1;
            }

            if (appliedImageEffectKernelVersion == kernelVersion)
                return;

            blurMaterial.SetVectorArray(KernelID, kernelArray);
            appliedImageEffectKernelVersion = kernelVersion;
            return;
        }

        if (appliedSharedKernelMaterialId != materialId)
        {
            appliedSharedKernelMaterialId = materialId;
            appliedSharedKernelVersion = -1;
        }

        if (appliedSharedKernelVersion == kernelVersion)
            return;

        blurMaterial.SetVectorArray(KernelID, kernelArray);
        appliedSharedKernelVersion = kernelVersion;
    }

    void EnsureCommandBuffer()
    {
        if (targetCamera == null || sssBuffer != null)
            return;

        sssBuffer = new CommandBuffer();
        sssBuffer.name = "SkinSSSBlur";
        targetCamera.AddCommandBuffer(CameraEvent.BeforeForwardAlpha, sssBuffer);
    }

    void EnsureSubdivisionWireframeBuffer()
    {
        if (subdivisionWireframeBuffer != null)
            return;

        subdivisionWireframeBuffer = new CommandBuffer();
        subdivisionWireframeBuffer.name = "SkinSSSSubdivisionWireframe";
    }

    MaterialPropertyBlock GetSubdivisionWireframePropertyBlock(int index)
    {
        while (subdivisionWireframePropertyBlocks.Count <= index)
            subdivisionWireframePropertyBlocks.Add(new MaterialPropertyBlock());

        return subdivisionWireframePropertyBlocks[index];
    }

    bool UsesWireframeTextureDebugView()
    {
        return currentDebugView == "Wireframe" || currentDebugView == "Subdivision";
    }

    bool UsesSkinDepthTextureDebugView()
    {
        return currentDebugView == "Skin Depth";
    }

    bool UsesImageEffectPath()
    {
        return targetCamera != null && !targetCamera.stereoEnabled && targetCamera.targetTexture != null;
    }

    void UpdateRenderPath()
    {
        if (targetCamera == null)
            return;

        targetCamera.depthTextureMode |= DepthTextureMode.Depth;

        if (UsesImageEffectPath())
        {
            CleanupCommandBuffer();
            EnsurePreAlphaCapture();
        }
        else
        {
            CleanupPreAlphaCapture();
            EnsureCommandBuffer();
        }
    }

    RenderTextureFormat ResolveTargetTextureColorFormat()
    {
        RenderTexture targetTexture = targetCamera != null ? targetCamera.targetTexture : null;
        if (targetTexture == null)
            return targetCamera != null && targetCamera.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.ARGB32;

        RenderTextureFormat format = targetTexture.format;
        return format == RenderTextureFormat.Depth
            ? (targetCamera != null && targetCamera.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.ARGB32)
            : format;
    }

    void EnsurePreAlphaCapture()
    {
        long heapBefore = ownerPlugin != null ? ownerPlugin.GetHeapDebugBytes() : 0L;
        try
        {
            if (!UsesImageEffectPath() || targetCamera == null)
                return;

            int width = Mathf.Max(1, targetCamera.targetTexture.width);
            int height = Mathf.Max(1, targetCamera.targetTexture.height);
            RenderTextureFormat format = ResolveTargetTextureColorFormat();

            bool needsRT = preAlphaSceneRT == null
                || preAlphaSceneRT.width != width
                || preAlphaSceneRT.height != height
                || preAlphaSceneRT.format != format;

            if (needsRT)
            {
                if (preAlphaCaptureBuffer != null && targetCamera != null)
                    targetCamera.RemoveCommandBuffer(PreImageEffectCaptureEvent, preAlphaCaptureBuffer);
                if (preAlphaCaptureBuffer != null)
                {
                    preAlphaCaptureBuffer.Release();
                    preAlphaCaptureBuffer.Dispose();
                    preAlphaCaptureBuffer = null;
                }
                if (preAlphaSceneRT != null)
                {
                    preAlphaSceneRT.Release();
                    Destroy(preAlphaSceneRT);
                    preAlphaSceneRT = null;
                }

                preAlphaSceneRT = new RenderTexture(width, height, 0, format);
                preAlphaSceneRT.filterMode = FilterMode.Bilinear;
                preAlphaSceneRT.wrapMode = TextureWrapMode.Clamp;
                preAlphaSceneRT.Create();
            }

            if (preAlphaCaptureBuffer == null)
            {
                preAlphaCaptureBuffer = new CommandBuffer();
                preAlphaCaptureBuffer.name = "SkinSSSPreImageEffectsCapture";
                preAlphaCaptureBuffer.Blit(BuiltinRenderTextureType.CameraTarget, preAlphaSceneRT);
                targetCamera.AddCommandBuffer(PreImageEffectCaptureEvent, preAlphaCaptureBuffer);
            }
        }
        finally
        {
            if (ownerPlugin != null)
                ownerPlugin.RecordHeapCaptureAlloc(heapBefore);
        }
    }

    bool HasValidPreAlphaCapture(RenderTexture source)
    {
        if (preAlphaSceneRT == null)
            return false;
        if (source == null)
            return true;

        return preAlphaSceneRT.width == source.width && preAlphaSceneRT.height == source.height;
    }

    void EnsureAuxCamera()
    {
        if (auxCamera != null || targetCamera == null) return;
        GameObject auxGO = new GameObject("SkinSSS_AuxCam");
        auxGO.transform.SetParent(targetCamera.transform, false);
        auxCamera = auxGO.AddComponent<Camera>();
        auxCamera.enabled = false;
    }

    void CleanupAuxCamera()
    {
        if (auxCamera != null)
        {
            Destroy(auxCamera.gameObject);
            auxCamera = null;
        }
    }

    void CleanupSkinDepthRT()
    {
        if (skinDepthRT != null)
        {
            skinDepthRT.Release();
            Destroy(skinDepthRT);
            skinDepthRT = null;
        }
    }

    void CleanupSkinMaskRT()
    {
        if (skinMaskRT != null)
        {
            skinMaskRT.Release();
            Destroy(skinMaskRT);
            skinMaskRT = null;
        }
    }

    void CleanupWireframeRT()
    {
        if (wireframeRT != null)
        {
            wireframeRT.Release();
            Destroy(wireframeRT);
            wireframeRT = null;
        }
    }

    void CleanupStereoSkinDepthEyeRT()
    {
        if (stereoSkinDepthEyeRT != null)
        {
            stereoSkinDepthEyeRT.Release();
            Destroy(stereoSkinDepthEyeRT);
            stereoSkinDepthEyeRT = null;
        }
    }

    void CleanupStereoSkinMaskEyeRT()
    {
        if (stereoSkinMaskEyeRT != null)
        {
            stereoSkinMaskEyeRT.Release();
            Destroy(stereoSkinMaskEyeRT);
            stereoSkinMaskEyeRT = null;
        }
    }

    void CleanupStereoWireframeEyeRT()
    {
        if (stereoWireframeEyeRT != null)
        {
            stereoWireframeEyeRT.Release();
            Destroy(stereoWireframeEyeRT);
            stereoWireframeEyeRT = null;
        }
    }

    void EnsureSkinDepthRT(int width, int height)
    {
        if (skinDepthRT != null && skinDepthRT.width == width && skinDepthRT.height == height)
        {
            skinDepthRT.filterMode = FilterMode.Trilinear;
            skinDepthRT.anisoLevel = DepthMaskAnisoLevel;
            return;
        }
        CleanupSkinDepthRT();
        skinDepthRT = new RenderTexture(width, height, 16, RenderTextureFormat.RFloat);
        skinDepthRT.filterMode = FilterMode.Trilinear;
        skinDepthRT.anisoLevel = DepthMaskAnisoLevel;
        skinDepthRT.wrapMode = TextureWrapMode.Clamp;
        skinDepthRT.Create();
    }

    void EnsureSkinMaskRT(int width, int height)
    {
        if (skinMaskRT != null && skinMaskRT.width == width && skinMaskRT.height == height)
        {
            skinMaskRT.filterMode = FilterMode.Trilinear;
            skinMaskRT.anisoLevel = DepthMaskAnisoLevel;
            return;
        }
        CleanupSkinMaskRT();
        skinMaskRT = new RenderTexture(width, height, 16, RenderTextureFormat.RHalf);
        skinMaskRT.filterMode = FilterMode.Trilinear;
        skinMaskRT.anisoLevel = DepthMaskAnisoLevel;
        skinMaskRT.wrapMode = TextureWrapMode.Clamp;
        skinMaskRT.Create();
    }

    void EnsureWireframeRT(int width, int height)
    {
        if (wireframeRT != null && wireframeRT.width == width && wireframeRT.height == height && wireframeRT.depth >= 24)
            return;
        CleanupWireframeRT();
        wireframeRT = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        wireframeRT.filterMode = FilterMode.Bilinear;
        wireframeRT.wrapMode = TextureWrapMode.Clamp;
        wireframeRT.Create();
    }

    void EnsureStereoSkinDepthEyeRT(int width, int height)
    {
        if (stereoSkinDepthEyeRT != null && stereoSkinDepthEyeRT.width == width && stereoSkinDepthEyeRT.height == height)
        {
            stereoSkinDepthEyeRT.filterMode = FilterMode.Trilinear;
            stereoSkinDepthEyeRT.anisoLevel = DepthMaskAnisoLevel;
            return;
        }
        CleanupStereoSkinDepthEyeRT();
        stereoSkinDepthEyeRT = new RenderTexture(width, height, 16, RenderTextureFormat.RFloat);
        stereoSkinDepthEyeRT.filterMode = FilterMode.Trilinear;
        stereoSkinDepthEyeRT.anisoLevel = DepthMaskAnisoLevel;
        stereoSkinDepthEyeRT.wrapMode = TextureWrapMode.Clamp;
        stereoSkinDepthEyeRT.Create();
    }

    void EnsureStereoSkinMaskEyeRT(int width, int height)
    {
        if (stereoSkinMaskEyeRT != null && stereoSkinMaskEyeRT.width == width && stereoSkinMaskEyeRT.height == height)
        {
            stereoSkinMaskEyeRT.filterMode = FilterMode.Trilinear;
            stereoSkinMaskEyeRT.anisoLevel = DepthMaskAnisoLevel;
            return;
        }
        CleanupStereoSkinMaskEyeRT();
        stereoSkinMaskEyeRT = new RenderTexture(width, height, 16, RenderTextureFormat.RHalf);
        stereoSkinMaskEyeRT.filterMode = FilterMode.Trilinear;
        stereoSkinMaskEyeRT.anisoLevel = DepthMaskAnisoLevel;
        stereoSkinMaskEyeRT.wrapMode = TextureWrapMode.Clamp;
        stereoSkinMaskEyeRT.Create();
    }

    void EnsureStereoWireframeEyeRT(int width, int height)
    {
        if (stereoWireframeEyeRT != null && stereoWireframeEyeRT.width == width && stereoWireframeEyeRT.height == height && stereoWireframeEyeRT.depth >= 24)
            return;
        CleanupStereoWireframeEyeRT();
        stereoWireframeEyeRT = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        stereoWireframeEyeRT.filterMode = FilterMode.Bilinear;
        stereoWireframeEyeRT.wrapMode = TextureWrapMode.Clamp;
        stereoWireframeEyeRT.Create();
    }

    bool IsStereoCamera()
    {
        return targetCamera != null && targetCamera.stereoEnabled;
    }

    void ResolveTargetDimensions(out int width, out int height)
    {
        width = targetCamera != null ? Mathf.Max(1, targetCamera.pixelWidth) : 1;
        height = targetCamera != null ? Mathf.Max(1, targetCamera.pixelHeight) : 1;

        if (targetCamera == null)
        {
            ClampInternalRenderTextureDimensions(ref width, ref height, false);
            return;
        }

        RenderTexture targetTexture = targetCamera.targetTexture;
        if (targetTexture != null)
        {
            width = Mathf.Max(1, targetTexture.width);
            height = Mathf.Max(1, targetTexture.height);
            ClampInternalRenderTextureDimensions(ref width, ref height, targetCamera.stereoEnabled);
            return;
        }

        if (!targetCamera.stereoEnabled)
        {
            ClampInternalRenderTextureDimensions(ref width, ref height, false);
            return;
        }

        RenderTextureDescriptor eyeDescriptor = XRSettings.eyeTextureDesc;
        if (eyeDescriptor.width > 0 && eyeDescriptor.height > 0)
        {
            width = Mathf.Max(width, eyeDescriptor.width * 2);
            height = Mathf.Max(height, eyeDescriptor.height);
        }

        ClampInternalRenderTextureDimensions(ref width, ref height, true);
    }

    void ClampInternalRenderTextureDimensions(ref int width, ref int height, bool stereo)
    {
        int minimumWidth = stereo ? 2 : 1;
        int requestedWidth = Mathf.Max(minimumWidth, width);
        int requestedHeight = Mathf.Max(1, height);
        int pluginMaxDimension = stereo ? MaxStereoInternalRenderTextureDimension : MaxInternalRenderTextureDimension;
        long pluginMaxPixels = stereo ? MaxStereoInternalRenderTexturePixels : MaxInternalRenderTexturePixels;
        int maxDimension = Mathf.Max(minimumWidth, Mathf.Min(SystemInfo.maxTextureSize, pluginMaxDimension));
        int safeWidth = requestedWidth;
        int safeHeight = requestedHeight;

        if (safeWidth > maxDimension || safeHeight > maxDimension)
        {
            float dimensionScale = Mathf.Min((float)maxDimension / (float)safeWidth, (float)maxDimension / (float)safeHeight);
            safeWidth = Mathf.Max(minimumWidth, Mathf.FloorToInt((float)safeWidth * dimensionScale));
            safeHeight = Mathf.Max(1, Mathf.FloorToInt((float)safeHeight * dimensionScale));
        }

        long safePixels = (long)safeWidth * (long)safeHeight;
        if (safePixels > pluginMaxPixels)
        {
            float pixelScale = Mathf.Sqrt((float)pluginMaxPixels / (float)safePixels);
            safeWidth = Mathf.Max(minimumWidth, Mathf.FloorToInt((float)safeWidth * pixelScale));
            safeHeight = Mathf.Max(1, Mathf.FloorToInt((float)safeHeight * pixelScale));
        }

        if (stereo && safeWidth % 2 != 0)
            safeWidth = Mathf.Max(minimumWidth, safeWidth - 1);

        width = safeWidth;
        height = safeHeight;

        if (safeWidth != requestedWidth || safeHeight != requestedHeight)
            LogInternalRenderTextureClamp(requestedWidth, requestedHeight, safeWidth, safeHeight, maxDimension);
    }

    void LogInternalRenderTextureClamp(int requestedWidth, int requestedHeight, int safeWidth, int safeHeight, int maxDimension)
    {
        if (lastClampWarningRequestedWidth == requestedWidth
            && lastClampWarningRequestedHeight == requestedHeight
            && lastClampWarningSafeWidth == safeWidth
            && lastClampWarningSafeHeight == safeHeight)
            return;

        lastClampWarningRequestedWidth = requestedWidth;
        lastClampWarningRequestedHeight = requestedHeight;
        lastClampWarningSafeWidth = safeWidth;
        lastClampWarningSafeHeight = safeHeight;

        Debug.LogWarning("SkinSSS internal SSS render textures clamped from "
            + requestedWidth + "x" + requestedHeight
            + " to " + safeWidth + "x" + safeHeight
            + " (device max dimension " + SystemInfo.maxTextureSize
            + ", plugin cap " + maxDimension + ").");
    }

    void SyncAuxCameraFromTarget()
    {
        if (auxCamera == null || targetCamera == null) return;

        auxCamera.CopyFrom(targetCamera);
        auxCamera.enabled = false;
        auxCamera.targetTexture = null;
        auxCamera.stereoTargetEye = StereoTargetEyeMask.None;
    }

    void ClearRenderTexture(RenderTexture target, Color clearColor)
    {
        if (target == null) return;

        RenderTexture prevActive = RenderTexture.active;
        RenderTexture.active = target;
        GL.Clear(true, true, clearColor);
        RenderTexture.active = prevActive;
    }

    void RenderAuxShaderMono(Shader shader, RenderTexture target, Color clearColor)
    {
        if (shader == null || target == null || auxCamera == null) return;

        SyncAuxCameraFromTarget();
        ClearRenderTexture(target, clearColor);
        auxCamera.clearFlags = CameraClearFlags.SolidColor;
        auxCamera.backgroundColor = clearColor;
        auxCamera.targetTexture = target;
        auxCamera.RenderWithShader(shader, "RenderType");
        auxCamera.targetTexture = null;
    }

    void RenderAuxShaderStereo(Shader shader, RenderTexture packedTarget, RenderTexture eyeTarget, Color clearColor)
    {
        if (shader == null || packedTarget == null || eyeTarget == null || auxCamera == null || targetCamera == null)
            return;

        SyncAuxCameraFromTarget();
        ClearRenderTexture(packedTarget, clearColor);

        auxCamera.clearFlags = CameraClearFlags.SolidColor;
        auxCamera.backgroundColor = clearColor;
        auxCamera.rect = new Rect(0f, 0f, 1f, 1f);

        int eyeWidth = eyeTarget.width;
        int eyeHeight = eyeTarget.height;
        for (int eye = 0; eye < 2; eye++)
        {
            Camera.StereoscopicEye stereoEye = eye == 0
                ? Camera.StereoscopicEye.Left
                : Camera.StereoscopicEye.Right;

            auxCamera.projectionMatrix = targetCamera.GetStereoProjectionMatrix(stereoEye);
            auxCamera.worldToCameraMatrix = targetCamera.GetStereoViewMatrix(stereoEye);
            auxCamera.targetTexture = eyeTarget;
            auxCamera.RenderWithShader(shader, "RenderType");
            Graphics.CopyTexture(eyeTarget, 0, 0, 0, 0, eyeWidth, eyeHeight,
                                 packedTarget, 0, 0, eye * eyeWidth, 0);
        }

        auxCamera.targetTexture = null;
        auxCamera.ResetProjectionMatrix();
        auxCamera.ResetWorldToCameraMatrix();
    }

    void RenderSubdivisionWireframeMono(RenderTexture target)
    {
        if (target == null || ownerPlugin == null || targetCamera == null)
            return;

        EnsureSubdivisionWireframeBuffer();
        if (subdivisionWireframeBuffer == null)
            return;

        subdivisionWireframeBuffer.Clear();
        subdivisionWireframeBuffer.SetRenderTarget(new RenderTargetIdentifier(target));
        subdivisionWireframeBuffer.ClearRenderTarget(true, true, new Color(0f, 0f, 0f, 0f), 1.0f);
        BuildSubdivisionWireframeCommands(targetCamera, -1, 0);
        Graphics.ExecuteCommandBuffer(subdivisionWireframeBuffer);
    }

    void RenderSubdivisionWireframeStereo(RenderTexture packedTarget, RenderTexture eyeTarget)
    {
        if (packedTarget == null || eyeTarget == null || ownerPlugin == null || targetCamera == null)
            return;

        EnsureSubdivisionWireframeBuffer();
        if (subdivisionWireframeBuffer == null)
            return;

        int eyeWidth = eyeTarget.width;
        int eyeHeight = eyeTarget.height;
        int drawCount = ownerPlugin.GetSkinSubdivisionDebugDrawCount();

        subdivisionWireframeBuffer.Clear();
        subdivisionWireframeBuffer.SetRenderTarget(new RenderTargetIdentifier(packedTarget));
        subdivisionWireframeBuffer.ClearRenderTarget(true, true, new Color(0f, 0f, 0f, 0f), 1.0f);

        for (int eyeIndex = 0; eyeIndex < 2; eyeIndex++)
        {
            subdivisionWireframeBuffer.SetRenderTarget(new RenderTargetIdentifier(eyeTarget));
            subdivisionWireframeBuffer.ClearRenderTarget(true, true, new Color(0f, 0f, 0f, 0f), 1.0f);
            BuildSubdivisionWireframeCommands(targetCamera, eyeIndex, eyeIndex * Mathf.Max(1, drawCount));
            subdivisionWireframeBuffer.CopyTexture(eyeTarget, 0, 0, 0, 0, eyeWidth, eyeHeight,
                                                   packedTarget, 0, 0, eyeIndex * eyeWidth, 0);
        }

        Graphics.ExecuteCommandBuffer(subdivisionWireframeBuffer);
    }

    void BuildSubdivisionWireframeCommands(Camera renderCamera, int stereoEye, int propertyBlockOffset)
    {
        if (ownerPlugin == null || subdivisionWireframeBuffer == null)
            return;

        Material material = ownerPlugin.GetSkinSubdivisionWireframeMaterial();
        if (material == null || material.shader == null)
            return;

        int skinCount = ownerPlugin.GetSkinSubdivisionDebugSkinCount();
        bool renderIntoTexture = renderCamera != null && renderCamera.targetTexture != null;
        int propertyBlockIndex = propertyBlockOffset;
        subdivisionWireframeDrawPropertyBlocks.Clear();
        subdivisionWireframeDrawVertexCounts.Clear();

        for (int skinIndex = 0; skinIndex < skinCount; skinIndex++)
        {
            int materialSlotCount = ownerPlugin.GetSkinSubdivisionDebugMaterialSlotCount(skinIndex);
            for (int materialSlotOrdinal = 0; materialSlotOrdinal < materialSlotCount; materialSlotOrdinal++)
            {
                MaterialPropertyBlock properties = GetSubdivisionWireframePropertyBlock(propertyBlockIndex++);
                int vertexCount = ownerPlugin.ConfigureSkinSubdivisionWireframeProperties(properties, renderCamera, skinIndex, materialSlotOrdinal, stereoEye, renderIntoTexture);
                if (vertexCount <= 0)
                    continue;

                subdivisionWireframeDrawPropertyBlocks.Add(properties);
                subdivisionWireframeDrawVertexCounts.Add(vertexCount);
            }
        }

        for (int drawIndex = 0; drawIndex < subdivisionWireframeDrawPropertyBlocks.Count; drawIndex++)
            subdivisionWireframeBuffer.DrawProcedural(Matrix4x4.identity, material, SubdivisionDepthPass, MeshTopology.Triangles, subdivisionWireframeDrawVertexCounts[drawIndex], 1, subdivisionWireframeDrawPropertyBlocks[drawIndex]);

        for (int drawIndex = 0; drawIndex < subdivisionWireframeDrawPropertyBlocks.Count; drawIndex++)
            subdivisionWireframeBuffer.DrawProcedural(Matrix4x4.identity, material, SubdivisionColorPass, MeshTopology.Triangles, subdivisionWireframeDrawVertexCounts[drawIndex], 1, subdivisionWireframeDrawPropertyBlocks[drawIndex]);
    }

    void StereoBlitToTemp(RenderTargetIdentifier source, int destinationId, Material material, int pass, bool stereo, int width, int height, RenderTextureFormat destinationFormat)
    {
        if (sssBuffer == null || material == null)
            return;

        sssBuffer.Blit(source, destinationId, material, pass);
    }


    void OnPreCull()
    {
        if (ownerPlugin != null)
            ownerPlugin.TickHeapDebugFrame();

        long heapBefore = ownerPlugin != null ? ownerPlugin.GetHeapDebugBytes() : 0L;
        try
        {

            targetCamera = GetCachedCamera();
            if (targetCamera == null)
            {
                enabled = false;
                return;
            }

            UpdateRenderPath();

            if (UsesImageEffectPath())
                return;

            UpdateCaptureBuffer();
        }
        finally
        {
            if (ownerPlugin != null)
                ownerPlugin.RecordHeapPreCullAlloc(heapBefore);
        }
    }

    void OnPreRender()
    {
        UpdateRenderPath();

        if (ownerPlugin == null || !ownerPlugin.enabled || !ownerPlugin.IsSSSEnabled()) return;
        if (targetCamera == null) return;

        EnsureAuxCamera();
        if (auxCamera == null) return;

        int width;
        int height;
        ResolveTargetDimensions(out width, out height);
        bool stereo = IsStereoCamera();

        bool disableMasks = ownerPlugin.AreMasksDisabled();
        bool needDepth = (!disableMasks && (ownerPlugin.IsDepthMaskEnabled() || currentDebugView == "DepthMask")) || UsesSkinDepthTextureDebugView();
        bool needPaintMask = !disableMasks && ownerPlugin.HasSSSMaskTextures();
        if (needDepth || needPaintMask)
            Shader.SetGlobalFloat("_SSSMaskSkipNonSkin", 1f);

        if (needDepth)
        {
            Shader depthShader = ownerPlugin.GetSkinDepthShader();
            if (depthShader != null)
            {
                EnsureSkinDepthRT(width, height);
                if (stereo)
                {
                    EnsureStereoSkinDepthEyeRT(Mathf.Max(1, width / 2), height);
                    RenderAuxShaderStereo(depthShader, skinDepthRT, stereoSkinDepthEyeRT, Color.black);
                }
                else
                {
                    RenderAuxShaderMono(depthShader, skinDepthRT, Color.black);
                }
            }
        }

        if (needPaintMask)
        {
            Shader maskShader = ownerPlugin.GetSkinMaskShader();
            if (maskShader != null)
            {
                EnsureSkinMaskRT(width, height);
                if (stereo)
                {
                    EnsureStereoSkinMaskEyeRT(Mathf.Max(1, width / 2), height);
                    RenderAuxShaderStereo(maskShader, skinMaskRT, stereoSkinMaskEyeRT, Color.black);
                }
                else
                {
                    RenderAuxShaderMono(maskShader, skinMaskRT, Color.black);
                }
            }
        }

        if (needDepth || needPaintMask)
            Shader.SetGlobalFloat("_SSSMaskSkipNonSkin", 0f);

        if (currentDebugView == "Wireframe")
        {
            Shader wireframeShader = ownerPlugin.GetSkinWireframeShader();
            if (wireframeShader != null)
            {
                EnsureWireframeRT(width, height);
                if (stereo)
                {
                    EnsureStereoWireframeEyeRT(Mathf.Max(1, width / 2), height);
                    RenderAuxShaderStereo(wireframeShader, wireframeRT, stereoWireframeEyeRT, new Color(0f, 0f, 0f, 0f));
                }
                else
                {
                    RenderAuxShaderMono(wireframeShader, wireframeRT, new Color(0f, 0f, 0f, 0f));
                }
            }
        }
        else if (currentDebugView == "Subdivision")
        {
            EnsureWireframeRT(width, height);
            if (stereo)
            {
                EnsureStereoWireframeEyeRT(Mathf.Max(1, width / 2), height);
                RenderSubdivisionWireframeStereo(wireframeRT, stereoWireframeEyeRT);
            }
            else
            {
                RenderSubdivisionWireframeMono(wireframeRT);
            }
        }

        auxCamera.targetTexture = null;
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (ownerPlugin != null)
            ownerPlugin.TickHeapDebugFrame();

        long heapBefore = ownerPlugin != null ? ownerPlugin.GetHeapDebugBytes() : 0L;
        try
        {

            targetCamera = GetCachedCamera();
            if (targetCamera == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            UpdateRenderPath();

            if (!UsesImageEffectPath() || !RenderImageEffect(source, destination))
                Graphics.Blit(source, destination);
        }
        finally
        {
            if (ownerPlugin != null)
                ownerPlugin.RecordHeapRenderImageAlloc(heapBefore);
        }
    }

    RenderTextureFormat ResolveColorRenderTextureFormat(RenderTexture source)
    {
        if (source == null)
            return targetCamera != null && targetCamera.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.ARGB32;

        RenderTextureFormat format = source.format;
        return format == RenderTextureFormat.Depth
            ? (targetCamera != null && targetCamera.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.ARGB32)
            : format;
    }

    void ConfigureBlurMaterial(Material blurMaterial)
    {
        ApplyImageEffectKernelArrayIfNeeded(blurMaterial);
        blurMaterial.SetFloat(SSSScaleID, ownerPlugin.GetSubsurfaceScaler());
        blurMaterial.SetFloat(SSSBlendID, ownerPlugin.GetSSSBlend());
        blurMaterial.SetFloat(SampleCountID, ownerPlugin.GetBlurSampleCount());
        blurMaterial.SetFloat(JitterStrengthID, ownerPlugin.GetBlurJitterStrength());
        blurMaterial.SetFloat(BilateralStrengthID, ownerPlugin.UseBlurDenoiser() ? ownerPlugin.GetBlurBilateralStrength() : 0f);
        blurMaterial.SetFloat(AtrousStepScaleID, 1f);
        blurMaterial.SetFloat(DistanceToProjID, 1.0f / Mathf.Tan(0.5f * targetCamera.fieldOfView * Mathf.Deg2Rad));
        blurMaterial.SetFloat(SkinDepthThresholdID, ownerPlugin.GetSkinDepthThreshold());
        blurMaterial.SetFloat(BlackForegroundThresholdID, ownerPlugin.GetBlackForegroundThreshold());
        blurMaterial.SetFloat(DisableMasksID, ownerPlugin.AreMasksDisabled() ? 1f : 0f);
    }

    void ResetImageEffectMaterialState(Material blurMaterial)
    {
        blurMaterial.SetFloat(UseOcclusionMaskID, 0f);
        blurMaterial.SetFloat(UsePaintMaskID, 0f);
        blurMaterial.SetFloat(UseBaseOcclusionID, 0f);
        blurMaterial.SetFloat(UseSceneDepthTexID, 0f);
        blurMaterial.SetFloat(UsePreAlphaGuideID, 0f);
        blurMaterial.SetFloat(DisableMasksID, 0f);
        blurMaterial.SetTexture(OcclusionMaskID, null);
        blurMaterial.SetTexture(PaintMaskTexID, null);
        blurMaterial.SetTexture(SceneDepthTexID, null);
        blurMaterial.SetTexture(OriginalSceneID, null);
        blurMaterial.SetTexture(WireframeTexID, null);
        blurMaterial.SetTexture(ExpandedOcclusionTexID, null);
        blurMaterial.SetTexture(PreAlphaSceneID, null);
        blurMaterial.SetTexture(CompositeSceneID, null);
    }

    bool ShouldUsePaintMask()
    {
        return ownerPlugin != null && !ownerPlugin.AreMasksDisabled() && ownerPlugin.HasSSSMaskTextures() && skinMaskRT != null;
    }

    void ConfigureImageEffectBlurOcclusionMask(Material blurMaterial, RenderTexture baseOcclusionSource, int width, int height)
    {
        bool useBaseOcclusion = baseOcclusionSource != null;
        bool usePaintMask = ShouldUsePaintMask();

        if (!useBaseOcclusion && !usePaintMask)
        {
            blurMaterial.SetFloat(UseOcclusionMaskID, 0f);
            blurMaterial.SetFloat(UsePaintMaskID, 0f);
            blurMaterial.SetFloat(UseBaseOcclusionID, 0f);
            blurMaterial.SetTexture(OcclusionMaskID, null);
            return;
        }

        EnsureReusableRenderTexture(ref imageEffectCombinedOcclusionRT, width, height, 0, RenderTextureFormat.RHalf, FilterMode.Trilinear, DepthMaskAnisoLevel);

        blurMaterial.SetTexture(PaintMaskTexID, usePaintMask ? (Texture)skinMaskRT : Texture2D.whiteTexture);
        blurMaterial.SetFloat(UsePaintMaskID, usePaintMask ? 1f : 0f);
        blurMaterial.SetFloat(UseBaseOcclusionID, useBaseOcclusion ? 1f : 0f);

        Graphics.Blit(useBaseOcclusion ? (Texture)baseOcclusionSource : skinMaskRT, imageEffectCombinedOcclusionRT, blurMaterial, 11);

        blurMaterial.SetTexture(OcclusionMaskID, imageEffectCombinedOcclusionRT);
        blurMaterial.SetFloat(UseOcclusionMaskID, 1f);
    }

    int ConfigureCommandBufferBlurOcclusionMask(Material blurMaterial, int baseOcclusionRT, bool stereo, int width, int height)
    {
        bool useBaseOcclusion = baseOcclusionRT != -1;
        bool usePaintMask = ShouldUsePaintMask();

        sssBuffer.SetGlobalFloat(UsePaintMaskID, usePaintMask ? 1f : 0f);
        sssBuffer.SetGlobalFloat(UseBaseOcclusionID, useBaseOcclusion ? 1f : 0f);

        if (!useBaseOcclusion && !usePaintMask)
        {
            sssBuffer.SetGlobalFloat(UseOcclusionMaskID, 0f);
            return -1;
        }

        int combinedOcclusionRT = Shader.PropertyToID("_CombinedOcclusionTemp");
        sssBuffer.GetTemporaryRT(combinedOcclusionRT, width, height, 0, FilterMode.Trilinear, RenderTextureFormat.RHalf);
        sssBuffer.SetGlobalTexture(PaintMaskTexID, usePaintMask ? (Texture)skinMaskRT : Texture2D.whiteTexture);

        RenderTargetIdentifier combineSource = useBaseOcclusion
            ? new RenderTargetIdentifier(baseOcclusionRT)
            : new RenderTargetIdentifier(skinMaskRT);

        StereoBlitToTemp(combineSource, combinedOcclusionRT, blurMaterial, 11, stereo, width, height, RenderTextureFormat.RHalf);

        sssBuffer.SetGlobalTexture(OcclusionMaskID, combinedOcclusionRT);
        sssBuffer.SetGlobalFloat(UseOcclusionMaskID, 1f);
        return combinedOcclusionRT;
    }

    void RejectBlackForegroundStencil(Material blurMaterial, int sourceCopyID, bool disableMasks)
    {
        if (disableMasks || sssBuffer == null || blurMaterial == null)
            return;

        sssBuffer.Blit(BuiltinRenderTextureType.CameraTarget, sourceCopyID);
        sssBuffer.Blit(sourceCopyID, BuiltinRenderTextureType.CameraTarget, blurMaterial, RejectBlackForegroundStencilPass);
    }

    void EnsureImageEffectAuxTargets(int width, int height)
    {
        bool needDepth = (!ownerPlugin.AreMasksDisabled() && (ownerPlugin.IsDepthMaskEnabled() || currentDebugView == "DepthMask")) || UsesSkinDepthTextureDebugView();
        if (needDepth && (skinDepthRT == null || skinDepthRT.width != width || skinDepthRT.height != height))
        {
            Shader depthShader = ownerPlugin.GetSkinDepthShader();
            if (depthShader != null)
            {
                EnsureSkinDepthRT(width, height);
                Shader.SetGlobalFloat("_SSSMaskSkipNonSkin", 1f);
                RenderAuxShaderMono(depthShader, skinDepthRT, Color.black);
                Shader.SetGlobalFloat("_SSSMaskSkipNonSkin", 0f);
            }
        }

        if (currentDebugView == "Wireframe" && (wireframeRT == null || wireframeRT.width != width || wireframeRT.height != height))
        {
            Shader wireframeShader = ownerPlugin.GetSkinWireframeShader();
            if (wireframeShader != null)
            {
                EnsureWireframeRT(width, height);
                RenderAuxShaderMono(wireframeShader, wireframeRT, new Color(0f, 0f, 0f, 0f));
            }
        }
        else if (currentDebugView == "Subdivision" && (wireframeRT == null || wireframeRT.width != width || wireframeRT.height != height))
        {
            EnsureWireframeRT(width, height);
            RenderSubdivisionWireframeMono(wireframeRT);
        }
    }

    bool RenderImageEffect(RenderTexture source, RenderTexture destination)
    {
        long heapBefore = ownerPlugin != null ? ownerPlugin.GetHeapDebugBytes() : 0L;
        try
        {
            if (ownerPlugin == null || !ownerPlugin.enabled || !ownerPlugin.IsSSSEnabled())
                return false;
            if (source == null || destination == null)
                return false;

            Material blurMaterial = GetImageEffectMaterial();
            Vector4[] kernelArray = ownerPlugin.GetKernelArray();
            if (blurMaterial == null || kernelArray == null || targetCamera == null)
                return false;

            ConfigureBlurMaterial(blurMaterial);

            int width = source.width;
            int height = source.height;
            float sssResolutionScale = Mathf.Pow(height / ReferenceResolutionHeight, ResolutionScaleExponent);
            blurMaterial.SetFloat(SSSResolutionScaleID, sssResolutionScale);
            EnsureImageEffectAuxTargets(width, height);

            RenderTexture guideSource = HasValidPreAlphaCapture(source) ? preAlphaSceneRT : null;
            RenderTexture effectInputSource = source;
            blurMaterial.SetTexture(PreAlphaSceneID, guideSource);
            blurMaterial.SetFloat(UsePreAlphaGuideID, guideSource != null ? 1f : 0f);

            RenderTextureFormat colorFormat = ResolveColorRenderTextureFormat(source);
            RenderTexture effectOutputRT = null;

            try
            {
                bool disableMasks = ownerPlugin.AreMasksDisabled();
                int xBlurPass = disableMasks ? XBlurNoMaskPass : XBlurPass;
                int yBlurPass = disableMasks ? YBlurNoMaskPass : YBlurPass;
                bool needSceneDepthCopy = skinDepthRT != null && ((!disableMasks && ownerPlugin.IsDepthMaskEnabled()) || currentDebugView == "DepthMask");
                Material sceneDepthCopyMaterial = ownerPlugin.GetSceneEyeDepthCopyMaterial();
                if (needSceneDepthCopy && sceneDepthCopyMaterial != null)
                {
                    EnsureReusableRenderTexture(ref imageEffectSceneDepthRT, width, height, 0, RenderTextureFormat.RFloat, FilterMode.Trilinear, DepthMaskAnisoLevel);
                    // Feed skin depth into the copy pass so it can mask the skin's own contribution
                    // out of _CameraDepthTexture before downstream depth-occlusion compares.
                    sceneDepthCopyMaterial.SetTexture(SkinDepthTexID, skinDepthRT);
                    sceneDepthCopyMaterial.SetFloat(SkinDepthTexValidID, 1f);
                    sceneDepthCopyMaterial.SetFloat(SceneDepthSkinSlopeScaleID, ownerPlugin.GetSceneDepthSkinSlopeScale());
                    sceneDepthCopyMaterial.SetFloat(SceneDepthSkinFloorID, ownerPlugin.GetSceneDepthSkinFloor());
                    sceneDepthCopyMaterial.SetFloat(SceneDepthSkinRelativeID, ownerPlugin.GetSceneDepthSkinRelative());
                    sceneDepthCopyMaterial.SetFloat(SSSResolutionScaleID, sssResolutionScale);
                    Graphics.Blit(effectInputSource, imageEffectSceneDepthRT, sceneDepthCopyMaterial, 0);
                    blurMaterial.SetTexture(SceneDepthTexID, imageEffectSceneDepthRT);
                    blurMaterial.SetFloat(UseSceneDepthTexID, 1f);
                }
                else
                {
                    blurMaterial.SetFloat(UseSceneDepthTexID, 0f);
                }

                if (currentDebugView == "Scene Depth")
                {
                    EnsureReusableRenderTexture(ref imageEffectPingRT, width, height, 0, colorFormat, FilterMode.Bilinear);
                    Graphics.Blit(effectInputSource, imageEffectPingRT, blurMaterial, SceneDepthDebugPass);
                    effectOutputRT = imageEffectPingRT;
                    Graphics.Blit(effectOutputRT, destination);
                    return true;
                }

                if (currentDebugView == "Skin Depth")
                {
                    if (skinDepthRT == null)
                        return false;

                    EnsureReusableRenderTexture(ref imageEffectPingRT, width, height, 0, colorFormat, FilterMode.Bilinear);
                    blurMaterial.SetTexture(SkinDepthTexID, skinDepthRT);
                    Graphics.Blit(effectInputSource, imageEffectPingRT, blurMaterial, SkinDepthDebugPass);
                    effectOutputRT = imageEffectPingRT;
                    Graphics.Blit(effectOutputRT, destination);
                    return true;
                }

                bool useDepthMask = !disableMasks && ownerPlugin.IsDepthMaskEnabled() && skinDepthRT != null;
                float depthMaskDilation = ownerPlugin.GetDepthMaskDilation();
                RenderTexture blurOcclusionSource = null;

                if (currentDebugView == "DepthMask")
                {
                    if (skinDepthRT == null)
                        return false;

                    EnsureReusableRenderTexture(ref imageEffectRawOcclusionRT, skinDepthRT.width, skinDepthRT.height, 0, RenderTextureFormat.RHalf, FilterMode.Trilinear, DepthMaskAnisoLevel);
                    blurMaterial.SetTexture(SkinDepthTexID, skinDepthRT);
                    blurMaterial.SetFloat(DepthOcclusionThreshID, ownerPlugin.GetSceneDepthThreshold());
                    Graphics.Blit(skinDepthRT, imageEffectRawOcclusionRT, blurMaterial, 3);

                    if (Mathf.Abs(depthMaskDilation) > 0.0001f)
                    {
                        EnsureReusableRenderTexture(ref imageEffectExpandedOcclusionRT, skinDepthRT.width, skinDepthRT.height, 0, RenderTextureFormat.RHalf, FilterMode.Trilinear, DepthMaskAnisoLevel);
                        blurMaterial.SetFloat(RefinedMaskExpandID, depthMaskDilation);
                        Graphics.Blit(imageEffectRawOcclusionRT, imageEffectExpandedOcclusionRT, blurMaterial, 4);
                        blurMaterial.SetTexture(ExpandedOcclusionTexID, imageEffectExpandedOcclusionRT);
                    }
                    else
                    {
                        blurMaterial.SetTexture(ExpandedOcclusionTexID, null);
                    }

                    blurMaterial.SetTexture(SkinDepthTexID, skinDepthRT);
                    blurMaterial.SetFloat(RefinedMaskExpandID, depthMaskDilation);
                    EnsureReusableRenderTexture(ref imageEffectPingRT, width, height, 0, colorFormat, FilterMode.Bilinear);
                    Graphics.Blit(imageEffectRawOcclusionRT, imageEffectPingRT, blurMaterial, 6);
                    effectOutputRT = imageEffectPingRT;
                    Graphics.Blit(effectOutputRT, destination);
                    return true;
                }

                if (useDepthMask)
                {
                    EnsureReusableRenderTexture(ref imageEffectOrigRT, width, height, 0, colorFormat, FilterMode.Bilinear);
                    Graphics.Blit(effectInputSource, imageEffectOrigRT);

                    EnsureReusableRenderTexture(ref imageEffectRawOcclusionRT, skinDepthRT.width, skinDepthRT.height, 0, RenderTextureFormat.RHalf, FilterMode.Trilinear, DepthMaskAnisoLevel);
                    blurMaterial.SetTexture(SkinDepthTexID, skinDepthRT);
                    blurMaterial.SetFloat(DepthOcclusionThreshID, ownerPlugin.GetSceneDepthThreshold());
                    Graphics.Blit(skinDepthRT, imageEffectRawOcclusionRT, blurMaterial, 3);

                    blurOcclusionSource = imageEffectRawOcclusionRT;
                    if (Mathf.Abs(depthMaskDilation) > 0.0001f)
                    {
                        EnsureReusableRenderTexture(ref imageEffectExpandedOcclusionRT, skinDepthRT.width, skinDepthRT.height, 0, RenderTextureFormat.RHalf, FilterMode.Trilinear, DepthMaskAnisoLevel);
                        blurMaterial.SetFloat(RefinedMaskExpandID, depthMaskDilation);
                        Graphics.Blit(imageEffectRawOcclusionRT, imageEffectExpandedOcclusionRT, blurMaterial, 4);
                        blurMaterial.SetTexture(ExpandedOcclusionTexID, imageEffectExpandedOcclusionRT);
                        blurOcclusionSource = imageEffectExpandedOcclusionRT;
                    }
                    else
                    {
                        blurMaterial.SetTexture(ExpandedOcclusionTexID, null);
                    }
                }
                else
                {
                    blurMaterial.SetTexture(ExpandedOcclusionTexID, null);
                }

                ConfigureImageEffectBlurOcclusionMask(blurMaterial, blurOcclusionSource, width, height);

                if (currentDebugView == "Stencil")
                {
                    EnsureReusableRenderTexture(ref imageEffectPingRT, width, height, 0, colorFormat, FilterMode.Bilinear);
                    Graphics.Blit(effectInputSource, imageEffectPingRT, blurMaterial, 2);
                    effectOutputRT = imageEffectPingRT;
                    Graphics.Blit(effectOutputRT, destination);
                    return true;
                }

                if (UsesWireframeTextureDebugView())
                {
                    if (wireframeRT == null)
                        return false;

                    EnsureReusableRenderTexture(ref imageEffectPingRT, width, height, 0, colorFormat, FilterMode.Bilinear);
                    blurMaterial.SetTexture(WireframeTexID, wireframeRT);
                    Graphics.Blit(effectInputSource, imageEffectPingRT, blurMaterial, 7);
                    effectOutputRT = imageEffectPingRT;
                    Graphics.Blit(effectOutputRT, destination);
                    return true;
                }

                EnsureReusableRenderTexture(ref imageEffectPingRT, width, height, 0, colorFormat, FilterMode.Bilinear);
                EnsureReusableRenderTexture(ref imageEffectPongRT, width, height, 0, colorFormat, FilterMode.Bilinear);

                Graphics.Blit(effectInputSource, imageEffectPingRT);
                Graphics.Blit(imageEffectPingRT, imageEffectPongRT, blurMaterial, xBlurPass);
                Graphics.Blit(imageEffectPongRT, imageEffectPingRT, blurMaterial, yBlurPass);

                RenderTexture blurredOutputRT = imageEffectPingRT;
                if (ownerPlugin.UseBlurDenoiser() && ownerPlugin.GetBlurBilateralStrength() > 0.0001f)
                {
                    blurMaterial.SetFloat(AtrousStepScaleID, 1f);
                    Graphics.Blit(imageEffectPingRT, imageEffectPongRT, blurMaterial, 9);
                    blurMaterial.SetFloat(AtrousStepScaleID, 2f);
                    Graphics.Blit(imageEffectPongRT, imageEffectPingRT, blurMaterial, 9);
                    blurMaterial.SetFloat(AtrousStepScaleID, 4f);
                    Graphics.Blit(imageEffectPingRT, imageEffectPongRT, blurMaterial, 9);
                    blurredOutputRT = imageEffectPongRT;
                }

                if (useDepthMask)
                {
                    blurMaterial.SetTexture(OriginalSceneID, imageEffectOrigRT);
                    blurMaterial.SetFloat(RefinedMaskExpandID, depthMaskDilation);
                    Graphics.Blit(blurredOutputRT, blurredOutputRT == imageEffectPingRT ? imageEffectPongRT : imageEffectPingRT, blurMaterial, 5);
                    effectOutputRT = blurredOutputRT == imageEffectPingRT ? imageEffectPongRT : imageEffectPingRT;
                }
                else
                {
                    effectOutputRT = blurredOutputRT;
                }

                Graphics.Blit(effectOutputRT, destination, blurMaterial, OpaqueCopyPass);

                return true;
            }
            finally
            {
                ResetImageEffectMaterialState(blurMaterial);
            }
        }
        finally
        {
            if (ownerPlugin != null)
                ownerPlugin.RecordHeapRenderAlloc(heapBefore);
        }
    }

    void UpdateCaptureBuffer()
    {
        long heapBefore = ownerPlugin != null ? ownerPlugin.GetHeapDebugBytes() : 0L;
        try
        {
            if (sssBuffer == null || targetCamera == null) return;
            sssBuffer.Clear();

            if (ownerPlugin == null || !ownerPlugin.enabled || !ownerPlugin.IsSSSEnabled()) return;

            Material blurMaterial = ownerPlugin.GetBlurMaterial();
            if (blurMaterial == null || ownerPlugin.GetKernelArray() == null) return;

            ApplySharedKernelArrayIfNeeded(blurMaterial);
            blurMaterial.SetFloat(SSSScaleID, ownerPlugin.GetSubsurfaceScaler());
            blurMaterial.SetFloat(SSSBlendID, ownerPlugin.GetSSSBlend());
            blurMaterial.SetFloat(SampleCountID, ownerPlugin.GetBlurSampleCount());
            blurMaterial.SetFloat(JitterStrengthID, ownerPlugin.GetBlurJitterStrength());
            blurMaterial.SetFloat(BilateralStrengthID, ownerPlugin.UseBlurDenoiser() ? ownerPlugin.GetBlurBilateralStrength() : 0f);
            blurMaterial.SetFloat(AtrousStepScaleID, 1f);
            blurMaterial.SetFloat(DistanceToProjID, 1.0f / Mathf.Tan(0.5f * targetCamera.fieldOfView * Mathf.Deg2Rad));
            blurMaterial.SetFloat(SkinDepthThresholdID, ownerPlugin.GetSkinDepthThreshold());
            blurMaterial.SetFloat(BlackForegroundThresholdID, ownerPlugin.GetBlackForegroundThreshold());
            blurMaterial.SetFloat(DisableMasksID, ownerPlugin.AreMasksDisabled() ? 1f : 0f);

            int width;
            int height;
            ResolveTargetDimensions(out width, out height);
            bool stereo = IsStereoCamera();
            float sssResolutionScale = Mathf.Pow(height / ReferenceResolutionHeight, ResolutionScaleExponent);
            blurMaterial.SetFloat(SSSResolutionScaleID, sssResolutionScale);
            bool disableMasks = ownerPlugin.AreMasksDisabled();
            int xBlurPass = disableMasks ? XBlurNoMaskPass : XBlurPass;
            int yBlurPass = disableMasks ? YBlurNoMaskPass : YBlurPass;

            int pingID = Shader.PropertyToID("_SSSPing");
            int pongID = Shader.PropertyToID("_SSSPong");
            int origID = Shader.PropertyToID("_SSSOrigScene");
            int sceneDepthID = Shader.PropertyToID("_SSSSceneDepthTemp");

            sssBuffer.GetTemporaryRT(pingID, width, height, 0, FilterMode.Bilinear, RenderTextureFormat.DefaultHDR);
            sssBuffer.GetTemporaryRT(pongID, width, height, 0, FilterMode.Bilinear, RenderTextureFormat.DefaultHDR);
            sssBuffer.GetTemporaryRT(origID, width, height, 0, FilterMode.Bilinear, RenderTextureFormat.DefaultHDR);

            RejectBlackForegroundStencil(blurMaterial, pingID, disableMasks);

            bool needSceneDepthCopy = skinDepthRT != null && ((!disableMasks && ownerPlugin.IsDepthMaskEnabled()) || currentDebugView == "DepthMask");
            Material sceneDepthCopyMaterial = ownerPlugin.GetSceneEyeDepthCopyMaterial();
            if (needSceneDepthCopy && sceneDepthCopyMaterial != null)
            {
                sssBuffer.GetTemporaryRT(sceneDepthID, width, height, 0, FilterMode.Trilinear, RenderTextureFormat.RFloat);
                // Feed skin depth into the copy pass so it can mask the skin's own contribution
                // out of _CameraDepthTexture before downstream depth-occlusion compares.
                sceneDepthCopyMaterial.SetTexture(SkinDepthTexID, skinDepthRT);
                sceneDepthCopyMaterial.SetFloat(SkinDepthTexValidID, 1f);
                sceneDepthCopyMaterial.SetFloat(SceneDepthSkinSlopeScaleID, ownerPlugin.GetSceneDepthSkinSlopeScale());
                sceneDepthCopyMaterial.SetFloat(SceneDepthSkinFloorID, ownerPlugin.GetSceneDepthSkinFloor());
                sceneDepthCopyMaterial.SetFloat(SceneDepthSkinRelativeID, ownerPlugin.GetSceneDepthSkinRelative());
                sceneDepthCopyMaterial.SetFloat(SSSResolutionScaleID, sssResolutionScale);
                StereoBlitToTemp(new RenderTargetIdentifier(BuiltinRenderTextureType.CameraTarget), sceneDepthID, sceneDepthCopyMaterial, 0, stereo, width, height, RenderTextureFormat.RFloat);
                sssBuffer.SetGlobalTexture(SceneDepthTexID, sceneDepthID);
                sssBuffer.SetGlobalFloat(UseSceneDepthTexID, 1f);
            }
            else
            {
                sssBuffer.SetGlobalFloat(UseSceneDepthTexID, 0f);
            }

            if (currentDebugView == "Scene Depth")
            {
                StereoBlitToTemp(new RenderTargetIdentifier(BuiltinRenderTextureType.CameraTarget), pingID, blurMaterial, SceneDepthDebugPass, stereo, width, height, RenderTextureFormat.DefaultHDR);
                sssBuffer.Blit(pingID, BuiltinRenderTextureType.CameraTarget);
            }
            else if (currentDebugView == "Skin Depth")
            {
                if (skinDepthRT != null)
                {
                    sssBuffer.SetGlobalTexture(SkinDepthTexID, skinDepthRT);
                    StereoBlitToTemp(new RenderTargetIdentifier(BuiltinRenderTextureType.CameraTarget), pingID, blurMaterial, SkinDepthDebugPass, stereo, width, height, RenderTextureFormat.DefaultHDR);
                    sssBuffer.Blit(pingID, BuiltinRenderTextureType.CameraTarget);
                }
            }
            else if (currentDebugView == "Stencil")
            {
                int stencilOcclusionRT = ConfigureCommandBufferBlurOcclusionMask(blurMaterial, -1, stereo, width, height);
                sssBuffer.Blit(BuiltinRenderTextureType.CameraTarget, pingID);
                StereoBlitToTemp(new RenderTargetIdentifier(pingID), pongID, blurMaterial, 2, stereo, width, height, RenderTextureFormat.DefaultHDR);
                sssBuffer.Blit(pongID, BuiltinRenderTextureType.CameraTarget);

                if (stencilOcclusionRT != -1)
                    sssBuffer.ReleaseTemporaryRT(stencilOcclusionRT);

                sssBuffer.SetGlobalFloat(UseOcclusionMaskID, 0f);
                sssBuffer.SetGlobalFloat(UsePaintMaskID, 0f);
                sssBuffer.SetGlobalFloat(UseBaseOcclusionID, 0f);
            }
            else if (UsesWireframeTextureDebugView())
            {
                if (wireframeRT != null)
                {
                    sssBuffer.Blit(BuiltinRenderTextureType.CameraTarget, pingID);
                    sssBuffer.SetGlobalTexture(WireframeTexID, wireframeRT);
                    StereoBlitToTemp(new RenderTargetIdentifier(pingID), pongID, blurMaterial, 7, stereo, width, height, RenderTextureFormat.DefaultHDR);
                    sssBuffer.Blit(pongID, BuiltinRenderTextureType.CameraTarget);
                }
                else
                {
                    sssBuffer.Blit(BuiltinRenderTextureType.CameraTarget, BuiltinRenderTextureType.CameraTarget);
                }
            }
            else if (currentDebugView == "DepthMask")
            {
                if (skinDepthRT != null)
                {
                    float maskExpand = ownerPlugin.GetDepthMaskDilation();
                    int rawOcclusionRT = Shader.PropertyToID("_RawOcclusionTemp");
                    int expandedOcclusionRT = Shader.PropertyToID("_ExpandedOcclusionTemp");

                    sssBuffer.GetTemporaryRT(rawOcclusionRT, skinDepthRT.width, skinDepthRT.height, 0, FilterMode.Trilinear, RenderTextureFormat.RHalf);
                    sssBuffer.SetGlobalTexture(SkinDepthTexID, skinDepthRT);
                    sssBuffer.SetGlobalFloat(DepthOcclusionThreshID, ownerPlugin.GetSceneDepthThreshold());
                    StereoBlitToTemp(new RenderTargetIdentifier(skinDepthRT), rawOcclusionRT, blurMaterial, 3, stereo, width, height, RenderTextureFormat.RHalf);

                    if (Mathf.Abs(maskExpand) > 0.0001f)
                    {
                        sssBuffer.GetTemporaryRT(expandedOcclusionRT, skinDepthRT.width, skinDepthRT.height, 0, FilterMode.Trilinear, RenderTextureFormat.RHalf);
                        sssBuffer.SetGlobalFloat(RefinedMaskExpandID, maskExpand);
                        StereoBlitToTemp(new RenderTargetIdentifier(rawOcclusionRT), expandedOcclusionRT, blurMaterial, 4, stereo, width, height, RenderTextureFormat.RHalf);
                        sssBuffer.SetGlobalTexture("_SSSOcclusionExpanded", expandedOcclusionRT);
                    }

                    sssBuffer.SetGlobalTexture(SkinDepthTexID, skinDepthRT);
                    sssBuffer.SetGlobalFloat(RefinedMaskExpandID, maskExpand);
                    StereoBlitToTemp(new RenderTargetIdentifier(rawOcclusionRT), pingID, blurMaterial, 6, stereo, width, height, RenderTextureFormat.DefaultHDR);
                    sssBuffer.Blit(pingID, BuiltinRenderTextureType.CameraTarget);

                    sssBuffer.ReleaseTemporaryRT(rawOcclusionRT);
                    if (Mathf.Abs(maskExpand) > 0.0001f)
                        sssBuffer.ReleaseTemporaryRT(expandedOcclusionRT);
                }
            }
            else
            {
                sssBuffer.Blit(BuiltinRenderTextureType.CameraTarget, origID);

                int rawOcclusionRT = -1;
                int expandedOcclusionRT = -1;
                int blurOcclusionRT = -1;
                int combinedOcclusionRT = -1;
                bool useDepthMask = !disableMasks && ownerPlugin.IsDepthMaskEnabled() && skinDepthRT != null;
                float maskExpand = ownerPlugin.GetDepthMaskDilation();

                sssBuffer.SetGlobalFloat(UseOcclusionMaskID, 0f);
                sssBuffer.SetGlobalFloat(UsePaintMaskID, 0f);
                sssBuffer.SetGlobalFloat(UseBaseOcclusionID, 0f);

                if (useDepthMask)
                {
                    rawOcclusionRT = Shader.PropertyToID("_RawOcclusionTemp");
                    expandedOcclusionRT = Shader.PropertyToID("_ExpandedOcclusionTemp");

                    sssBuffer.GetTemporaryRT(rawOcclusionRT, skinDepthRT.width, skinDepthRT.height, 0, FilterMode.Trilinear, RenderTextureFormat.RHalf);
                    sssBuffer.SetGlobalTexture(SkinDepthTexID, skinDepthRT);
                    sssBuffer.SetGlobalFloat(DepthOcclusionThreshID, ownerPlugin.GetSceneDepthThreshold());
                    StereoBlitToTemp(new RenderTargetIdentifier(skinDepthRT), rawOcclusionRT, blurMaterial, 3, stereo, width, height, RenderTextureFormat.RHalf);
                    blurOcclusionRT = rawOcclusionRT;

                    if (Mathf.Abs(maskExpand) > 0.0001f)
                    {
                        sssBuffer.GetTemporaryRT(expandedOcclusionRT, skinDepthRT.width, skinDepthRT.height, 0, FilterMode.Trilinear, RenderTextureFormat.RHalf);
                        sssBuffer.SetGlobalFloat(RefinedMaskExpandID, maskExpand);
                        StereoBlitToTemp(new RenderTargetIdentifier(rawOcclusionRT), expandedOcclusionRT, blurMaterial, 4, stereo, width, height, RenderTextureFormat.RHalf);
                        blurOcclusionRT = expandedOcclusionRT;
                        sssBuffer.SetGlobalTexture("_SSSOcclusionExpanded", expandedOcclusionRT);
                    }
                }

                combinedOcclusionRT = ConfigureCommandBufferBlurOcclusionMask(blurMaterial, blurOcclusionRT, stereo, width, height);

                sssBuffer.Blit(BuiltinRenderTextureType.CameraTarget, pingID);
                StereoBlitToTemp(new RenderTargetIdentifier(pingID), pongID, blurMaterial, xBlurPass, stereo, width, height, RenderTextureFormat.DefaultHDR);
                StereoBlitToTemp(new RenderTargetIdentifier(pongID), pingID, blurMaterial, yBlurPass, stereo, width, height, RenderTextureFormat.DefaultHDR);

                int blurredID = pingID;
                if (ownerPlugin.UseBlurDenoiser() && ownerPlugin.GetBlurBilateralStrength() > 0.0001f)
                {
                    sssBuffer.SetGlobalFloat(AtrousStepScaleID, 1f);
                    StereoBlitToTemp(new RenderTargetIdentifier(pingID), pongID, blurMaterial, 9, stereo, width, height, RenderTextureFormat.DefaultHDR);
                    sssBuffer.SetGlobalFloat(AtrousStepScaleID, 2f);
                    StereoBlitToTemp(new RenderTargetIdentifier(pongID), pingID, blurMaterial, 9, stereo, width, height, RenderTextureFormat.DefaultHDR);
                    sssBuffer.SetGlobalFloat(AtrousStepScaleID, 4f);
                    StereoBlitToTemp(new RenderTargetIdentifier(pingID), pongID, blurMaterial, 9, stereo, width, height, RenderTextureFormat.DefaultHDR);
                    blurredID = pongID;
                }

                if (useDepthMask)
                {
                    sssBuffer.SetGlobalTexture(OriginalSceneID, new RenderTargetIdentifier(origID));
                    sssBuffer.SetGlobalFloat(RefinedMaskExpandID, maskExpand);
                    int depthCompositeID = blurredID == pingID ? pongID : pingID;
                    StereoBlitToTemp(new RenderTargetIdentifier(blurredID), depthCompositeID, blurMaterial, 5, stereo, width, height, RenderTextureFormat.DefaultHDR);
                    sssBuffer.Blit(depthCompositeID, BuiltinRenderTextureType.CameraTarget, blurMaterial, disableMasks ? OpaqueCopyPass : OpaqueCopySkinStencilPass);

                    sssBuffer.ReleaseTemporaryRT(rawOcclusionRT);
                    if (expandedOcclusionRT != -1)
                        sssBuffer.ReleaseTemporaryRT(expandedOcclusionRT);
                }
                else
                {
                    sssBuffer.Blit(blurredID, BuiltinRenderTextureType.CameraTarget, blurMaterial, disableMasks ? OpaqueCopyPass : OpaqueCopySkinStencilPass);
                }

                if (combinedOcclusionRT != -1)
                    sssBuffer.ReleaseTemporaryRT(combinedOcclusionRT);

                sssBuffer.SetGlobalFloat(UseOcclusionMaskID, 0f);
                sssBuffer.SetGlobalFloat(UsePaintMaskID, 0f);
                sssBuffer.SetGlobalFloat(UseBaseOcclusionID, 0f);
            }

            sssBuffer.ReleaseTemporaryRT(pingID);
            sssBuffer.ReleaseTemporaryRT(pongID);
            sssBuffer.ReleaseTemporaryRT(origID);
            if (needSceneDepthCopy && sceneDepthCopyMaterial != null)
                sssBuffer.ReleaseTemporaryRT(sceneDepthID);
        }
        finally
        {
            if (ownerPlugin != null)
                ownerPlugin.RecordHeapCaptureAlloc(heapBefore);
        }
    }
}
