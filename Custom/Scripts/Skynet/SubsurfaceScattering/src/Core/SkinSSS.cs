using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Collections;
using MeshVR;

public partial class SkinSSS : MVRScript
{
    private static bool DebugNormal = false;
    private static bool DebugNativeShaderParams = false;
    private static bool DebugMasks = false;
    private static bool DebugDepth = false;
    private static bool DebugTemporaryControls = false;
    private static bool HeapDebug = false;
    private static bool ExperimentalSkinSubdivision = false;

    private class PersonSkinTarget
    {
        public Atom atom;
        public string atomKey;
        public DAZSkinV2 skin;
        public bool skinResolved;
        public bool shadersApplied;
        public bool selected;
        public bool isMale;
        public JSONStorableBool selectedJSON;
        public UIDynamicToggle toggle;
        public Coroutine applyWhenReadyCoroutine;
        public bool[] nativeTessTextureCaptured;
        public Material[] nativeTessTextureMaterials;
        public Texture[] nativeTessTextures;
        public Vector2[] nativeTessTextureScales;
        public Vector2[] nativeTessTextureOffsets;
        public Material[] skinMaterialCacheMaterials;
        public string[] skinMaterialCacheRegions;
        public bool[] skinMaterialCacheEligible;
        public bool[] skinMaterialCacheTeeth;
        public bool[] skinMaterialCacheIgnoredMouthArea;
        public bool[] skinMaterialCacheIgnoredMaleHeadArea;
        public bool[] subdivisionOriginalMaterialsEnabled;
        public bool[] subdivisionSuppressedMaterialSlots;
        public bool[] subdivisionDrawnMaterialSlots;
        public bool subdivisionMaterialsSuppressed;
        public DAZSkinV2 subdivisionSuppressedSkin;
    }

    // JSONStorable Params
    private JSONStorableBool enableSSSJSON;
    private JSONStorableFloat subsurfaceScalerJSON;
    private JSONStorableFloat sssBlendJSON;
    private JSONStorableBool enableTranslucencyJSON;
    private JSONStorableFloat translucencyWrapJSON;
    private JSONStorableFloat translucencyScalerJSON;
    private float translucencyIntensity = 1.0f;
    private static Color TeethTranslucencyColor = new Color(0.8f, 0.8f, 0.8f, 1.0f);
    private JSONStorableColor subsurfaceColorJSON;
    private JSONStorableColor subsurfaceFalloffJSON;
    private JSONStorableColor sssTranslucencyJSON;
    private UIDynamic subsurfaceColorPicker;
    private UIDynamic subsurfaceFalloffPicker;
    private UIDynamic sssTranslucencyPicker;
    private JSONStorableBool enableTessellationJSON;
    private JSONStorableBool useGPUSubdivisionJSON;
    private JSONStorableBool suppressOriginalDAZSkinDrawJSON;
    private JSONStorableFloat detailNormalBlendJSON;
    private JSONStorableFloat detailNormalStrengthJSON;
    private JSONStorableFloat detailNormalTilingJSON;
    private JSONStorableBool useDetailMapsJSON;
    private JSONStorableBool detailNormalFlipYJSON;
    private JSONStorableBool enableTessellationCullingJSON;
    private JSONStorableFloat tessCullAngleJSON;
    private JSONStorableUrl detailNormalURL;
    private JSONStorableUrl maskFaceURL;
    private JSONStorableUrl maskMouthURL;
    private JSONStorableUrl maskTorsoURL;
    private JSONStorableUrl maskLimbsURL;
    private JSONStorableUrl maskGenitalsURL;
    private JSONStorableUrl tessMaskFaceURL;
    private JSONStorableUrl tessMaskMouthURL;
    private JSONStorableUrl tessMaskTorsoURL;
    private JSONStorableUrl tessMaskLimbsURL;
    private JSONStorableUrl tessMaskGenitalsURL;
    private JSONStorableUrl tessCullOverrideFaceURL;
    private JSONStorableUrl tessCullOverrideMouthURL;
    private JSONStorableUrl tessCullOverrideTorsoURL;
    private JSONStorableUrl tessCullOverrideLimbsURL;
    private JSONStorableUrl tessCullOverrideGenitalsURL;
    private JSONStorableUrl maleMaskFaceURL;
    private JSONStorableUrl maleMaskMouthURL;
    private JSONStorableUrl maleMaskTorsoURL;
    private JSONStorableUrl maleMaskLimbsURL;
    private JSONStorableUrl maleMaskGenitalsURL;
    private JSONStorableUrl maleTessMaskFaceURL;
    private JSONStorableUrl maleTessMaskMouthURL;
    private JSONStorableUrl maleTessMaskTorsoURL;
    private JSONStorableUrl maleTessMaskLimbsURL;
    private JSONStorableUrl maleTessMaskGenitalsURL;
    private JSONStorableUrl maleTessCullOverrideFaceURL;
    private JSONStorableUrl maleTessCullOverrideMouthURL;
    private JSONStorableUrl maleTessCullOverrideTorsoURL;
    private JSONStorableUrl maleTessCullOverrideLimbsURL;
    private JSONStorableUrl maleTessCullOverrideGenitalsURL;
    private JSONStorableStringChooser cameraChooserJSON;
    private JSONStorableStringChooser debugViewJSON;
    private JSONStorableFloat luminanceRangeJSON;
    private JSONStorableFloat blurSamplesJSON;
    private JSONStorableBool useBlurDenoiserJSON;
    private JSONStorableFloat blurBilateralJSON;
    private JSONStorableBool useUnityGGXSpecularJSON;
    private JSONStorableBool disableMasksJSON;
    private JSONStorableFloat depthMaskDilationJSON;
    private JSONStorableFloat blackForegroundThresholdJSON;
    private const float SceneDepthSkinSlopeScale = 0.00001f;
    private const float SceneDepthSkinFloor      = 0.00025f;
    private const float SceneDepthSkinRelative   = 0.0001f;
    private const string DebugViewSceneDepth = "Scene Depth";
    private const string DebugViewSkinDepth = "Skin Depth";
    
    // Component refs
    private Shader skinMaskShader;
    private Shader skinDepthShader;
    private Shader skinWireframeShader;
    private Material blurMaterial;
    private Material sceneEyeDepthCopyMaterial;
    private AssetLoader.AssetBundleFromFileRequest assetBundleRequest;
    private bool assetsReady;
    private List<Vector4> kernelArray;
    private Vector4[] kernelBuffer;
    private int kernelVersion;
    private Camera currentCamera;
    private SkinSSSCameraEffect currentEffect;
    private Camera[] cameraBuffer;
    private List<Camera> attachedCameras;
    private List<SkinSSSCameraEffect> attachedEffects;
    private List<MonoBehaviour> cameraComponentOrderBuffer;
    private List<Camera> autoDetectTargetCameras;
    private List<Camera> selectedTargetTextureMatchCameras;
    private List<string> cameraChoiceNamesBuffer;
    private int cachedCameraListCount = -1;
    private int cachedCameraListSignature;
    private int lastResolvedAutoCameraSignature;
    private int lastPreparedSelectedTargetTextureMatchFrame = -1;
    private string lastResolvedCameraSelection = "Auto-Detect";
    private bool initializationRecoveryRunning;
    private bool wasSceneLoading;
    private bool globalCameraCallbackRegistered;
    private Camera cachedLateHiResScreenshotOutputCamera;
    private int cachedLateHiResScreenshotSelectionIdentityHash;
    private int cachedLateHiResScreenshotCameraListSignature;
    private bool lateHiResScreenshotOutputCameraCacheValid;
    private bool cameraCachesDirty = true;
    private int cachedCameraCount = -1;
    private int cachedCameraSignature;
    private HashSet<int> excludedCameraIDs;
    private HashSet<int> hiResScreenshotPreviewCameraIDs;
    private HashSet<int> hiResScreenshotOutputCameraIDs;
    private HashSet<int> nonHiResScreenshotCameraIDs;
    private Dictionary<int, int> cameraListIdentityHashes;
    private List<PersonSkinTarget> personTargets;
    private Dictionary<string, bool> savedPersonSelections;
    private Skynet.CollapsibleSection managerPersonSection;
    private UIDynamicButton refreshPersonsButton;
    private JSONStorableBool ignoreMaleAtomsJSON;
    private JSONStorableBool ignoreFemaleMouthAreaJSON;
    private JSONStorableBool ignoreMaleMouthAreaJSON;
    private JSONStorableBool ignoreMaleHeadAreaJSON;
    private bool atomCallbacksRegistered;
    private bool colorPickerUIWasActive;
    private int colorPickerWorkaroundFrame;
    private Color colorPickerRestoreSubsurfaceColor;
    private Color colorPickerRestoreSubsurfaceFalloff;
    private Color colorPickerRestoreTranslucency;
    
    // Skin shader replacement
    private DAZSkinV2 skin;
    private Shader sssSkinShader;
    private HashSet<string> excludedMatNames;
    private bool shadersApplied;
    private Texture2D detailNormalTex;
    private Texture2D maskFaceTex;
    private Texture2D maskMouthTex;
    private Texture2D maskTorsoTex;
    private Texture2D maskLimbsTex;
    private Texture2D maskGenitalsTex;
    private Texture2D tessMaskFaceTex;
    private Texture2D tessMaskMouthTex;
    private Texture2D tessMaskTorsoTex;
    private Texture2D tessMaskLimbsTex;
    private Texture2D tessMaskGenitalsTex;
    private Texture2D tessCullOverrideFaceTex;
    private Texture2D tessCullOverrideMouthTex;
    private Texture2D tessCullOverrideTorsoTex;
    private Texture2D tessCullOverrideLimbsTex;
    private Texture2D tessCullOverrideGenitalsTex;
    private Texture2D defaultTessMaskFaceTex;
    private Texture2D defaultTessMaskMouthTex;
    private Texture2D defaultTessMaskTorsoTex;
    private Texture2D defaultTessMaskLimbsTex;
    private Texture2D defaultTessMaskGenitalsTex;
    private Texture2D maleMaskFaceTex;
    private Texture2D maleMaskMouthTex;
    private Texture2D maleMaskTorsoTex;
    private Texture2D maleMaskLimbsTex;
    private Texture2D maleMaskGenitalsTex;
    private Texture2D maleTessMaskFaceTex;
    private Texture2D maleTessMaskMouthTex;
    private Texture2D maleTessMaskTorsoTex;
    private Texture2D maleTessMaskLimbsTex;
    private Texture2D maleTessMaskGenitalsTex;
    private Texture2D maleTessCullOverrideFaceTex;
    private Texture2D maleTessCullOverrideMouthTex;
    private Texture2D maleTessCullOverrideTorsoTex;
    private Texture2D maleTessCullOverrideLimbsTex;
    private Texture2D maleTessCullOverrideGenitalsTex;
    private Texture2D maleDefaultMaskFaceTex;
    private Texture2D maleDefaultMaskTorsoTex;
    private Texture2D maleDefaultTessMaskFaceTex;
    private Texture2D maleDefaultTessMaskTorsoTex;
    private Texture2D maleDefaultInclusionTex;
    private Texture2D maleDefaultExclusionTex;
    private bool defaultTessMaskTexturesLoading;
    private bool defaultTessMaskTexturesLoaded;
    private bool maleDefaultMaskTexturesLoading;
    private bool maleDefaultMaskTexturesLoaded;
    private bool defaultTextureSetLoading;
    private bool defaultTextureSetLoaded;
    private int maskTextureBatchDepth;
    private bool maskTextureParamsDirty;
    private bool debugMasksLogPending;
    private int debugMasksLastLogFrame = -1;
    
    // UI
    private const string TopTabMain = "Main";
    private const string TopTabDetails = "Details";
    private const string TopTabManager = "Manager";
    private const string TopTabMasks = "Masks";
    private const string TopTabMisc = "Misc";
    private const string MaskSubTabFemale = "Female";
    private const string MaskSubTabMale = "Male";
    private Button mainTabButton;
    private Button detailsTabButton;
    private Button managerTabButton;
    private Button masksTabButton;
    private Button miscTabButton;
    private Button femaleMasksSubTabButton;
    private Button maleMasksSubTabButton;
    private Button loadPresetSubTabButton;
    private Button savePresetSubTabButton;
    private Transform masksSubTabRow;
    private Transform miscSubTabRow;
    private UIDynamic masksSubTabSpacer;
    private UIDynamic miscSubTabSpacer;
    private List<UIDynamic> mainTabControls;
    private List<UIDynamic> detailsTabControls;
    private List<UIDynamic> managerTabControls;
    private List<UIDynamic> masksFemaleTabControls;
    private List<UIDynamic> masksMaleTabControls;
    private List<UIDynamic> miscTabControls;
    private List<Skynet.CollapsibleSection> collapsibleSections;
    private Font uiFont;
    private string activeTab = TopTabMain;
    private string activeMaskSubTab = MaskSubTabFemale;
    private Color activeTabColor = new Color(0f, 0.75f, 0.75f, 1f);
    private Color inactiveTabColor = Color.white;
    private const string PresetFileExt = "skinsss";
    private const string PresetSavePath = "Saves\\PluginData\\SkinSSS";
    
    // Constants
    private const int KernelSamples = 25;
    private const int heapDebugLogIntervalFrames = 60;
    private const float DefaultLuminanceAttenuation = 1.0f;
    private const float DefaultLuminanceRange = 0.2f;
    private const float DefaultSSSJitter = 0.50f;
    private const float DefaultTessellationSmoothing = 0.50f;
    private const float DefaultTessellationMinDistance = 1.0f;
    private const float DefaultTessellationMaxDistance = 12.0f;
    private const float DefaultSkinDepthThreshold = 0.00001f;
    private const bool DefaultDepthMaskEnabled = true;
    private const float DefaultSceneDepthThreshold = 0.0001f;
    private const float DefaultBlackForegroundThreshold = 0.0f;
    private const float EnabledTessellationAmount = 3.0f;
    private const float DisabledTessellationAmount = 1.0f;
    private const float ColorPickerWorkaroundNudge = 0.01f;
    private const int PersonTargetApplyMaxRetries = 60;
    private const float PersonTargetApplyRetryInterval = 0.5f;
    private const string CustomPersonTextureFolder = "Custom/Atom/Person/Textures";

    private int heapDebugFrameCounter;
    private int heapDebugLastTickFrame = -1;
    private long heapDebugUpdateAlloc;
    private long heapDebugRefreshAlloc;
    private long heapDebugPrepareAlloc;
    private long heapDebugCallbackAlloc;
    private long heapDebugPreCullAlloc;
    private long heapDebugCaptureAlloc;
    private long heapDebugEnsureRTAlloc;
    private long heapDebugRenderImageAlloc;
    private long heapDebugRenderAlloc;
    private float[] heapDebugRateHistoryMBs;
    private int heapDebugRateHistoryIndex;
    private int heapDebugRateHistoryCount;
    private long heapDebugLastUsedBytes;
    private float heapDebugLastSampleTime;
    private int heapDebugLastGCCount0;
    private int heapDebugLastGCCount1;

    partial void InitSkinChangeTracking();
    partial void WatchPersonSkinSelection(Atom atom);
    partial void RemovePersonSkinSelection(Atom atom);
    partial void ClearPersonSkinSelections();
    partial void PollPersonSkinSelections();
    partial void InitPersonAtomRenameTracking();
    partial void RegisterPersonAtomRenameTracking();
    partial void UnregisterPersonAtomRenameTracking();
    
    public override void Init()
    {
        try
        {
            if (IsPersonAtom(containingAtom))
                SuperController.LogMessage("Plugin is no longer a person plugin exclusively, prefer to load it as a session plugin or a scene plugin for convenience.");

            mainTabControls = new List<UIDynamic>();
            detailsTabControls = new List<UIDynamic>();
            managerTabControls = new List<UIDynamic>();
            masksFemaleTabControls = new List<UIDynamic>();
            masksMaleTabControls = new List<UIDynamic>();
            miscTabControls = new List<UIDynamic>();
            collapsibleSections = new List<Skynet.CollapsibleSection>();
            kernelArray = new List<Vector4>(KernelSamples);
            kernelBuffer = new Vector4[KernelSamples];
            attachedCameras = new List<Camera>(4);
            attachedEffects = new List<SkinSSSCameraEffect>(4);
            autoDetectTargetCameras = new List<Camera>(4);
            selectedTargetTextureMatchCameras = new List<Camera>(4);
            cameraChoiceNamesBuffer = new List<string>(16);
            personTargets = new List<PersonSkinTarget>(4);
            savedPersonSelections = new Dictionary<string, bool>();
            InitSkinChangeTracking();
            InitPersonAtomRenameTracking();
            
            // Load font
            uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            
            // Init Tooltips
            Skynet.ToolTipManager.Init(this);
            
            // Create UI
            CreateUI();

            RegisterAtomCallbacks();

            StartCoroutine(DelayedInitialSectionStateApply());
            StartCoroutine(EnsureDefaultTextureSetLoaded());
            
            // Load shaders (async - ApplySkinShaders called from callback when ready)
            LoadAssetBundle();
            
            // Resolve existing Person atoms (shaders applied when asset bundle loads)
            RefreshPersonTargets();
            
            // Refresh camera list
            RefreshCameraList();
            
            // Attach to initial camera
            ResolveSelectedCamera(true);

            wasSceneLoading = SuperController.singleton != null && SuperController.singleton.isLoading;
            QueueInitializationRecovery();

            Camera.onPreCull += OnGlobalCameraPreCull;
            globalCameraCallbackRegistered = true;
            
            if (DebugNormal)
                SuperController.LogMessage("SkinSSS initialized");
        }
        catch (System.Exception e)
        {
            SuperController.LogError("SkinSSS Init error: " + e.Message);
        }
    }
    
    private void CreateUI()
    {
        CreateTabRows();

        enableSSSJSON = new JSONStorableBool("Enable SSS", true, (bool val) => 
        { 
            if (val)
                ApplySkinShaders();
            else
                RestoreOriginalShaders();
            UpdateEffectState();
        });
        enableSSSJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(enableSSSJSON);

        Skynet.CollapsibleSection mainSSSSection = CreateCollapsibleSection("SSS Settings", "Main_SSS", true, true, mainTabControls);
        Skynet.CollapsibleSection mainSSSTintSection = CreateCollapsibleSection("SSS Tint", "Main_SSSTint", false, true, mainTabControls);

        UIDynamicToggle enableToggle = AddSectionElement(mainTabControls, CreateToggle(enableSSSJSON, true), mainSSSSection);

        managerPersonSection = CreateCollapsibleSection("Person Atom Manager", "Manager_PersonTargets", false, true, managerTabControls);
        Skynet.CollapsibleSection managerExtrasSection = CreateCollapsibleSection("Manager Extras", "Manager_Extras", true, true, managerTabControls);
        ignoreMaleAtomsJSON = new JSONStorableBool("Ignore male atoms", true, (bool val) =>
        {
            ApplyIgnoreMaleAtomsToPersonTargets(true);
            if (!val && enableSSSJSON != null && enableSSSJSON.val && assetsReady)
                ApplySkinShaders();
            UpdateEffectState();
        });
        ignoreMaleAtomsJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(ignoreMaleAtomsJSON);
        UIDynamicToggle ignoreMaleAtomsToggle = AddSectionElement(managerTabControls, CreateToggle(ignoreMaleAtomsJSON, true), managerExtrasSection);
        ignoreFemaleMouthAreaJSON = new JSONStorableBool("Ignore Female Mouth Area", false, (bool val) =>
        {
            ReapplySkinShadersForMaterialEligibilityChange();
        });
        ignoreFemaleMouthAreaJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(ignoreFemaleMouthAreaJSON);
        UIDynamicToggle ignoreFemaleMouthAreaToggle = AddSectionElement(managerTabControls, CreateToggle(ignoreFemaleMouthAreaJSON, true), managerExtrasSection);
        ignoreMaleMouthAreaJSON = new JSONStorableBool("Ignore Male Mouth Area", true, (bool val) =>
        {
            ReapplySkinShadersForMaterialEligibilityChange();
        });
        ignoreMaleMouthAreaJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(ignoreMaleMouthAreaJSON);
        UIDynamicToggle ignoreMaleMouthAreaToggle = AddSectionElement(managerTabControls, CreateToggle(ignoreMaleMouthAreaJSON, true), managerExtrasSection);
        ignoreMaleHeadAreaJSON = new JSONStorableBool("Ignore Male Head Area", true, (bool val) =>
        {
            ReapplySkinShadersForMaterialEligibilityChange();
        });
        ignoreMaleHeadAreaJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(ignoreMaleHeadAreaJSON);
        UIDynamicToggle ignoreMaleHeadAreaToggle = AddSectionElement(managerTabControls, CreateToggle(ignoreMaleHeadAreaJSON, true), managerExtrasSection);
        if (DebugTemporaryControls)
        {
            refreshPersonsButton = CreateButton("Refresh Person List", false);
            refreshPersonsButton.button.onClick.AddListener(() =>
            {
                RefreshPersonTargets();
                if (enableSSSJSON != null && enableSSSJSON.val && assetsReady)
                    ApplySkinShaders();
            });
            AddSectionElement(managerTabControls, refreshPersonsButton, managerPersonSection);
        }

        Skynet.CollapsibleSection detailsDetailNormalSection = CreateCollapsibleSection("Detail Normals", "Details_DetailNormals", false, true, detailsTabControls);

        useDetailMapsJSON = new JSONStorableBool("Use Detail Maps", true, (bool val) => { UpdateSkinMaterialParams(); });
        useDetailMapsJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(useDetailMapsJSON);
        UIDynamicToggle useDetailMapsToggle = AddSectionElement(detailsTabControls, CreateToggle(useDetailMapsJSON, false), detailsDetailNormalSection);

        detailNormalBlendJSON = new JSONStorableFloat("Detail Normal Blend", 0.5f, 0f, 1f, true);
        detailNormalBlendJSON.storeType = JSONStorableParam.StoreType.Full;
        detailNormalBlendJSON.setCallbackFunction = (float val) => { UpdateSkinMaterialParams(); };
        RegisterFloat(detailNormalBlendJSON);
        UIDynamicSlider detailNormalBlendSlider = AddSectionElement(detailsTabControls, CreateSlider(detailNormalBlendJSON, false), detailsDetailNormalSection);
        detailNormalBlendSlider.valueFormat = "F2";

        detailNormalStrengthJSON = new JSONStorableFloat("Detail Normal Strength", 1.0f, 0f, 10f, true);
        detailNormalStrengthJSON.storeType = JSONStorableParam.StoreType.Full;
        detailNormalStrengthJSON.setCallbackFunction = (float val) => { UpdateSkinMaterialParams(); };
        RegisterFloat(detailNormalStrengthJSON);
        UIDynamicSlider detailNormalStrengthSlider = AddSectionElement(detailsTabControls, CreateSlider(detailNormalStrengthJSON, false), detailsDetailNormalSection);
        detailNormalStrengthSlider.valueFormat = "F2";

        detailNormalTilingJSON = new JSONStorableFloat("Detail Tiling Multiplier", 40.0f, 1f, 120f, true);
        detailNormalTilingJSON.storeType = JSONStorableParam.StoreType.Full;
        detailNormalTilingJSON.setCallbackFunction = (float val) => { UpdateSkinMaterialParams(); };
        RegisterFloat(detailNormalTilingJSON);
        UIDynamicSlider detailNormalTilingSlider = AddSectionElement(detailsTabControls, CreateSlider(detailNormalTilingJSON, false), detailsDetailNormalSection);
        detailNormalTilingSlider.valueFormat = "F0";

        detailNormalFlipYJSON = new JSONStorableBool("Flip Detail Normal Y", false, (bool val) => { UpdateSkinMaterialParams(); });
        detailNormalFlipYJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(detailNormalFlipYJSON);
        UIDynamicToggle detailNormalFlipYToggle = AddSectionElement(detailsTabControls, CreateToggle(detailNormalFlipYJSON, false), detailsDetailNormalSection);

        detailNormalURL = new JSONStorableUrl("Detail Normal Texture", GetDefaultDetailNormalPath(), OnDetailNormalTextureChanged, "jpg|jpeg|png|tif|tiff|tga|bmp", GetSkinDetailTextureFolder());
        detailNormalURL.allowFullComputerBrowse = true;
        detailNormalURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(detailNormalURL);
        RegisterUrl(detailNormalURL);

        UIDynamicButton browseDetailNormalBtn = CreateButton("Browse Detail Normal", false);
        browseDetailNormalBtn.button.onClick.AddListener(() => detailNormalURL.FileBrowse());
        AddSectionElement(detailsTabControls, browseDetailNormalBtn, detailsDetailNormalSection);

        UIDynamicButton clearDetailNormalsBtn = CreateButton("Reset Detail Normal To Default", false);
        clearDetailNormalsBtn.button.onClick.AddListener(ClearAllDetailNormalTextures);
        AddSectionElement(detailsTabControls, clearDetailNormalsBtn, detailsDetailNormalSection);
        
        subsurfaceScalerJSON = new JSONStorableFloat("SSS Scaler", 4.00f, 0f, 12f, true);
        subsurfaceScalerJSON.storeType = JSONStorableParam.StoreType.Full;
        subsurfaceScalerJSON.setCallbackFunction = (float val) => { UpdateKernel(); UpdateSkinMaterialParams(); };
        RegisterFloat(subsurfaceScalerJSON);
        UIDynamicSlider scalerSlider = AddSectionElement(mainTabControls, CreateSlider(subsurfaceScalerJSON, true), mainSSSSection);

        blurSamplesJSON = new JSONStorableFloat("SSS Samples", 25f, 5f, 25f, true);
        blurSamplesJSON.storeType = JSONStorableParam.StoreType.Full;
        blurSamplesJSON.setCallbackFunction = (float val) =>
        {
            int oddSampleCount = CoerceOddSampleCount(val);
            if (Mathf.Abs(blurSamplesJSON.val - oddSampleCount) > 0.01f)
                blurSamplesJSON.val = oddSampleCount;
        };
        RegisterFloat(blurSamplesJSON);
        UIDynamicSlider blurSamplesSlider = AddSectionElement(mainTabControls, CreateSlider(blurSamplesJSON, true), mainSSSSection);
        blurSamplesSlider.slider.wholeNumbers = true;
        blurSamplesSlider.valueFormat = "F0";

        sssBlendJSON = new JSONStorableFloat("SSS Blend", 0.50f, 0f, 1f, true);
        sssBlendJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterFloat(sssBlendJSON);
        UIDynamicSlider sssBlendSlider = AddSectionElement(mainTabControls, CreateSlider(sssBlendJSON, true), mainSSSSection);
        sssBlendSlider.valueFormat = "F2";

        useBlurDenoiserJSON = new JSONStorableBool("Use SSS Denoiser", true);
        useBlurDenoiserJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(useBlurDenoiserJSON);
        UIDynamicToggle useBlurDenoiserToggle = AddSectionElement(mainTabControls, CreateToggle(useBlurDenoiserJSON, true), mainSSSSection);

        blurBilateralJSON = new JSONStorableFloat("SSS Denoiser", 4.00f, 0f, 4f, true);
        blurBilateralJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterFloat(blurBilateralJSON);
        UIDynamicSlider blurBilateralSlider = AddSectionElement(mainTabControls, CreateSlider(blurBilateralJSON, true), mainSSSSection);
        blurBilateralSlider.valueFormat = "F0";
        blurBilateralSlider.slider.wholeNumbers = true;

        enableTranslucencyJSON = new JSONStorableBool("Enable Translucency", true, (bool val) =>
        {
            UpdateSkinMaterialParams();
        });
        enableTranslucencyJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(enableTranslucencyJSON);
        UIDynamicToggle enableTranslucencyToggle = AddSectionElement(mainTabControls, CreateToggle(enableTranslucencyJSON, true), mainSSSSection);

        translucencyWrapJSON = new JSONStorableFloat("Translucency Wrap", 1.00f, 0f, 2f, true);
        translucencyWrapJSON.storeType = JSONStorableParam.StoreType.Full;
        translucencyWrapJSON.setCallbackFunction = (float val) => { UpdateSkinMaterialParams(); };
        RegisterFloat(translucencyWrapJSON);
        UIDynamicSlider translucencyWrapSlider = AddSectionElement(mainTabControls, CreateSlider(translucencyWrapJSON, true), mainSSSSection);
        translucencyWrapSlider.valueFormat = "F2";

        translucencyScalerJSON = new JSONStorableFloat("Translucency Scaler", 0.30f, 0.01f, 1f, true);
        translucencyScalerJSON.storeType = JSONStorableParam.StoreType.Full;
        translucencyScalerJSON.setCallbackFunction = (float val) => { UpdateSkinMaterialParams(); };
        RegisterFloat(translucencyScalerJSON);
        UIDynamicSlider translucencyScalerSlider = AddSectionElement(mainTabControls, CreateSlider(translucencyScalerJSON, true), mainSSSSection);
        translucencyScalerSlider.valueFormat = "F2";
        
        subsurfaceColorJSON = new JSONStorableColor("SSS Color", HSVColorPicker.RGBToHSV(0.8f, 0.2f, 0.15f));
        subsurfaceColorJSON.storeType = JSONStorableParam.StoreType.Full;
        subsurfaceColorJSON.setCallbackFunction = (float h, float s, float v) => { UpdateKernel(); UpdateSkinMaterialParams(); };
        RegisterColor(subsurfaceColorJSON);
        UIDynamic colorPicker = AddSectionElement(mainTabControls, CreateColorPicker(subsurfaceColorJSON, false), mainSSSTintSection);
        subsurfaceColorPicker = colorPicker;
        
        subsurfaceFalloffJSON = new JSONStorableColor("SSS Falloff", HSVColorPicker.RGBToHSV(1.0f, 0.5f, 0.3f));
        subsurfaceFalloffJSON.storeType = JSONStorableParam.StoreType.Full;
        subsurfaceFalloffJSON.setCallbackFunction = (float h, float s, float v) => { UpdateKernel(); UpdateSkinMaterialParams(); };
        RegisterColor(subsurfaceFalloffJSON);
        UIDynamic falloffPicker = AddSectionElement(mainTabControls, CreateColorPicker(subsurfaceFalloffJSON, false), mainSSSTintSection);
        subsurfaceFalloffPicker = falloffPicker;

        sssTranslucencyJSON = new JSONStorableColor("SSS Translucency", HSVColorPicker.RGBToHSV(1.0f, 0.0f, 0.0f));
        sssTranslucencyJSON.storeType = JSONStorableParam.StoreType.Full;
        sssTranslucencyJSON.setCallbackFunction = (float h, float s, float v) => { UpdateSkinMaterialParams(); };
        RegisterColor(sssTranslucencyJSON);
        UIDynamic translucencyPicker = AddSectionElement(mainTabControls, CreateColorPicker(sssTranslucencyJSON, false), mainSSSTintSection);
        sssTranslucencyPicker = translucencyPicker;

        Skynet.CollapsibleSection mainExtraSection = CreateCollapsibleSection("Extra Settings", "Main_ExtraSettings", true, true, mainTabControls);

        useUnityGGXSpecularJSON = new JSONStorableBool("Use GGX Shading Model", true, (bool val) =>
        {
            UpdateSkinMaterialParams();
        });
        useUnityGGXSpecularJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(useUnityGGXSpecularJSON);
        UIDynamicToggle ggxToggle = AddSectionElement(mainTabControls, CreateToggle(useUnityGGXSpecularJSON, true), mainExtraSection);

        Skynet.CollapsibleSection advancedSSSMaskSection = CreateCollapsibleSection("Female SSS Masks", "Masks_Female_SSSMasks", true, false, masksFemaleTabControls);

        // Mouth SSS Mask
        maskMouthURL = new JSONStorableUrl("Mask Mouth Texture", GetDefaultMaskPath("Mouth"), (string url) => OnMaskTextureChanged(url, "Mouth"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        maskMouthURL.allowFullComputerBrowse = true;
        maskMouthURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maskMouthURL);
        RegisterUrl(maskMouthURL);
        UIDynamicButton browseMouthMaskBtn = CreateButton("Browse Mouth Mask", true);
        browseMouthMaskBtn.button.onClick.AddListener(() => maskMouthURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseMouthMaskBtn, advancedSSSMaskSection);

        maskFaceURL = new JSONStorableUrl("Mask Face Texture", GetDefaultMaskPath("Face"), (string url) => OnMaskTextureChanged(url, "Face"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        maskFaceURL.allowFullComputerBrowse = true;
        maskFaceURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maskFaceURL);
        RegisterUrl(maskFaceURL);

        maskTorsoURL = new JSONStorableUrl("Mask Torso Texture", GetDefaultMaskPath("Torso"), (string url) => OnMaskTextureChanged(url, "Torso"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        maskTorsoURL.allowFullComputerBrowse = true;
        maskTorsoURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maskTorsoURL);
        RegisterUrl(maskTorsoURL);

        maskLimbsURL = new JSONStorableUrl("Mask Limbs Texture", GetDefaultMaskPath("Limbs"), (string url) => OnMaskTextureChanged(url, "Limbs"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        maskLimbsURL.allowFullComputerBrowse = true;
        maskLimbsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maskLimbsURL);
        RegisterUrl(maskLimbsURL);

        maskGenitalsURL = new JSONStorableUrl("Mask Genitals Texture", GetDefaultMaskPath("Genitals"), (string url) => OnMaskTextureChanged(url, "Genitals"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        maskGenitalsURL.allowFullComputerBrowse = true;
        maskGenitalsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maskGenitalsURL);
        RegisterUrl(maskGenitalsURL);

        UIDynamicButton browseFaceMaskBtn = CreateButton("Browse Face Mask", true);
        browseFaceMaskBtn.button.onClick.AddListener(() => maskFaceURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseFaceMaskBtn, advancedSSSMaskSection);

        UIDynamicButton browseTorsoMaskBtn = CreateButton("Browse Torso Mask", true);
        browseTorsoMaskBtn.button.onClick.AddListener(() => maskTorsoURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseTorsoMaskBtn, advancedSSSMaskSection);

        UIDynamicButton browseLimbsMaskBtn = CreateButton("Browse Limbs Mask", true);
        browseLimbsMaskBtn.button.onClick.AddListener(() => maskLimbsURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseLimbsMaskBtn, advancedSSSMaskSection);

        UIDynamicButton browseGenitalsMaskBtn = CreateButton("Browse Genitals Mask", true);
        browseGenitalsMaskBtn.button.onClick.AddListener(() => maskGenitalsURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseGenitalsMaskBtn, advancedSSSMaskSection);

        UIDynamicButton clearMasksBtn = CreateButton("Reset SSS Masks To Defaults", true);
        clearMasksBtn.button.onClick.AddListener(ClearAllMasks);
        AddSectionElement(masksFemaleTabControls, clearMasksBtn, advancedSSSMaskSection);

        enableTessellationJSON = new JSONStorableBool("Use Adaptive Tessellation", true, (bool val) =>
        {
            UpdateSkinMaterialParams();
        });
        enableTessellationJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(enableTessellationJSON);
        UIDynamicToggle tessellationToggle = AddSectionElement(mainTabControls, CreateToggle(enableTessellationJSON, true), mainExtraSection);

        UIDynamicToggle suppressOriginalDAZSkinDrawToggle = null;
        if (ExperimentalSkinSubdivision)
        {
            useGPUSubdivisionJSON = new JSONStorableBool("Use GPU Subdivision", true, (bool val) =>
            {
                if (!val)
                    RestoreSubdivisionSkinBufferOverrideBuffers();
                UpdateSkinMaterialParams();
            });
            useGPUSubdivisionJSON.storeType = JSONStorableParam.StoreType.Full;
            RegisterBool(useGPUSubdivisionJSON);
            UIDynamicToggle gpuSubdivisionToggle = AddSectionElement(mainTabControls, CreateToggle(useGPUSubdivisionJSON, true), mainExtraSection);

            suppressOriginalDAZSkinDrawJSON = new JSONStorableBool("Suppress Original DAZ Skin Draw", false, (bool val) =>
            {
                if (!val)
                    RestoreSubdivisionSkinBufferOverrideBuffers();
            });
            suppressOriginalDAZSkinDrawJSON.storeType = JSONStorableParam.StoreType.Full;
            RegisterBool(suppressOriginalDAZSkinDrawJSON);
            suppressOriginalDAZSkinDrawToggle = AddSectionElement(mainTabControls, CreateToggle(suppressOriginalDAZSkinDrawJSON, true), mainExtraSection);
        }

        luminanceRangeJSON = new JSONStorableFloat("SSS Luminance Range", DefaultLuminanceRange, 0f, 0.4f, true);
        luminanceRangeJSON.storeType = JSONStorableParam.StoreType.Full;
        luminanceRangeJSON.setCallbackFunction = (float val) => { UpdateSkinMaterialParams(); };
        RegisterFloat(luminanceRangeJSON);
        UIDynamicSlider luminanceRangeSlider = AddSectionElement(mainTabControls, CreateSlider(luminanceRangeJSON, true), mainExtraSection);

        Skynet.CollapsibleSection advancedTessSection = CreateCollapsibleSection("Tessellation", "Advanced_Tessellation", false, true, miscTabControls);

        UIDynamicSlider cullAngleSlider = null;
        enableTessellationCullingJSON = new JSONStorableBool("Enable Tessellation Culling", true, (bool val) =>
        {
            SetSliderInteractable(cullAngleSlider, val);
            UpdateSkinMaterialParams();
        });
        enableTessellationCullingJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterBool(enableTessellationCullingJSON);
        UIDynamicToggle tessellationCullingToggle = AddSectionElement(miscTabControls, CreateToggle(enableTessellationCullingJSON, false), advancedTessSection);

        tessCullAngleJSON = new JSONStorableFloat("Tessellation Cull Angle", 15f, 0f, 90f, true);
        tessCullAngleJSON.storeType = JSONStorableParam.StoreType.Full;
        tessCullAngleJSON.setCallbackFunction = (float val) => { UpdateSkinMaterialParams(); };
        RegisterFloat(tessCullAngleJSON);
        cullAngleSlider = CreateSlider(tessCullAngleJSON, false);
        cullAngleSlider.valueFormat = "F0";
        cullAngleSlider.slider.wholeNumbers = true;
        SetSliderInteractable(cullAngleSlider, enableTessellationCullingJSON == null || enableTessellationCullingJSON.val);
        AddSectionElement(miscTabControls, cullAngleSlider, advancedTessSection);

        Skynet.CollapsibleSection advancedMaskSection = CreateCollapsibleSection("Depth Mask", "Advanced_DepthMask", false, true, miscTabControls);

        UIDynamicToggle disableMasksToggle = null;
        UIDynamicSlider blackForegroundThresholdSlider = null;
        if (DebugTemporaryControls)
        {
            disableMasksJSON = new JSONStorableBool("Disable Masks", false);
            disableMasksJSON.storeType = JSONStorableParam.StoreType.Full;
            RegisterBool(disableMasksJSON);
            disableMasksToggle = AddSectionElement(miscTabControls, CreateToggle(disableMasksJSON, false), advancedMaskSection);

            blackForegroundThresholdJSON = new JSONStorableFloat("Black FG Threshold", DefaultBlackForegroundThreshold, 0f, 0.12f, true);
            blackForegroundThresholdJSON.storeType = JSONStorableParam.StoreType.Full;
            RegisterFloat(blackForegroundThresholdJSON);
            blackForegroundThresholdSlider = CreateSlider(blackForegroundThresholdJSON, false);
            blackForegroundThresholdSlider.valueFormat = "F3";
            AddSectionElement(miscTabControls, blackForegroundThresholdSlider, advancedMaskSection);
        }

        depthMaskDilationJSON = new JSONStorableFloat("Depth Mask Dilation", 0.20f, 0f, 1.0f, true);
        depthMaskDilationJSON.storeType = JSONStorableParam.StoreType.Full;
        RegisterFloat(depthMaskDilationJSON);
        UIDynamicSlider depthMaskDilationSlider = CreateSlider(depthMaskDilationJSON, false);
        depthMaskDilationSlider.valueFormat = "F2";
        AddSectionElement(miscTabControls, depthMaskDilationSlider, advancedMaskSection);

        Skynet.CollapsibleSection advancedTessMaskSection = CreateCollapsibleSection("Female Tess Masks", "Masks_Female_TessMasks", false, false, masksFemaleTabControls);

        // Mouth Tessellation Mask
        tessMaskMouthURL = new JSONStorableUrl("Tess Mask Mouth Texture", GetDefaultTessMaskPath("Mouth"), (string url) => OnTessMaskTextureChanged(url, "Mouth"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        tessMaskMouthURL.allowFullComputerBrowse = true;
        tessMaskMouthURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(tessMaskMouthURL);
        RegisterUrl(tessMaskMouthURL);
        UIDynamicButton browseMouthTessMaskBtn = CreateButton("Browse Mouth Tess Mask", false);
        browseMouthTessMaskBtn.button.onClick.AddListener(() => tessMaskMouthURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseMouthTessMaskBtn, advancedTessMaskSection);

        tessMaskFaceURL = new JSONStorableUrl("Tess Mask Face Texture", GetDefaultTessMaskPath("Face"), (string url) => OnTessMaskTextureChanged(url, "Face"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        tessMaskFaceURL.allowFullComputerBrowse = true;
        tessMaskFaceURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(tessMaskFaceURL);
        RegisterUrl(tessMaskFaceURL);

        tessMaskTorsoURL = new JSONStorableUrl("Tess Mask Torso Texture", GetDefaultTessMaskPath("Torso"), (string url) => OnTessMaskTextureChanged(url, "Torso"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        tessMaskTorsoURL.allowFullComputerBrowse = true;
        tessMaskTorsoURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(tessMaskTorsoURL);
        RegisterUrl(tessMaskTorsoURL);

        tessMaskLimbsURL = new JSONStorableUrl("Tess Mask Limbs Texture", GetDefaultTessMaskPath("Limbs"), (string url) => OnTessMaskTextureChanged(url, "Limbs"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        tessMaskLimbsURL.allowFullComputerBrowse = true;
        tessMaskLimbsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(tessMaskLimbsURL);
        RegisterUrl(tessMaskLimbsURL);

        tessMaskGenitalsURL = new JSONStorableUrl("Tess Mask Genitals Texture", GetDefaultTessMaskPath("Genitals"), (string url) => OnTessMaskTextureChanged(url, "Genitals"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        tessMaskGenitalsURL.allowFullComputerBrowse = true;
        tessMaskGenitalsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(tessMaskGenitalsURL);
        RegisterUrl(tessMaskGenitalsURL);

        UIDynamicButton browseFaceTessMaskBtn = CreateButton("Browse Face Tess Mask", false);
        browseFaceTessMaskBtn.button.onClick.AddListener(() => tessMaskFaceURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseFaceTessMaskBtn, advancedTessMaskSection);

        UIDynamicButton browseTorsoTessMaskBtn = CreateButton("Browse Torso Tess Mask", false);
        browseTorsoTessMaskBtn.button.onClick.AddListener(() => tessMaskTorsoURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseTorsoTessMaskBtn, advancedTessMaskSection);

        UIDynamicButton browseLimbsTessMaskBtn = CreateButton("Browse Limbs Tess Mask", false);
        browseLimbsTessMaskBtn.button.onClick.AddListener(() => tessMaskLimbsURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseLimbsTessMaskBtn, advancedTessMaskSection);

        UIDynamicButton browseGenitalsTessMaskBtn = CreateButton("Browse Genitals Tess Mask", false);
        browseGenitalsTessMaskBtn.button.onClick.AddListener(() => tessMaskGenitalsURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseGenitalsTessMaskBtn, advancedTessMaskSection);

        UIDynamicButton clearTessMasksBtn = CreateButton("Reset Tess Masks To Defaults", false);
        clearTessMasksBtn.button.onClick.AddListener(ClearAllTessMasks);
        AddSectionElement(masksFemaleTabControls, clearTessMasksBtn, advancedTessMaskSection);

        Skynet.CollapsibleSection advancedTessCullOverrideSection = CreateCollapsibleSection("Female Tess Override Masks", "Masks_Female_TessCullOverrideMasks", false, false, masksFemaleTabControls);

        // Mouth Tessellation Cull Override Mask
        tessCullOverrideMouthURL = new JSONStorableUrl("Cull Override Mouth Texture", GetDefaultTessCullOverridePath("Mouth"), (string url) => OnTessCullOverrideTextureChanged(url, "Mouth"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        tessCullOverrideMouthURL.allowFullComputerBrowse = true;
        tessCullOverrideMouthURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(tessCullOverrideMouthURL);
        RegisterUrl(tessCullOverrideMouthURL);
        UIDynamicButton browseMouthTessCullOverrideBtn = CreateButton("Browse Mouth Cull Override", false);
        browseMouthTessCullOverrideBtn.button.onClick.AddListener(() => tessCullOverrideMouthURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseMouthTessCullOverrideBtn, advancedTessCullOverrideSection);

        tessCullOverrideFaceURL = new JSONStorableUrl("Cull Override Face Texture", GetDefaultTessCullOverridePath("Face"), (string url) => OnTessCullOverrideTextureChanged(url, "Face"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        tessCullOverrideFaceURL.allowFullComputerBrowse = true;
        tessCullOverrideFaceURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(tessCullOverrideFaceURL);
        RegisterUrl(tessCullOverrideFaceURL);

        tessCullOverrideTorsoURL = new JSONStorableUrl("Cull Override Torso Texture", GetDefaultTessCullOverridePath("Torso"), (string url) => OnTessCullOverrideTextureChanged(url, "Torso"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        tessCullOverrideTorsoURL.allowFullComputerBrowse = true;
        tessCullOverrideTorsoURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(tessCullOverrideTorsoURL);
        RegisterUrl(tessCullOverrideTorsoURL);

        tessCullOverrideLimbsURL = new JSONStorableUrl("Cull Override Limbs Texture", GetDefaultTessCullOverridePath("Limbs"), (string url) => OnTessCullOverrideTextureChanged(url, "Limbs"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        tessCullOverrideLimbsURL.allowFullComputerBrowse = true;
        tessCullOverrideLimbsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(tessCullOverrideLimbsURL);
        RegisterUrl(tessCullOverrideLimbsURL);

        tessCullOverrideGenitalsURL = new JSONStorableUrl("Cull Override Genitals Texture", GetDefaultTessCullOverridePath("Genitals"), (string url) => OnTessCullOverrideTextureChanged(url, "Genitals"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetFemaleMaskTextureFolder());
        tessCullOverrideGenitalsURL.allowFullComputerBrowse = true;
        tessCullOverrideGenitalsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(tessCullOverrideGenitalsURL);
        RegisterUrl(tessCullOverrideGenitalsURL);

        UIDynamicButton browseFaceTessCullOverrideBtn = CreateButton("Browse Face Cull Override", false);
        browseFaceTessCullOverrideBtn.button.onClick.AddListener(() => tessCullOverrideFaceURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseFaceTessCullOverrideBtn, advancedTessCullOverrideSection);

        UIDynamicButton browseTorsoTessCullOverrideBtn = CreateButton("Browse Torso Cull Override", false);
        browseTorsoTessCullOverrideBtn.button.onClick.AddListener(() => tessCullOverrideTorsoURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseTorsoTessCullOverrideBtn, advancedTessCullOverrideSection);

        UIDynamicButton browseLimbsTessCullOverrideBtn = CreateButton("Browse Limbs Cull Override", false);
        browseLimbsTessCullOverrideBtn.button.onClick.AddListener(() => tessCullOverrideLimbsURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseLimbsTessCullOverrideBtn, advancedTessCullOverrideSection);

        UIDynamicButton browseGenitalsTessCullOverrideBtn = CreateButton("Browse Genitals Cull Override", false);
        browseGenitalsTessCullOverrideBtn.button.onClick.AddListener(() => tessCullOverrideGenitalsURL.FileBrowse());
        AddSectionElement(masksFemaleTabControls, browseGenitalsTessCullOverrideBtn, advancedTessCullOverrideSection);

        UIDynamicButton clearTessCullOverrideMasksBtn = CreateButton("Reset Cull Override Masks To Defaults", false);
        clearTessCullOverrideMasksBtn.button.onClick.AddListener(ClearAllTessCullOverrideMasks);
        AddSectionElement(masksFemaleTabControls, clearTessCullOverrideMasksBtn, advancedTessCullOverrideSection);

        Skynet.CollapsibleSection maleSSSMaskSection = CreateCollapsibleSection("Male SSS Masks", "Masks_Male_SSSMasks", true, false, masksMaleTabControls);

        maleMaskMouthURL = new JSONStorableUrl("Male Mask Mouth Texture", GetDefaultMaleMaskPath("Mouth"), (string url) => OnMaleMaskTextureChanged(url, "Mouth"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleMaskMouthURL.allowFullComputerBrowse = true;
        maleMaskMouthURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleMaskMouthURL);
        RegisterUrl(maleMaskMouthURL);
        UIDynamicButton browseMaleMouthMaskBtn = CreateButton("Browse Male Mouth Mask", true);
        browseMaleMouthMaskBtn.button.onClick.AddListener(() => maleMaskMouthURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleMouthMaskBtn, maleSSSMaskSection);

        maleMaskFaceURL = new JSONStorableUrl("Male Mask Face Texture", GetDefaultMaleMaskPath("Face"), (string url) => OnMaleMaskTextureChanged(url, "Face"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleMaskFaceURL.allowFullComputerBrowse = true;
        maleMaskFaceURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleMaskFaceURL);
        RegisterUrl(maleMaskFaceURL);

        maleMaskTorsoURL = new JSONStorableUrl("Male Mask Torso Texture", GetDefaultMaleMaskPath("Torso"), (string url) => OnMaleMaskTextureChanged(url, "Torso"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleMaskTorsoURL.allowFullComputerBrowse = true;
        maleMaskTorsoURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleMaskTorsoURL);
        RegisterUrl(maleMaskTorsoURL);

        maleMaskLimbsURL = new JSONStorableUrl("Male Mask Limbs Texture", GetDefaultMaleMaskPath("Limbs"), (string url) => OnMaleMaskTextureChanged(url, "Limbs"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleMaskLimbsURL.allowFullComputerBrowse = true;
        maleMaskLimbsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleMaskLimbsURL);
        RegisterUrl(maleMaskLimbsURL);

        maleMaskGenitalsURL = new JSONStorableUrl("Male Mask Genitals Texture", GetDefaultMaleMaskPath("Genitals"), (string url) => OnMaleMaskTextureChanged(url, "Genitals"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleMaskGenitalsURL.allowFullComputerBrowse = true;
        maleMaskGenitalsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleMaskGenitalsURL);
        RegisterUrl(maleMaskGenitalsURL);

        UIDynamicButton browseMaleFaceMaskBtn = CreateButton("Browse Male Face Mask", true);
        browseMaleFaceMaskBtn.button.onClick.AddListener(() => maleMaskFaceURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleFaceMaskBtn, maleSSSMaskSection);

        UIDynamicButton browseMaleTorsoMaskBtn = CreateButton("Browse Male Torso Mask", true);
        browseMaleTorsoMaskBtn.button.onClick.AddListener(() => maleMaskTorsoURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleTorsoMaskBtn, maleSSSMaskSection);

        UIDynamicButton browseMaleLimbsMaskBtn = CreateButton("Browse Male Limbs Mask", true);
        browseMaleLimbsMaskBtn.button.onClick.AddListener(() => maleMaskLimbsURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleLimbsMaskBtn, maleSSSMaskSection);

        UIDynamicButton browseMaleGenitalsMaskBtn = CreateButton("Browse Male Genitals Mask", true);
        browseMaleGenitalsMaskBtn.button.onClick.AddListener(() => maleMaskGenitalsURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleGenitalsMaskBtn, maleSSSMaskSection);

        UIDynamicButton clearMaleMasksBtn = CreateButton("Reset Male SSS Masks To Defaults", true);
        clearMaleMasksBtn.button.onClick.AddListener(ClearAllMaleMasks);
        AddSectionElement(masksMaleTabControls, clearMaleMasksBtn, maleSSSMaskSection);

        Skynet.CollapsibleSection maleTessMaskSection = CreateCollapsibleSection("Male Tess Masks", "Masks_Male_TessMasks", false, false, masksMaleTabControls);

        maleTessMaskMouthURL = new JSONStorableUrl("Male Tess Mask Mouth Texture", GetDefaultMaleTessMaskPath("Mouth"), (string url) => OnMaleTessMaskTextureChanged(url, "Mouth"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleTessMaskMouthURL.allowFullComputerBrowse = true;
        maleTessMaskMouthURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleTessMaskMouthURL);
        RegisterUrl(maleTessMaskMouthURL);
        UIDynamicButton browseMaleMouthTessMaskBtn = CreateButton("Browse Male Mouth Tess Mask", false);
        browseMaleMouthTessMaskBtn.button.onClick.AddListener(() => maleTessMaskMouthURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleMouthTessMaskBtn, maleTessMaskSection);

        maleTessMaskFaceURL = new JSONStorableUrl("Male Tess Mask Face Texture", GetDefaultMaleTessMaskPath("Face"), (string url) => OnMaleTessMaskTextureChanged(url, "Face"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleTessMaskFaceURL.allowFullComputerBrowse = true;
        maleTessMaskFaceURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleTessMaskFaceURL);
        RegisterUrl(maleTessMaskFaceURL);

        maleTessMaskTorsoURL = new JSONStorableUrl("Male Tess Mask Torso Texture", GetDefaultMaleTessMaskPath("Torso"), (string url) => OnMaleTessMaskTextureChanged(url, "Torso"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleTessMaskTorsoURL.allowFullComputerBrowse = true;
        maleTessMaskTorsoURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleTessMaskTorsoURL);
        RegisterUrl(maleTessMaskTorsoURL);

        maleTessMaskLimbsURL = new JSONStorableUrl("Male Tess Mask Limbs Texture", GetDefaultMaleTessMaskPath("Limbs"), (string url) => OnMaleTessMaskTextureChanged(url, "Limbs"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleTessMaskLimbsURL.allowFullComputerBrowse = true;
        maleTessMaskLimbsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleTessMaskLimbsURL);
        RegisterUrl(maleTessMaskLimbsURL);

        maleTessMaskGenitalsURL = new JSONStorableUrl("Male Tess Mask Genitals Texture", GetDefaultMaleTessMaskPath("Genitals"), (string url) => OnMaleTessMaskTextureChanged(url, "Genitals"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleTessMaskGenitalsURL.allowFullComputerBrowse = true;
        maleTessMaskGenitalsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleTessMaskGenitalsURL);
        RegisterUrl(maleTessMaskGenitalsURL);

        UIDynamicButton browseMaleFaceTessMaskBtn = CreateButton("Browse Male Face Tess Mask", false);
        browseMaleFaceTessMaskBtn.button.onClick.AddListener(() => maleTessMaskFaceURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleFaceTessMaskBtn, maleTessMaskSection);

        UIDynamicButton browseMaleTorsoTessMaskBtn = CreateButton("Browse Male Torso Tess Mask", false);
        browseMaleTorsoTessMaskBtn.button.onClick.AddListener(() => maleTessMaskTorsoURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleTorsoTessMaskBtn, maleTessMaskSection);

        UIDynamicButton browseMaleLimbsTessMaskBtn = CreateButton("Browse Male Limbs Tess Mask", false);
        browseMaleLimbsTessMaskBtn.button.onClick.AddListener(() => maleTessMaskLimbsURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleLimbsTessMaskBtn, maleTessMaskSection);

        UIDynamicButton browseMaleGenitalsTessMaskBtn = CreateButton("Browse Male Genitals Tess Mask", false);
        browseMaleGenitalsTessMaskBtn.button.onClick.AddListener(() => maleTessMaskGenitalsURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleGenitalsTessMaskBtn, maleTessMaskSection);

        UIDynamicButton clearMaleTessMasksBtn = CreateButton("Reset Male Tess Masks To Defaults", false);
        clearMaleTessMasksBtn.button.onClick.AddListener(ClearAllMaleTessMasks);
        AddSectionElement(masksMaleTabControls, clearMaleTessMasksBtn, maleTessMaskSection);

        Skynet.CollapsibleSection maleTessCullOverrideSection = CreateCollapsibleSection("Male Tess Override Masks", "Masks_Male_TessCullOverrideMasks", false, false, masksMaleTabControls);

        maleTessCullOverrideMouthURL = new JSONStorableUrl("Male Cull Override Mouth Texture", GetDefaultMaleTessCullOverridePath("Mouth"), (string url) => OnMaleTessCullOverrideTextureChanged(url, "Mouth"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleTessCullOverrideMouthURL.allowFullComputerBrowse = true;
        maleTessCullOverrideMouthURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleTessCullOverrideMouthURL);
        RegisterUrl(maleTessCullOverrideMouthURL);
        UIDynamicButton browseMaleMouthTessCullOverrideBtn = CreateButton("Browse Male Mouth Cull Override", false);
        browseMaleMouthTessCullOverrideBtn.button.onClick.AddListener(() => maleTessCullOverrideMouthURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleMouthTessCullOverrideBtn, maleTessCullOverrideSection);

        maleTessCullOverrideFaceURL = new JSONStorableUrl("Male Cull Override Face Texture", GetDefaultMaleTessCullOverridePath("Face"), (string url) => OnMaleTessCullOverrideTextureChanged(url, "Face"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleTessCullOverrideFaceURL.allowFullComputerBrowse = true;
        maleTessCullOverrideFaceURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleTessCullOverrideFaceURL);
        RegisterUrl(maleTessCullOverrideFaceURL);

        maleTessCullOverrideTorsoURL = new JSONStorableUrl("Male Cull Override Torso Texture", GetDefaultMaleTessCullOverridePath("Torso"), (string url) => OnMaleTessCullOverrideTextureChanged(url, "Torso"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleTessCullOverrideTorsoURL.allowFullComputerBrowse = true;
        maleTessCullOverrideTorsoURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleTessCullOverrideTorsoURL);
        RegisterUrl(maleTessCullOverrideTorsoURL);

        maleTessCullOverrideLimbsURL = new JSONStorableUrl("Male Cull Override Limbs Texture", GetDefaultMaleTessCullOverridePath("Limbs"), (string url) => OnMaleTessCullOverrideTextureChanged(url, "Limbs"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleTessCullOverrideLimbsURL.allowFullComputerBrowse = true;
        maleTessCullOverrideLimbsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleTessCullOverrideLimbsURL);
        RegisterUrl(maleTessCullOverrideLimbsURL);

        maleTessCullOverrideGenitalsURL = new JSONStorableUrl("Male Cull Override Genitals Texture", GetDefaultMaleTessCullOverridePath("Genitals"), (string url) => OnMaleTessCullOverrideTextureChanged(url, "Genitals"), "jpg|jpeg|png|tif|tiff|tga|bmp", GetMaleMaskTextureFolder());
        maleTessCullOverrideGenitalsURL.allowFullComputerBrowse = true;
        maleTessCullOverrideGenitalsURL.allowBrowseAboveSuggestedPath = true;
        ConfigureTextureUrlBrowse(maleTessCullOverrideGenitalsURL);
        RegisterUrl(maleTessCullOverrideGenitalsURL);

        UIDynamicButton browseMaleFaceTessCullOverrideBtn = CreateButton("Browse Male Face Cull Override", false);
        browseMaleFaceTessCullOverrideBtn.button.onClick.AddListener(() => maleTessCullOverrideFaceURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleFaceTessCullOverrideBtn, maleTessCullOverrideSection);

        UIDynamicButton browseMaleTorsoTessCullOverrideBtn = CreateButton("Browse Male Torso Cull Override", false);
        browseMaleTorsoTessCullOverrideBtn.button.onClick.AddListener(() => maleTessCullOverrideTorsoURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleTorsoTessCullOverrideBtn, maleTessCullOverrideSection);

        UIDynamicButton browseMaleLimbsTessCullOverrideBtn = CreateButton("Browse Male Limbs Cull Override", false);
        browseMaleLimbsTessCullOverrideBtn.button.onClick.AddListener(() => maleTessCullOverrideLimbsURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleLimbsTessCullOverrideBtn, maleTessCullOverrideSection);

        UIDynamicButton browseMaleGenitalsTessCullOverrideBtn = CreateButton("Browse Male Genitals Cull Override", false);
        browseMaleGenitalsTessCullOverrideBtn.button.onClick.AddListener(() => maleTessCullOverrideGenitalsURL.FileBrowse());
        AddSectionElement(masksMaleTabControls, browseMaleGenitalsTessCullOverrideBtn, maleTessCullOverrideSection);

        UIDynamicButton clearMaleTessCullOverrideMasksBtn = CreateButton("Reset Male Cull Override Masks To Defaults", false);
        clearMaleTessCullOverrideMasksBtn.button.onClick.AddListener(ClearAllMaleTessCullOverrideMasks);
        AddSectionElement(masksMaleTabControls, clearMaleTessCullOverrideMasksBtn, maleTessCullOverrideSection);

        Skynet.ToolTipManager.AddTooltip(browseMaleFaceMaskBtn, "Select the male grayscale SSS attenuation texture used for face materials. White keeps SSS, black removes it.");
        Skynet.ToolTipManager.AddTooltip(browseMaleMouthMaskBtn, "Select the male grayscale SSS attenuation texture used for mouth materials. Defaults to the shared Inclusion texture.");
        Skynet.ToolTipManager.AddTooltip(browseMaleTorsoMaskBtn, "Select the male grayscale SSS attenuation texture used for torso materials. White keeps SSS, black removes it.");
        Skynet.ToolTipManager.AddTooltip(browseMaleLimbsMaskBtn, "Select the male grayscale SSS attenuation texture used for limb materials. Defaults to the shared Inclusion texture.");
        Skynet.ToolTipManager.AddTooltip(browseMaleGenitalsMaskBtn, "Select the male grayscale SSS attenuation texture used for genital materials. Defaults to the shared Inclusion texture.");
        Skynet.ToolTipManager.AddTooltip(clearMaleMasksBtn, "Restore male SSS masks to faceSSS, torsoSSS, and the shared Inclusion defaults.");
        Skynet.ToolTipManager.AddTooltip(browseMaleFaceTessMaskBtn, "Select the male grayscale tessellation attenuation texture used for face materials.");
        Skynet.ToolTipManager.AddTooltip(browseMaleMouthTessMaskBtn, "Select the male grayscale tessellation attenuation texture used for mouth materials. Defaults to the shared Inclusion texture.");
        Skynet.ToolTipManager.AddTooltip(browseMaleTorsoTessMaskBtn, "Select the male grayscale tessellation attenuation texture used for torso materials.");
        Skynet.ToolTipManager.AddTooltip(browseMaleLimbsTessMaskBtn, "Select the male grayscale tessellation attenuation texture used for limb materials. Defaults to the shared Inclusion texture.");
        Skynet.ToolTipManager.AddTooltip(browseMaleGenitalsTessMaskBtn, "Select the male grayscale tessellation attenuation texture used for genital materials. Defaults to the shared Inclusion texture.");
        Skynet.ToolTipManager.AddTooltip(clearMaleTessMasksBtn, "Restore male tessellation masks to faceT, torsoT, and the shared Inclusion defaults.");
        Skynet.ToolTipManager.AddTooltip(browseMaleFaceTessCullOverrideBtn, "Select the male tessellation cull override texture used for face materials. Defaults to the shared Exclusion texture.");
        Skynet.ToolTipManager.AddTooltip(browseMaleMouthTessCullOverrideBtn, "Select the male tessellation cull override texture used for mouth materials. Defaults to the shared Exclusion texture.");
        Skynet.ToolTipManager.AddTooltip(browseMaleTorsoTessCullOverrideBtn, "Select the male tessellation cull override texture used for torso materials. Defaults to the shared Exclusion texture.");
        Skynet.ToolTipManager.AddTooltip(browseMaleLimbsTessCullOverrideBtn, "Select the male tessellation cull override texture used for limb materials. Defaults to the shared Exclusion texture.");
        Skynet.ToolTipManager.AddTooltip(browseMaleGenitalsTessCullOverrideBtn, "Select the male tessellation cull override texture used for genital materials. Defaults to the shared Exclusion texture.");
        Skynet.ToolTipManager.AddTooltip(clearMaleTessCullOverrideMasksBtn, "Restore all male tessellation cull override textures to the shared Exclusion default.");

        Skynet.CollapsibleSection advancedCameraSection = CreateCollapsibleSection("Render & View Mode", "Advanced_CameraDebug", true, true, miscTabControls);
        
        cameraChooserJSON = new JSONStorableStringChooser("Target Camera", new List<string>(), "Auto-Detect", "Target Camera");
        cameraChooserJSON.storeType = JSONStorableParam.StoreType.Full;
        cameraChooserJSON.setCallbackFunction = (string val) => 
        { 
            RefreshCameraList();
            ResolveSelectedCamera(true);
        };
        RegisterStringChooser(cameraChooserJSON);
        UIDynamicPopup cameraPopup = AddSectionElement(miscTabControls, CreateScrollablePopup(cameraChooserJSON, true), advancedCameraSection);
        
        List<string> debugViews = new List<string>();
        debugViews.Add("Composite");
        debugViews.Add("Stencil");
        debugViews.Add("DepthMask");
        debugViews.Add("Wireframe");
        if (DebugDepth)
        {
            debugViews.Add(DebugViewSceneDepth);
            debugViews.Add(DebugViewSkinDepth);
        }
        if (ExperimentalSkinSubdivision)
            debugViews.Add(DebugViewSubdivision);
        debugViewJSON = new JSONStorableStringChooser("View Mode", debugViews, "Composite", "View Mode");
        debugViewJSON.setCallbackFunction = (string val) => { OnDebugViewChanged(val); };
        RegisterStringChooser(debugViewJSON);
        UIDynamicPopup debugPopup = AddSectionElement(miscTabControls, CreateScrollablePopup(debugViewJSON, true), advancedCameraSection);

        Skynet.CollapsibleSection advancedTooltipsSection = CreateCollapsibleSection("Tooltips", "Advanced_Tooltips", true, false, miscTabControls);
        UIDynamicToggle tooltipsToggle = AddSectionElement(miscTabControls, CreateToggle(Skynet.ToolTipManager.GetEnabledStorable(this), true), advancedTooltipsSection);
        
        Skynet.ToolTipManager.AddTooltip(enableToggle, "Master toggle for subsurface scattering effect, Custom shading & Tessellation.");
        Skynet.ToolTipManager.AddTooltip(ignoreMaleAtomsToggle, "Prevents SkinSSS from applying to male Person atoms. Male atom toggles in the list will be disabled.");
        Skynet.ToolTipManager.AddTooltip(ignoreFemaleMouthAreaToggle, "Prevents SkinSSS from applying to female teeth, gums, and tongue materials. Useful when using custom teeth & gums as clothing items.");
        Skynet.ToolTipManager.AddTooltip(ignoreMaleMouthAreaToggle, "Prevents SkinSSS from applying to male teeth, gums, and tongue materials. Useful when using custom teeth & gums as clothing items.");
        Skynet.ToolTipManager.AddTooltip(ignoreMaleHeadAreaToggle, "Prevents SkinSSS from applying to male head, face, nostrils, lips, ears, and inner mouth materials for Embody plugin's hide geometry feature compatibility.");
        if (refreshPersonsButton != null)
            Skynet.ToolTipManager.AddTooltip(refreshPersonsButton, "Refreshes the list of Person atoms. Person atoms are also monitored automatically as they are added or removed from the scene.");
        Skynet.ToolTipManager.AddTooltip(scalerSlider, "Controls the scatter radius - higher values spread light further through skin (might cause artifacts at extreme values)");
        Skynet.ToolTipManager.AddTooltip(blurSamplesSlider, "SSS Approximation kernel Iterations. Higher values reduce repeating patterns at large SSS scales but cost more performance.");
        Skynet.ToolTipManager.AddTooltip(useBlurDenoiserToggle, "Enables the post-blur SSS denoiser pass. Disable it to bypass denoising entirely and save performance.");
        Skynet.ToolTipManager.AddTooltip(blurBilateralSlider, "Post-blur SSS denoiser strength. Higher values smooth SSS noise more aggressively but cost more performance & softens skin details.");
        Skynet.ToolTipManager.AddTooltip(colorPicker, "Base subsurface scattering color (warm red/orange typical for skin)");
        Skynet.ToolTipManager.AddTooltip(falloffPicker, "Secondary SSS color that is applied with a smoother gradient.");
        Skynet.ToolTipManager.AddTooltip(sssBlendSlider, "SSS Effect Blend Strength. \n0 = no SSS contribution on skin. \n1 = full SSS contribution on skin.");
        Skynet.ToolTipManager.AddTooltip(enableTranslucencyToggle, "Enables or disables the extra HDRP-style direct transmission contribution. Disabled keeps VaM's original direct scatter curve.");
        Skynet.ToolTipManager.AddTooltip(translucencyWrapSlider, "Translucency light color wrap towards shadows.");
        Skynet.ToolTipManager.AddTooltip(translucencyScalerSlider, "Tranlucency light transmission multiplier.");
        Skynet.ToolTipManager.AddTooltip(translucencyPicker, "Tint used by the translucency term.");
        Skynet.ToolTipManager.AddTooltip(luminanceRangeSlider, "Luminance range which SSS effect isn't applied to. \nUseful for preserving features like eyebrows, scalp or tattoos. \nFor Dark skin tones use around 0.10. \nFor Light skin tones use around 0.20.");
        Skynet.ToolTipManager.AddTooltip(ggxToggle, "Switch from vam-native blinn-phong reflectance model to GGX reflectance model for more physically accurate specular highlights. (similar to what blender uses for specular shading)");
        if (disableMasksToggle != null)
            Skynet.ToolTipManager.AddTooltip(disableMasksToggle, "Temporary debug toggle. Applies SSS across the full render texture by bypassing stencil, paint, and depth masks.");
        if (blackForegroundThresholdSlider != null)
            Skynet.ToolTipManager.AddTooltip(blackForegroundThresholdSlider, "Temporary debug slider for foreground clothing black-triangle rejection. 0 disables the color threshold and preserves darker shadowed skin; higher values reject more black clothing contamination.");
        Skynet.ToolTipManager.AddTooltip(depthMaskDilationSlider, "Grows the depth mask edge boundaries to help prevent metallic clothing light from bleeding through skin.");
        Skynet.ToolTipManager.AddTooltip(cameraPopup, "Select which camera to apply the SSS effect to. \nAuto-Detect will render to all currently active cameras in scene including VR cameras & Screenshot cameras. (Auto-Detect is recommended for general use)");
        string debugViewTooltip = "View modes: \nComposite: Final SSS Render. \nStencil: Primary Stencil Mask pass. \nDepthMask: Secondary Depth Mask pass. \nWireframe: Tessellation visualization.";
        if (DebugDepth)
            debugViewTooltip += " \nScene Depth: Raw camera depth. \nSkin Depth: Skin-only depth captured for SSS occlusion.";
        if (ExperimentalSkinSubdivision)
            debugViewTooltip += " \nSubdivision: Debugs the Catmull-Clark subdivided skin buffer through the wireframe overlay path.";
        Skynet.ToolTipManager.AddTooltip(debugPopup, debugViewTooltip);
        if (ExperimentalSkinSubdivision && suppressOriginalDAZSkinDrawToggle != null)
            Skynet.ToolTipManager.AddTooltip(suppressOriginalDAZSkinDrawToggle, "Experimental GPU subdivision optimization. Disables DAZSkinV2's original draw for SkinSSS material slots after the replacement subdivided draw is active, while keeping non-skin material slots rendered by DAZ.");
        Skynet.ToolTipManager.AddTooltip(useDetailMapsToggle, "Turns the shared detail normal texture effect on or off for skin materials.");
        Skynet.ToolTipManager.AddTooltip(detailNormalBlendSlider, "Blends the selected detail normal map into the base bump map before diffuse and specular bumpiness are applied.");
        Skynet.ToolTipManager.AddTooltip(detailNormalStrengthSlider, "Scales detail normal intensity before it is blended into the base bump map.");
        Skynet.ToolTipManager.AddTooltip(detailNormalTilingSlider, "Repeats detail normal UVs across skin regions. Higher values for finer & smaller details.");
        Skynet.ToolTipManager.AddTooltip(detailNormalFlipYToggle, "Flips the detail normal green/Y channel for DirectX-style normal maps, Unity uses OpenGL so generally you won't need to enable this.");
        Skynet.ToolTipManager.AddTooltip(browseDetailNormalBtn, "Load custom Normal Detail Texture.");
        Skynet.ToolTipManager.AddTooltip(clearDetailNormalsBtn, "Restore default Normal Detail Texture.");
        Skynet.ToolTipManager.AddTooltip(tooltipsToggle, "Enables or disables UI tooltips across the plugin.");
        Skynet.ToolTipManager.AddTooltip(tessellationToggle, "Turns tessellation on or off. Adaptive tessellation is a feature that dynamically increases the mesh resolution of the skin but only at borders where blocky geometry is most apparent, saving performance while keeping quality unchanged.");
        Skynet.ToolTipManager.AddTooltip(tessellationCullingToggle, "Enables view angle tessellation culling. Disable to tessellate skin uniformly with a slight increase in performance cost.");
        Skynet.ToolTipManager.AddTooltip(cullAngleSlider, "Lower values focus tessellation on skin borders to save performance. \nHigher Values apply tessellation more broadly across the skin surface but increase GPU cost. \nSelect Wireframe View mode to see the effect in action while tuning it.");
        Skynet.ToolTipManager.AddTooltip(browseFaceMaskBtn, "Select the grayscale SSS attenuation texture used for face materials. White keeps SSS, black removes it.");
        Skynet.ToolTipManager.AddTooltip(browseMouthMaskBtn, "Select the grayscale SSS attenuation texture used for mouth materials. White keeps SSS, black removes it.");
        Skynet.ToolTipManager.AddTooltip(browseTorsoMaskBtn, "Select the grayscale SSS attenuation texture used for torso materials. White keeps SSS, black removes it.");
        Skynet.ToolTipManager.AddTooltip(browseLimbsMaskBtn, "Select the grayscale SSS attenuation texture used for limb materials. White keeps SSS, black removes it.");
        Skynet.ToolTipManager.AddTooltip(browseGenitalsMaskBtn, "Select the grayscale SSS attenuation texture used for genital materials. White keeps SSS, black removes it.");
        Skynet.ToolTipManager.AddTooltip(clearMasksBtn, "Restore all SSS mask textures to the plugin's default region SSS masks.");
        Skynet.ToolTipManager.AddTooltip(browseFaceTessMaskBtn, "Select the grayscale tessellation attenuation texture used for face materials. White is max tessellation instensity, black is no tessellation.");
        Skynet.ToolTipManager.AddTooltip(browseMouthTessMaskBtn, "Select the grayscale tessellation attenuation texture used for mouth materials. White is max tessellation instensity, black is no tessellation.");
        Skynet.ToolTipManager.AddTooltip(browseTorsoTessMaskBtn, "Select the grayscale tessellation attenuation texture used for torso materials. White is max tessellation instensity, black is no tessellation.");
        Skynet.ToolTipManager.AddTooltip(browseLimbsTessMaskBtn, "Select the grayscale tessellation attenuation texture used for limb materials. White is max tessellation instensity, black is no tessellation.");
        Skynet.ToolTipManager.AddTooltip(browseGenitalsTessMaskBtn, "Select the grayscale tessellation attenuation texture used for genital materials. White is max tessellation instensity, black is no tessellation.");
        Skynet.ToolTipManager.AddTooltip(clearTessMasksBtn, "Restore all tessellation mask textures to the plugin's default region masks.");
        Skynet.ToolTipManager.AddTooltip(browseFaceTessCullOverrideBtn, "blend between primary tessellation intensity and culled tessellation instensity based on the white areas of this texture. White = give full control of tessellation to tessellation mask textures, black = ignore tessellation mask textures and fully cull tessellation based on camera angle.");
        Skynet.ToolTipManager.AddTooltip(browseMouthTessCullOverrideBtn, "blend between primary tessellation intensity and culled tessellation instensity based on the white areas of this texture for mouth materials. White = give full control of tessellation to tessellation mask textures, black = ignore tessellation mask textures and fully cull tessellation based on camera angle.");
        Skynet.ToolTipManager.AddTooltip(browseTorsoTessCullOverrideBtn, "blend between primary tessellation intensity and culled tessellation instensity based on the white areas of this texture. White = give full control of tessellation to tessellation mask textures, black = ignore tessellation mask textures and fully cull tessellation based on camera angle.");
        Skynet.ToolTipManager.AddTooltip(browseLimbsTessCullOverrideBtn, "blend between primary tessellation intensity and culled tessellation instensity based on the white areas of this texture. White = give full control of tessellation to tessellation mask textures, black = ignore tessellation mask textures and fully cull tessellation based on camera angle.");
        Skynet.ToolTipManager.AddTooltip(browseGenitalsTessCullOverrideBtn, "blend between primary tessellation intensity and culled tessellation instensity based on the white areas of this texture. White = give full control of tessellation to tessellation mask textures, black = ignore tessellation mask textures and fully cull tessellation based on camera angle.");
        Skynet.ToolTipManager.AddTooltip(clearTessCullOverrideMasksBtn, "Restore all tessellation cull override textures to the plugin's default OT region masks.");

        SetActiveTab(TopTabMain);
    }

    private IEnumerator DelayedInitialSectionStateApply()
    {
        yield return new WaitForSeconds(0.2f);

        ApplyInitialCollapsibleStates();
        SetActiveTab(TopTabMain);
    }

    private void ApplyInitialCollapsibleStates()
    {
        if (collapsibleSections == null)
            return;

        for (int i = 0; i < collapsibleSections.Count; i++)
        {
            if (collapsibleSections[i] != null)
                collapsibleSections[i].ApplyInitialState();
        }
    }

    Skynet.CollapsibleSection CreateCollapsibleSection(string title, bool rightSide, bool startExpanded, List<UIDynamic> controlsList)
    {
        return CreateCollapsibleSection(title, title, rightSide, startExpanded, controlsList);
    }

    Skynet.CollapsibleSection CreateCollapsibleSection(string title, string sectionId, bool rightSide, bool startExpanded, List<UIDynamic> controlsList)
    {
        Skynet.CollapsibleSection section = new Skynet.CollapsibleSection(this, title, sectionId, rightSide, startExpanded, uiFont, 50f, controlsList);
        collapsibleSections.Add(section);
        return section;
    }

    T AddSectionElement<T>(List<UIDynamic> controlsList, T control, Skynet.CollapsibleSection section) where T : UIDynamic
    {
        if (control != null)
        {
            if (controlsList != null)
                controlsList.Add(control);
            if (section != null)
                section.AddElement(control);
        }

        return control;
    }

    private void RegisterAtomCallbacks()
    {
        if (atomCallbacksRegistered || SuperController.singleton == null)
            return;

        SuperController.singleton.onAtomAddedHandlers += OnAtomAdded;
        SuperController.singleton.onAtomRemovedHandlers += OnAtomRemoved;
        RegisterPersonAtomRenameTracking();
        atomCallbacksRegistered = true;
    }

    private void UnregisterAtomCallbacks()
    {
        if (!atomCallbacksRegistered || SuperController.singleton == null)
            return;

        SuperController.singleton.onAtomAddedHandlers -= OnAtomAdded;
        SuperController.singleton.onAtomRemovedHandlers -= OnAtomRemoved;
        UnregisterPersonAtomRenameTracking();
        atomCallbacksRegistered = false;
    }

    private void OnAtomAdded(Atom atom)
    {
        if (!IsPersonAtom(atom))
            return;

        PersonSkinTarget target = AddOrRefreshPersonTarget(atom);
        if (enableSSSJSON != null && enableSSSJSON.val && assetsReady)
            StartPersonTargetApplyWhenReady(target);
        else
            QueueInitializationRecovery();
    }

    private void OnAtomRemoved(Atom atom)
    {
        if (!IsPersonAtom(atom))
            return;

        RemovePersonTarget(atom, true);
    }

    private bool IsPersonAtom(Atom atom)
    {
        return atom != null && atom.type == "Person";
    }

    private string GetAtomKey(Atom atom)
    {
        return atom != null ? atom.name : string.Empty;
    }

    private DAZCharacterSelector ResolvePersonCharacterSelector(Atom atom)
    {
        if (atom == null)
            return null;

        DAZCharacterSelector selector = atom.GetStorableByID("geometry") as DAZCharacterSelector;
        if (selector == null)
            selector = atom.GetComponentInChildren<DAZCharacterSelector>();

        return selector;
    }

    private bool IsMalePersonAtom(Atom atom)
    {
        DAZCharacterSelector selector = ResolvePersonCharacterSelector(atom);
        if (selector == null)
            return false;

        DAZCharacter selectedCharacter = selector.selectedCharacter;
        if (selectedCharacter != null)
            return selectedCharacter.isMale;

        return selector.gender == DAZCharacterSelector.Gender.Male;
    }

    private bool ShouldIgnoreMaleAtoms()
    {
        return ignoreMaleAtomsJSON != null && ignoreMaleAtomsJSON.val;
    }

    private bool ShouldIgnoreMouthArea(PersonSkinTarget target)
    {
        if (target != null && target.isMale)
            return ignoreMaleMouthAreaJSON != null && ignoreMaleMouthAreaJSON.val;

        return ignoreFemaleMouthAreaJSON != null && ignoreFemaleMouthAreaJSON.val;
    }

    private bool ShouldIgnoreMaleHeadArea(PersonSkinTarget target)
    {
        return target != null && target.isMale && ignoreMaleHeadAreaJSON != null && ignoreMaleHeadAreaJSON.val;
    }

    private void RefreshPersonTargetMaleState(PersonSkinTarget target)
    {
        if (target == null)
            return;

        target.isMale = IsMalePersonAtom(target.atom);
    }

    private bool IsPersonTargetIgnored(PersonSkinTarget target)
    {
        return target != null && target.isMale && ShouldIgnoreMaleAtoms();
    }

    private void ClearAllSkinMaterialClassificationCaches()
    {
        if (personTargets == null)
            return;

        for (int i = 0; i < personTargets.Count; i++)
            ClearSkinMaterialClassificationCache(personTargets[i]);
    }

    private void ReapplySkinShadersForMaterialEligibilityChange()
    {
        ClearAllSkinMaterialClassificationCaches();

        if (enableSSSJSON != null && enableSSSJSON.val && assetsReady)
        {
            RestoreOriginalShaders();
            ApplySkinShaders();
        }

        UpdateEffectState();
    }

    private void SetPersonTargetToggleInteractable(PersonSkinTarget target, bool interactable)
    {
        if (target != null && target.toggle != null && target.toggle.toggle != null)
            target.toggle.toggle.interactable = interactable;
    }

    private bool ForcePersonTargetDisabled(PersonSkinTarget target, bool restore)
    {
        if (target == null)
            return false;

        bool changed = target.selected || target.shadersApplied || target.applyWhenReadyCoroutine != null;
        target.selected = false;
        if (!string.IsNullOrEmpty(target.atomKey) && savedPersonSelections != null)
            savedPersonSelections[target.atomKey] = false;
        if (target.selectedJSON != null)
            target.selectedJSON.valNoCallback = false;

        StopPersonTargetApplyWhenReady(target);
        if (restore)
            RestoreOriginalShaders(target);

        return changed;
    }

    private bool ApplyPersonTargetIgnoreState(PersonSkinTarget target, bool restore)
    {
        if (target == null)
            return false;

        RefreshPersonTargetMaleState(target);
        bool ignored = IsPersonTargetIgnored(target);
        SetPersonTargetToggleInteractable(target, !ignored);

        if (ignored)
            return ForcePersonTargetDisabled(target, restore);

        if (target.selectedJSON != null)
            target.selectedJSON.valNoCallback = target.selected;

        return false;
    }

    private void ApplyIgnoreMaleAtomsToPersonTargets(bool restore)
    {
        if (personTargets == null)
            return;

        bool changed = false;
        for (int i = 0; i < personTargets.Count; i++)
        {
            if (ApplyPersonTargetIgnoreState(personTargets[i], restore))
                changed = true;
        }

        if (changed)
        {
            PruneSkinSubdivisionCaches();
            UpdateEffectState();
        }

        RefreshPersonTargetToggleLabels();
    }

    private PersonSkinTarget FindPersonTarget(Atom atom)
    {
        if (personTargets == null || atom == null)
            return null;

        for (int i = 0; i < personTargets.Count; i++)
        {
            if (personTargets[i] != null && personTargets[i].atom == atom)
                return personTargets[i];
        }

        return null;
    }

    private PersonSkinTarget FindPersonTargetByKey(string atomKey)
    {
        if (personTargets == null || string.IsNullOrEmpty(atomKey))
            return null;

        for (int i = 0; i < personTargets.Count; i++)
        {
            if (personTargets[i] != null && personTargets[i].atomKey == atomKey)
                return personTargets[i];
        }

        return null;
    }

    private PersonSkinTarget AddOrRefreshPersonTarget(Atom atom)
    {
        if (!IsPersonAtom(atom))
            return null;

        string atomKey = GetAtomKey(atom);
        PersonSkinTarget target = FindPersonTarget(atom);
        if (target == null)
            target = FindPersonTargetByKey(atomKey);

        if (target == null)
        {
            target = new PersonSkinTarget();
            target.atom = atom;
            target.atomKey = atomKey;
            RefreshPersonTargetMaleState(target);
            target.selected = !savedPersonSelections.ContainsKey(atomKey) || savedPersonSelections[atomKey];
            ApplyPersonTargetIgnoreState(target, true);
            personTargets.Add(target);
            if (managerPersonSection != null && managerTabControls != null)
                CreatePersonTargetToggle(target);
        }
        else
        {
            target.atom = atom;
            target.atomKey = atomKey;
            RefreshPersonTargetMaleState(target);
            ApplySavedSelectionToTarget(target);
            ApplyPersonTargetIgnoreState(target, true);
            if (target.toggle == null && managerPersonSection != null && managerTabControls != null)
                CreatePersonTargetToggle(target);
            else
                UpdatePersonTargetToggleState(target);
        }

        ResolveSkin(target);
        WatchPersonSkinSelection(atom);
        return target;
    }

    private void ApplySavedSelectionToTarget(PersonSkinTarget target)
    {
        if (target == null || string.IsNullOrEmpty(target.atomKey) || savedPersonSelections == null)
            return;
        if (!savedPersonSelections.ContainsKey(target.atomKey))
            return;

        bool wasSelected = target.selected;
        target.selected = savedPersonSelections[target.atomKey];
        if (target.selectedJSON != null)
            target.selectedJSON.valNoCallback = target.selected;

        if (wasSelected && !target.selected)
            RestoreOriginalShaders(target);
    }

    private void CreatePersonTargetToggle(PersonSkinTarget target)
    {
        if (target == null)
            return;

        string label = GetPersonTargetLabel(target);
        target.selectedJSON = new JSONStorableBool(label, target.selected);
        target.selectedJSON.setCallbackFunction = (bool val) =>
        {
            if (val)
            {
                RefreshPersonTargetMaleState(target);
                if (IsPersonTargetIgnored(target))
                {
                    ForcePersonTargetDisabled(target, true);
                    PruneSkinSubdivisionCaches();
                    UpdateEffectState();
                    return;
                }
            }

            target.selected = val;
            if (!string.IsNullOrEmpty(target.atomKey))
                savedPersonSelections[target.atomKey] = val;

            if (val)
            {
                if (enableSSSJSON != null && enableSSSJSON.val && assetsReady)
                    StartPersonTargetApplyWhenReady(target);
            }
            else
            {
                StopPersonTargetApplyWhenReady(target);
                RestoreOriginalShaders(target);
                PruneSkinSubdivisionCaches();
            }

            UpdateEffectState();
        };

        target.toggle = AddSectionElement(managerTabControls, CreateToggle(target.selectedJSON, false), managerPersonSection);
        UpdatePersonTargetToggleState(target);
        if (managerPersonSection != null)
            managerPersonSection.RefreshVisibility();
    }

    private string GetPersonTargetLabel(PersonSkinTarget target)
    {
        string atomKey = target != null && !string.IsNullOrEmpty(target.atomKey) ? target.atomKey : "Person";
        return "Apply to " + atomKey;
    }

    private void UpdatePersonTargetToggleLabel(PersonSkinTarget target)
    {
        if (target == null || target.selectedJSON == null)
            return;

        string label = GetPersonTargetLabel(target);
        target.selectedJSON.name = label;
        if (target.toggle != null)
        {
            target.toggle.label = label;
            if (target.toggle.labelText != null)
                target.toggle.labelText.text = label;
        }
    }

    private void UpdatePersonTargetToggleState(PersonSkinTarget target)
    {
        if (target == null)
            return;

        UpdatePersonTargetToggleLabel(target);
        if (target.selectedJSON != null)
            target.selectedJSON.valNoCallback = target.selected;
        SetPersonTargetToggleInteractable(target, !IsPersonTargetIgnored(target));
    }

    private void RefreshPersonTargetToggleLabels()
    {
        if (personTargets == null)
            return;

        for (int i = 0; i < personTargets.Count; i++)
            UpdatePersonTargetToggleState(personTargets[i]);

        if (managerPersonSection != null)
            managerPersonSection.RefreshVisibility();
    }

    private void RemovePersonTarget(Atom atom, bool restore)
    {
        if (personTargets == null || atom == null)
            return;

        for (int i = personTargets.Count - 1; i >= 0; i--)
        {
            PersonSkinTarget target = personTargets[i];
            if (target == null || target.atom != atom)
                continue;

            RemovePersonTargetAt(i, restore);
        }
    }

    private void RemovePersonTargetAt(int index, bool restore)
    {
        if (personTargets == null || index < 0 || index >= personTargets.Count)
            return;

        PersonSkinTarget target = personTargets[index];
        if (target != null)
        {
            StopPersonTargetApplyWhenReady(target);

            RemovePersonSkinSelection(target.atom);

            if (restore)
                RestoreOriginalShaders(target);

            if (!string.IsNullOrEmpty(target.atomKey))
                savedPersonSelections[target.atomKey] = target.selected;

            if (target.toggle != null)
            {
                if (managerTabControls != null)
                    managerTabControls.Remove(target.toggle);
                RemoveToggle(target.toggle);
                target.toggle = null;
            }
        }

        personTargets.RemoveAt(index);
        PruneSkinSubdivisionCaches();
        if (managerPersonSection != null)
            managerPersonSection.RefreshVisibility();
    }

    private void RefreshPersonTargets()
    {
        if (personTargets == null)
            personTargets = new List<PersonSkinTarget>(4);
        if (savedPersonSelections == null)
            savedPersonSelections = new Dictionary<string, bool>();

        List<Atom> atoms = SuperController.singleton != null ? SuperController.singleton.GetAtoms() : null;
        for (int i = personTargets.Count - 1; i >= 0; i--)
        {
            PersonSkinTarget target = personTargets[i];
            bool stillPresent = target != null && target.atom != null && IsPersonAtom(target.atom) && atoms != null && atoms.Contains(target.atom);
            if (!stillPresent)
                RemovePersonTargetAt(i, true);
        }

        if (atoms == null)
            return;

        for (int i = 0; i < atoms.Count; i++)
        {
            Atom atom = atoms[i];
            if (IsPersonAtom(atom))
                AddOrRefreshPersonTarget(atom);
        }

        ApplyIgnoreMaleAtomsToPersonTargets(true);
    }

    private void ClearPersonTargets(bool restore)
    {
        if (personTargets == null)
            return;

        for (int i = personTargets.Count - 1; i >= 0; i--)
            RemovePersonTargetAt(i, restore);

        ClearPersonSkinSelections();
    }

    private bool HasPendingSelectedPersonTargets()
    {
        if (personTargets == null)
            return false;

        for (int i = 0; i < personTargets.Count; i++)
        {
            PersonSkinTarget target = personTargets[i];
            if (target != null && target.selected && !IsPersonTargetIgnored(target) && target.skin == null && target.atom != null)
                return true;
        }

        return false;
    }

    private void StartPersonTargetApplyWhenReady(PersonSkinTarget target)
    {
        if (target == null || !target.selected)
            return;

        if (ApplyPersonTargetIgnoreState(target, true))
        {
            PruneSkinSubdivisionCaches();
            UpdateEffectState();
        }
        if (!target.selected || IsPersonTargetIgnored(target))
            return;

        if (target.applyWhenReadyCoroutine != null)
            return;

        target.applyWhenReadyCoroutine = StartCoroutine(ApplyPersonTargetWhenReady(target));
    }

    private void StopPersonTargetApplyWhenReady(PersonSkinTarget target)
    {
        if (target == null || target.applyWhenReadyCoroutine == null)
            return;

        StopCoroutine(target.applyWhenReadyCoroutine);
        target.applyWhenReadyCoroutine = null;
    }

    private void StopAllPersonTargetApplyWhenReady()
    {
        if (personTargets == null)
            return;

        for (int i = 0; i < personTargets.Count; i++)
            StopPersonTargetApplyWhenReady(personTargets[i]);
    }

    private IEnumerator ApplyPersonTargetWhenReady(PersonSkinTarget target)
    {
        int retryCount = 0;

        while (enabled && target != null && target.selected && retryCount < PersonTargetApplyMaxRetries)
        {
            ApplyPersonTargetIgnoreState(target, true);
            if (target == null || !target.selected || IsPersonTargetIgnored(target))
                break;

            if (enableSSSJSON != null && enableSSSJSON.val && assetsReady)
            {
                ResolveSkin(target);
                if (target.skin != null && target.skin.GPUmaterials != null && target.skin.GPUmaterials.Length > 0)
                {
                    yield return new WaitForEndOfFrame();
                    yield return null;

                    if (!enabled || target == null || !target.selected || IsPersonTargetIgnored(target) || enableSSSJSON == null || !enableSSSJSON.val)
                        break;

                    if (ApplySkinShaders(target))
                    {
                        UpdateEffectState();
                        break;
                    }
                }
            }

            retryCount++;
            yield return new WaitForSecondsRealtime(PersonTargetApplyRetryInterval);
        }

        if (enabled && target != null && target.selected && !IsPersonTargetIgnored(target) && !target.shadersApplied && DebugNormal)
            SuperController.LogMessage("SkinSSS: Timed out waiting for skin materials on " + target.atomKey + "; shader swap not applied.");

        if (target != null)
            target.applyWhenReadyCoroutine = null;
    }

    private void SetSliderInteractable(UIDynamicSlider slider, bool interactable)
    {
        if (slider != null && slider.slider != null)
            slider.slider.interactable = interactable;
    }

    void CreateTabRows()
    {
        UIDynamic primarySpacer;
        Transform primaryRow = CreateTabBarRow(
            "SkinSSSPrimaryTabBarRow",
            new string[] { TopTabMain, TopTabDetails, TopTabManager, TopTabMasks, TopTabMisc },
            new Color[]
            {
                new Color(0.45f, 0.65f, 0.85f, 1f),
                new Color(0.58f, 0.72f, 0.55f, 1f),
                new Color(0.45f, 0.75f, 0.70f, 1f),
                new Color(0.82f, 0.66f, 0.48f, 1f),
                new Color(0.70f, 0.60f, 0.82f, 1f)
            },
            out primarySpacer);

        mainTabButton = FindTabButton(primaryRow, TopTabMain);
        detailsTabButton = FindTabButton(primaryRow, TopTabDetails);
        managerTabButton = FindTabButton(primaryRow, TopTabManager);
        masksTabButton = FindTabButton(primaryRow, TopTabMasks);
        miscTabButton = FindTabButton(primaryRow, TopTabMisc);

        SetupTabButton(mainTabButton, "Open core SSS controls.", delegate { SetActiveTab(TopTabMain); });
        SetupTabButton(detailsTabButton, "Open skin normal detail controls.", delegate { SetActiveTab(TopTabDetails); });
        SetupTabButton(managerTabButton, "Open Person atom target controls.", delegate { SetActiveTab(TopTabManager); });
        SetupTabButton(masksTabButton, "Open female and male skin mask controls.", delegate { SetActiveTab(TopTabMasks); });
        SetupTabButton(miscTabButton, "Open rendering, debug, and preset controls.", delegate { SetActiveTab(TopTabMisc); });

        masksSubTabRow = CreateTabBarRow(
            "SkinSSSMasksSubTabBarRow",
            new string[] { MaskSubTabFemale, MaskSubTabMale },
            new Color[]
            {
                new Color(0.58f, 0.72f, 0.55f, 1f),
                new Color(0.45f, 0.65f, 0.85f, 1f)
            },
            out masksSubTabSpacer);

        femaleMasksSubTabButton = FindTabButton(masksSubTabRow, MaskSubTabFemale);
        maleMasksSubTabButton = FindTabButton(masksSubTabRow, MaskSubTabMale);
        SetupTabButton(femaleMasksSubTabButton, "Open female mask controls.", delegate { SetActiveMaskSubTab(MaskSubTabFemale); });
        SetupTabButton(maleMasksSubTabButton, "Open male mask controls.", delegate { SetActiveMaskSubTab(MaskSubTabMale); });

        miscSubTabRow = CreateTabBarRow(
            "SkinSSSMiscSubTabBarRow",
            new string[] { "Load Preset", "Save Preset" },
            new Color[]
            {
                new Color(0.45f, 0.65f, 0.85f, 1f),
                new Color(0.70f, 0.60f, 0.82f, 1f)
            },
            out miscSubTabSpacer);

        loadPresetSubTabButton = FindTabButton(miscSubTabRow, "Load Preset");
        savePresetSubTabButton = FindTabButton(miscSubTabRow, "Save Preset");
        SetupTabButton(loadPresetSubTabButton, "Load a saved SkinSSS preset from the plugin preset folder.", delegate { SetActiveTab(TopTabMisc); OpenLoadPresetDialog(); });
        SetupTabButton(savePresetSubTabButton, "Save the current SkinSSS settings to a preset file.", delegate { SetActiveTab(TopTabMisc); OpenSavePresetDialog(); });

        SetTabRowActive(masksSubTabRow, masksSubTabSpacer, false);
        SetTabRowActive(miscSubTabRow, miscSubTabSpacer, false);
    }

    Transform CreateTabBarRow(string rowName, string[] names, Color[] colors, out UIDynamic spacer)
    {
        float itemHeight = 50f;
        float rowHeight = 70f;
        float verticalPadding = (rowHeight - itemHeight) * 0.5f;
        float padding = 5f;
        float totalWidth = 1020f;
        float itemWidth = (totalWidth / names.Length) - padding;

        GameObject rowPrefab = new GameObject(rowName);
        RectTransform rt = rowPrefab.AddComponent<RectTransform>();
        rt.anchorMax = new Vector2(0f, 1f);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.offsetMax = new Vector2(1064f, -500f);
        rt.offsetMin = new Vector2(10f, -600f);

        LayoutElement le = rowPrefab.AddComponent<LayoutElement>();
        le.flexibleWidth = 1f;
        le.minHeight = rowHeight;
        le.minWidth = 1064f;
        le.preferredHeight = rowHeight;
        le.preferredWidth = 1064f;

        RectTransform backgroundTransform = manager.configurableScrollablePopupPrefab.transform.Find("Background") as RectTransform;
        if (backgroundTransform != null)
        {
            backgroundTransform = GameObject.Instantiate(backgroundTransform, rowPrefab.transform);
            backgroundTransform.name = "Background";
            backgroundTransform.anchorMax = new Vector2(1f, 1f);
            backgroundTransform.anchorMin = new Vector2(0f, 0f);
            backgroundTransform.offsetMin = Vector2.zero;
            backgroundTransform.offsetMax = Vector2.zero;
        }

        float x = 15f;
        for (int i = 0; i < names.Length; i++)
        {
            RectTransform buttonTransform = manager.configurableScrollablePopupPrefab.transform.Find("Button") as RectTransform;
            if (buttonTransform == null)
                continue;

            buttonTransform = GameObject.Instantiate(buttonTransform, rowPrefab.transform);
            buttonTransform.name = "Button_" + names[i];
            buttonTransform.anchorMax = new Vector2(0f, 1f);
            buttonTransform.anchorMin = new Vector2(0f, 1f);
            buttonTransform.offsetMax = new Vector2(x + itemWidth, -verticalPadding);
            buttonTransform.offsetMin = new Vector2(x, -(verticalPadding + itemHeight));

            Text buttonText = buttonTransform.Find("Text").GetComponent<Text>();
            if (buttonText != null)
                buttonText.text = names[i];

            Image buttonImage = buttonTransform.GetComponent<Image>();
            if (buttonImage != null)
                buttonImage.color = colors[i];

            x += itemWidth + padding;
        }

        Transform row = CreateUIElement(rowPrefab.transform, false);
        GameObject.Destroy(rowPrefab);

        spacer = CreateSpacer(true);
        if (spacer != null)
            spacer.height = rowHeight;

        return row;
    }

    Button FindTabButton(Transform row, string tabName)
    {
        if (row == null)
            return null;

        Transform buttonTransform = row.Find("Button_" + tabName);
        return buttonTransform != null ? buttonTransform.GetComponent<Button>() : null;
    }

    void SetupTabButton(Button tabButton, string tooltip, System.Action clickAction)
    {
        StyleTabButton(tabButton);
        if (tabButton == null)
            return;

        tabButton.onClick.AddListener(delegate
        {
            if (clickAction != null)
                clickAction();
        });
        Skynet.ToolTipManager.AddTooltip(tabButton.transform, tooltip);
    }

    void StyleTabButton(Button tabButton)
    {
        if (tabButton == null)
            return;

        Transform textTransform = tabButton.transform.Find("Text");
        Text buttonText = textTransform != null ? textTransform.GetComponent<Text>() : null;
        if (buttonText != null)
        {
            buttonText.fontSize = 30;
            buttonText.fontStyle = FontStyle.Bold;
            buttonText.alignment = TextAnchor.MiddleCenter;
            if (uiFont != null)
                buttonText.font = uiFont;
        }
    }

    void SetTabButtonColor(Button tabButton, bool active)
    {
        if (tabButton == null)
            return;

        Image image = tabButton.GetComponent<Image>();
        if (image != null)
            image.color = active ? activeTabColor : inactiveTabColor;
    }

    void SetTabRowActive(Transform row, UIDynamic spacer, bool active)
    {
        if (row != null && row.gameObject != null)
            row.gameObject.SetActive(active);
        if (spacer != null && spacer.gameObject != null)
            spacer.gameObject.SetActive(active);
    }

    void SetControlsActive(List<UIDynamic> controls, bool active)
    {
        if (controls == null)
            return;

        for (int i = 0; i < controls.Count; i++)
        {
            UIDynamic control = controls[i];
            if (control != null && control.gameObject != null)
                control.gameObject.SetActive(active);
        }
    }

    void SetActiveTab(string tabName)
    {
        if (tabName == "Advanced")
            tabName = TopTabMisc;
        if (tabName != TopTabDetails && tabName != TopTabManager && tabName != TopTabMasks && tabName != TopTabMisc)
            tabName = TopTabMain;

        activeTab = tabName;
        bool mainActive = activeTab == TopTabMain;
        bool detailsActive = activeTab == TopTabDetails;
        bool managerActive = activeTab == TopTabManager;
        bool masksActive = activeTab == TopTabMasks;
        bool miscActive = activeTab == TopTabMisc;

        SetControlsActive(mainTabControls, mainActive);
        SetControlsActive(detailsTabControls, detailsActive);
        SetControlsActive(managerTabControls, managerActive);
        SetControlsActive(masksFemaleTabControls, masksActive && activeMaskSubTab == MaskSubTabFemale);
        SetControlsActive(masksMaleTabControls, masksActive && activeMaskSubTab == MaskSubTabMale);
        SetControlsActive(miscTabControls, miscActive);
        SetTabRowActive(masksSubTabRow, masksSubTabSpacer, masksActive);
        SetTabRowActive(miscSubTabRow, miscSubTabSpacer, miscActive);
        SetTabButtonColor(mainTabButton, mainActive);
        SetTabButtonColor(detailsTabButton, detailsActive);
        SetTabButtonColor(managerTabButton, managerActive);
        SetTabButtonColor(masksTabButton, masksActive);
        SetTabButtonColor(miscTabButton, miscActive);
        SetTabButtonColor(femaleMasksSubTabButton, masksActive && activeMaskSubTab == MaskSubTabFemale);
        SetTabButtonColor(maleMasksSubTabButton, masksActive && activeMaskSubTab == MaskSubTabMale);
        SetTabButtonColor(loadPresetSubTabButton, false);
        SetTabButtonColor(savePresetSubTabButton, false);

        if (collapsibleSections != null)
        {
            for (int i = 0; i < collapsibleSections.Count; i++)
            {
                if (collapsibleSections[i] != null)
                    collapsibleSections[i].RefreshVisibility();
            }
        }
    }

    void SetActiveMaskSubTab(string subTabName)
    {
        if (subTabName != MaskSubTabMale)
            subTabName = MaskSubTabFemale;

        activeMaskSubTab = subTabName;
        SetActiveTab(TopTabMasks);
    }

    private void StoreCurrentPersonSelections()
    {
        if (savedPersonSelections == null)
            savedPersonSelections = new Dictionary<string, bool>();
        if (personTargets == null)
            return;

        for (int i = 0; i < personTargets.Count; i++)
        {
            PersonSkinTarget target = personTargets[i];
            if (target != null && !string.IsNullOrEmpty(target.atomKey))
                savedPersonSelections[target.atomKey] = target.selected;
        }
    }

    public override SimpleJSON.JSONClass GetJSON(bool includePhysical = true, bool includeAppearance = true, bool forceStore = false)
    {
        SimpleJSON.JSONClass json = base.GetJSON(includePhysical, includeAppearance, forceStore);

        StoreCurrentPersonSelections();
        if (savedPersonSelections != null && savedPersonSelections.Count > 0)
        {
            SimpleJSON.JSONClass selectionsJson = new SimpleJSON.JSONClass();
            foreach (KeyValuePair<string, bool> pair in savedPersonSelections)
                selectionsJson[pair.Key] = new SimpleJSON.JSONData(pair.Value);

            json["personSelections"] = selectionsJson;
        }

        needsStore = true;
        return json;
    }

    public override void RestoreFromJSON(SimpleJSON.JSONClass json, bool restorePhysical = true, bool restoreAppearance = true, SimpleJSON.JSONArray presetAtoms = null, bool setMissingToDefault = true)
    {
        base.RestoreFromJSON(json, restorePhysical, restoreAppearance, presetAtoms, setMissingToDefault);

        if (savedPersonSelections == null)
            savedPersonSelections = new Dictionary<string, bool>();

        if (json != null && json.HasKey("personSelections"))
        {
            savedPersonSelections.Clear();
            SimpleJSON.JSONClass selectionsJson = json["personSelections"].AsObject;
            foreach (KeyValuePair<string, SimpleJSON.JSONNode> pair in selectionsJson)
                savedPersonSelections[pair.Key] = pair.Value.AsBool;
        }

        if (json != null && json.HasKey("Ignore Mouth Area"))
        {
            bool legacyIgnoreMouthArea = json["Ignore Mouth Area"].AsBool;
            if (!json.HasKey("Ignore Female Mouth Area") && ignoreFemaleMouthAreaJSON != null)
                ignoreFemaleMouthAreaJSON.val = legacyIgnoreMouthArea;
            if (!json.HasKey("Ignore Male Mouth Area") && ignoreMaleMouthAreaJSON != null)
                ignoreMaleMouthAreaJSON.val = legacyIgnoreMouthArea;
        }

        RefreshPersonTargets();
        QueueInitializationRecovery();
    }

    private void OpenLoadPresetDialog()
    {
        if (SuperController.singleton == null)
            return;

        MVR.FileManagementSecure.FileManagerSecure.CreateDirectory(PresetSavePath);
        var shortcuts = MVR.FileManagementSecure.FileManagerSecure.GetShortCutsForDirectory(PresetSavePath);
        SuperController.singleton.GetMediaPathDialog(LoadPresetCallback, PresetFileExt, PresetSavePath, false, true, false, null, false, shortcuts);
    }

    private void OpenSavePresetDialog()
    {
        if (SuperController.singleton == null || SuperController.singleton.fileBrowserUI == null)
            return;

        MVR.FileManagementSecure.FileManagerSecure.CreateDirectory(PresetSavePath);

        var fileBrowserUI = SuperController.singleton.fileBrowserUI;
        fileBrowserUI.SetTitle("Save SkinSSS Preset");
        fileBrowserUI.fileRemovePrefix = null;
        fileBrowserUI.hideExtension = false;
        fileBrowserUI.keepOpen = false;
        fileBrowserUI.fileFormat = PresetFileExt;
        fileBrowserUI.defaultPath = PresetSavePath;
        fileBrowserUI.showDirs = true;
        fileBrowserUI.shortCuts = MVR.FileManagementSecure.FileManagerSecure.GetShortCutsForDirectory(PresetSavePath);
        fileBrowserUI.browseVarFilesAsDirectories = false;
        fileBrowserUI.SetTextEntry(true);
        fileBrowserUI.Show(SavePresetCallback);
        fileBrowserUI.fileEntryField.text = (int)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1)).TotalSeconds + "." + PresetFileExt;
        fileBrowserUI.ActivateFileNameField();
    }

    private void LoadPresetCallback(string path)
    {
        if (string.IsNullOrEmpty(path) || SuperController.singleton == null)
            return;

        try
        {
            string normalizedPath = SuperController.singleton.NormalizeLoadPath(path);
            SimpleJSON.JSONClass presetJson = SuperController.singleton.LoadJSON(normalizedPath) as SimpleJSON.JSONClass;
            if (presetJson == null)
            {
                SuperController.LogMessage("SkinSSS: Error loading preset - invalid preset data.");
                return;
            }

            RestoreFromJSON(presetJson, true, true, null, false);
            RefreshAfterPresetRestore();
            SuperController.LogMessage("SkinSSS: Preset loaded successfully.");
        }
        catch (System.Exception e)
        {
            SuperController.LogMessage("SkinSSS: Error loading preset - " + e.Message);
        }
    }

    private void SavePresetCallback(string path)
    {
        if (SuperController.singleton != null && SuperController.singleton.fileBrowserUI != null)
            SuperController.singleton.fileBrowserUI.fileFormat = null;

        if (string.IsNullOrEmpty(path) || SuperController.singleton == null)
            return;

        if (!path.ToLower().EndsWith("." + PresetFileExt))
            path += "." + PresetFileExt;

        try
        {
            SimpleJSON.JSONClass presetJson = GetJSON(true, true, true);
            SuperController.singleton.SaveJSON(presetJson, path);
            SuperController.LogMessage("SkinSSS: Preset saved to " + path);
        }
        catch (System.Exception e)
        {
            SuperController.LogMessage("SkinSSS: Error saving preset - " + e.Message);
        }
    }

    private void RefreshAfterPresetRestore()
    {
        cachedCameraListCount = -1;
        cachedCameraListSignature = 0;
        lastPreparedSelectedTargetTextureMatchFrame = -1;
        InvalidateCameraCaches();
        RefreshCameraList();
        ResolveSelectedCamera(true);
        UpdateKernel();

        if (enableSSSJSON != null && enableSSSJSON.val)
        {
            if (assetsReady)
                ApplySkinShaders();
            else
                QueueInitializationRecovery();
        }
        else
        {
            RestoreOriginalShaders();
        }

        UpdateSkinMaterialParams();
        UpdateEffectState();
        OnDebugViewChanged(GetDebugView());
        SetActiveTab(activeTab);
    }
    
    private bool RefreshCameraList()
    {
        if (cameraChooserJSON == null)
            return false;

        int cameraCount;
        Camera[] allCameras = GetCameraBuffer(out cameraCount);
        RefreshCameraCachesIfNeeded(allCameras, cameraCount);
        int cameraListSignature = ComputeCameraListSignature(allCameras, cameraCount);
        if (cameraCount == cachedCameraListCount && cameraListSignature == cachedCameraListSignature)
            return false;

        cachedCameraListCount = cameraCount;
        cachedCameraListSignature = cameraListSignature;
        InvalidateLateHiResScreenshotOutputCameraCache();

        string previousSelection = cameraChooserJSON.val;
        List<string> cameraNames = BuildCameraChoices(allCameras, cameraCount);
        cameraChooserJSON.choices = cameraNames;
        cameraChooserJSON.displayChoices = cameraNames;

        if (!cameraNames.Contains(previousSelection))
            cameraChooserJSON.valNoCallback = "Auto-Detect";

        return true;
    }

    private Camera[] GetCameraBuffer(out int cameraCount)
    {
        cameraCount = Camera.allCamerasCount;
        if (cameraCount <= 0)
            return null;

        if (cameraBuffer == null || cameraBuffer.Length < cameraCount)
            cameraBuffer = new Camera[Mathf.Max(4, cameraCount)];

        cameraCount = Camera.GetAllCameras(cameraBuffer);
        return cameraBuffer;
    }

    private int ComputeCameraListSignature(Camera[] allCameras, int cameraCount)
    {
        unchecked
        {
            int signature = 17;
            int sum = 0;
            int xor = 0;
            int eligibleCount = 0;

            for (int i = 0; i < cameraCount; i++)
            {
                Camera cam = allCameras[i];
                if (cam == null)
                    continue;
                if (cam.gameObject == null || !cam.gameObject.activeInHierarchy || !cam.enabled)
                    continue;

                int cameraID = cam.GetInstanceID();
                if (IsExcludedCameraID(cameraID))
                    continue;

                int cameraSignature;
                if (cameraListIdentityHashes == null || !cameraListIdentityHashes.TryGetValue(cameraID, out cameraSignature))
                    cameraSignature = cameraID;

                sum += cameraSignature;
                xor ^= cameraSignature;
                eligibleCount++;
            }

            signature = signature * 31 + eligibleCount;
            signature = signature * 31 + sum;
            signature = signature * 31 + xor;
            return signature;
        }
    }

    private int ComputeCameraCacheSignature(Camera[] allCameras, int cameraCount)
    {
        unchecked
        {
            int signature = 17;
            int sum = 0;
            int xor = 0;
            int listedCount = 0;

            for (int i = 0; i < cameraCount; i++)
            {
                Camera cam = allCameras[i];
                if (cam == null)
                    continue;

                int cameraSignature = cam.GetInstanceID();
                sum += cameraSignature;
                xor ^= cameraSignature;
                listedCount++;
            }

            signature = signature * 31 + listedCount;
            signature = signature * 31 + sum;
            signature = signature * 31 + xor;
            return signature;
        }
    }

    private bool IsExcludedCameraID(int cameraID)
    {
        return excludedCameraIDs != null && excludedCameraIDs.Contains(cameraID);
    }

    private void InvalidateCameraCaches()
    {
        cameraCachesDirty = true;
        cachedCameraCount = -1;
        cachedCameraSignature = 0;
    }

    private void RefreshCameraCachesIfNeeded(Camera[] allCameras, int cameraCount)
    {
        int cameraSignature = ComputeCameraCacheSignature(allCameras, cameraCount);
        if (!cameraCachesDirty && cameraCount == cachedCameraCount && cameraSignature == cachedCameraSignature)
            return;

        cameraCachesDirty = false;
        cachedCameraCount = cameraCount;
        cachedCameraSignature = cameraSignature;

        if (excludedCameraIDs == null)
            excludedCameraIDs = new HashSet<int>();
        else
            excludedCameraIDs.Clear();

        if (hiResScreenshotPreviewCameraIDs == null)
            hiResScreenshotPreviewCameraIDs = new HashSet<int>();
        else
            hiResScreenshotPreviewCameraIDs.Clear();

        if (hiResScreenshotOutputCameraIDs == null)
            hiResScreenshotOutputCameraIDs = new HashSet<int>();
        else
            hiResScreenshotOutputCameraIDs.Clear();

        if (nonHiResScreenshotCameraIDs == null)
            nonHiResScreenshotCameraIDs = new HashSet<int>();
        else
            nonHiResScreenshotCameraIDs.Clear();

        if (cameraListIdentityHashes == null)
            cameraListIdentityHashes = new Dictionary<int, int>();
        else
            cameraListIdentityHashes.Clear();

        for (int i = 0; i < cameraCount; i++)
        {
            Camera listedCamera = allCameras[i];
            if (listedCamera == null)
                continue;

            int listedCameraID = listedCamera.GetInstanceID();
            string objectName = listedCamera.gameObject != null ? listedCamera.gameObject.name : listedCamera.name;
            string cameraName = listedCamera.name;

            if (objectName == "HiResScreenshotCamera" || cameraName == "HiResScreenshotCamera")
                hiResScreenshotPreviewCameraIDs.Add(listedCameraID);
            if (objectName == "HiResScreenshotCamera(Clone)" || cameraName == "HiResScreenshotCamera(Clone)")
                hiResScreenshotOutputCameraIDs.Add(listedCameraID);

            string normalizedObjectName = NormalizeSpecialCameraIdentityName(objectName);
            string normalizedCameraName = NormalizeSpecialCameraIdentityName(cameraName);
            int cameraIdentityHash = 17;
            cameraIdentityHash = cameraIdentityHash * 31 + (normalizedObjectName != null ? normalizedObjectName.GetHashCode() : 0);
            cameraIdentityHash = cameraIdentityHash * 31 + (normalizedCameraName != null ? normalizedCameraName.GetHashCode() : 0);
            cameraListIdentityHashes[listedCameraID] = cameraIdentityHash;

            if (IsExcludedCameraName(objectName) || IsExcludedCameraName(cameraName))
                excludedCameraIDs.Add(listedCameraID);
        }
    }

    private List<string> BuildCameraChoices(Camera[] allCameras, int cameraCount)
    {
        List<string> cameraNames = cameraChoiceNamesBuffer;
        if (cameraNames == null)
        {
            cameraNames = new List<string>(Mathf.Max(16, cameraCount + 1));
            cameraChoiceNamesBuffer = cameraNames;
        }
        else
        {
            cameraNames.Clear();
            if (cameraNames.Capacity < cameraCount + 1)
                cameraNames.Capacity = cameraCount + 1;
        }

        cameraNames.Add("Auto-Detect");

        for (int i = 0; i < cameraCount; i++)
        {
            Camera cam = allCameras[i];
            if (!IsSelectableCamera(cam))
                continue;

            string name = GetCameraChoiceName(cam);
            if (!string.IsNullOrEmpty(name) && !cameraNames.Contains(name))
                cameraNames.Add(name);
        }

        return cameraNames;
    }

    private bool IsExcludedCameraName(string cameraName)
    {
        return cameraName == "CameraHook"
            || cameraName == "ScreenUICamera"
            || cameraName == "ScreenCameraClear"
            || cameraName == "ScreenSpaceUIRelayCamera"
            || cameraName == "ScreenSpaceUIOverlayPass"
            || cameraName == "SkinSSS_AuxCam";
    }

    private bool IsSelectableCamera(Camera cam)
    {
        if (cam == null || !cam.enabled)
            return false;

        GameObject go = cam.gameObject;
        if (go == null || !go.activeInHierarchy)
            return false;

        return !IsExcludedCameraID(cam.GetInstanceID());
    }

    private string GetCameraChoiceName(Camera cam)
    {
        if (cam == null)
            return null;

        string objectName = cam.gameObject != null ? cam.gameObject.name : cam.name;
        string cameraName = cam.name;
        if (cameraName != objectName)
            return objectName + " (" + cameraName + ")";

        return objectName;
    }

    private string GetCameraObjectName(Camera cam)
    {
        if (cam == null)
            return null;

        return cam.gameObject != null ? cam.gameObject.name : cam.name;
    }

    private string NormalizeSpecialCameraIdentityName(string cameraName)
    {
        if (string.IsNullOrEmpty(cameraName))
            return cameraName;

        if (cameraName == "HiResScreenshotCamera(Clone)")
            return "HiResScreenshotCamera";

        return cameraName;
    }

    private void CacheHiResScreenshotCameraClassification(Camera cam)
    {
        if (cam == null)
            return;

        int cameraID = cam.GetInstanceID();
        if ((hiResScreenshotPreviewCameraIDs != null && hiResScreenshotPreviewCameraIDs.Contains(cameraID))
            || (hiResScreenshotOutputCameraIDs != null && hiResScreenshotOutputCameraIDs.Contains(cameraID))
            || (nonHiResScreenshotCameraIDs != null && nonHiResScreenshotCameraIDs.Contains(cameraID)))
            return;

        string objectName = GetCameraObjectName(cam);
        string cameraName = cam.name;
        bool isPreview = objectName == "HiResScreenshotCamera" || cameraName == "HiResScreenshotCamera";
        bool isOutput = objectName == "HiResScreenshotCamera(Clone)" || cameraName == "HiResScreenshotCamera(Clone)";

        if (isPreview)
        {
            if (hiResScreenshotPreviewCameraIDs == null)
                hiResScreenshotPreviewCameraIDs = new HashSet<int>();
            hiResScreenshotPreviewCameraIDs.Add(cameraID);
            return;
        }

        if (isOutput)
        {
            if (hiResScreenshotOutputCameraIDs == null)
                hiResScreenshotOutputCameraIDs = new HashSet<int>();
            hiResScreenshotOutputCameraIDs.Add(cameraID);
            return;
        }

        if (nonHiResScreenshotCameraIDs == null)
            nonHiResScreenshotCameraIDs = new HashSet<int>();
        nonHiResScreenshotCameraIDs.Add(cameraID);
    }

    private bool IsHiResScreenshotPreviewCamera(Camera cam)
    {
        if (cam == null)
            return false;

        int cameraID = cam.GetInstanceID();
        if (hiResScreenshotPreviewCameraIDs != null && hiResScreenshotPreviewCameraIDs.Contains(cameraID))
            return true;
        if (nonHiResScreenshotCameraIDs != null && nonHiResScreenshotCameraIDs.Contains(cameraID))
            return false;

        CacheHiResScreenshotCameraClassification(cam);
        return hiResScreenshotPreviewCameraIDs != null && hiResScreenshotPreviewCameraIDs.Contains(cameraID);
    }

    private bool IsHiResScreenshotOutputCamera(Camera cam)
    {
        if (cam == null)
            return false;

        int cameraID = cam.GetInstanceID();
        if (hiResScreenshotOutputCameraIDs != null && hiResScreenshotOutputCameraIDs.Contains(cameraID))
            return true;
        if (nonHiResScreenshotCameraIDs != null && nonHiResScreenshotCameraIDs.Contains(cameraID))
            return false;

        CacheHiResScreenshotCameraClassification(cam);
        return hiResScreenshotOutputCameraIDs != null && hiResScreenshotOutputCameraIDs.Contains(cameraID);
    }

    private bool AllowsLateTargetTextureScreenshotMatch(Camera cam)
    {
        return IsHiResScreenshotPreviewCamera(cam);
    }

    private bool IsTrackableSpecialScreenshotCamera(Camera cam)
    {
        if (cam == null)
            return false;

        GameObject go = cam.gameObject;
        if (go == null)
            return false;

        return !IsExcludedCameraID(cam.GetInstanceID());
    }

    private bool ContainsHiResScreenshotOutputCamera(List<Camera> cameras)
    {
        if (cameras == null)
            return false;

        for (int i = 0; i < cameras.Count; i++)
        {
            if (IsHiResScreenshotOutputCamera(cameras[i]))
                return true;
        }

        return false;
    }

    private void InvalidateLateHiResScreenshotOutputCameraCache()
    {
        cachedLateHiResScreenshotOutputCamera = null;
        cachedLateHiResScreenshotSelectionIdentityHash = 0;
        cachedLateHiResScreenshotCameraListSignature = 0;
        lateHiResScreenshotOutputCameraCacheValid = false;
    }

    private Camera FindLateHiResScreenshotOutputCamera(Camera selectedCamera)
    {
        if (!AllowsLateTargetTextureScreenshotMatch(selectedCamera))
            return null;

        int selectedIdentityHash = GetCameraIdentityHash(selectedCamera);
        if (selectedIdentityHash == 0)
            return null;

        if (lateHiResScreenshotOutputCameraCacheValid
            && cachedLateHiResScreenshotSelectionIdentityHash == selectedIdentityHash
            && cachedLateHiResScreenshotCameraListSignature == cachedCameraListSignature)
        {
            Camera cachedCamera = cachedLateHiResScreenshotOutputCamera;
            if (cachedCamera == null || cachedCamera == selectedCamera)
                return null;
            if (!IsHiResScreenshotOutputCamera(cachedCamera))
                return null;
            if (!IsTrackableSpecialScreenshotCamera(cachedCamera))
                return null;
            if (cachedCamera.stereoEnabled != selectedCamera.stereoEnabled)
                return null;
            if (cachedCamera.targetTexture == null)
                return null;
            if (GetCameraIdentityHash(cachedCamera) != selectedIdentityHash)
                return null;

            return cachedCamera;
        }

        Camera[] allLoadedCameras = Resources.FindObjectsOfTypeAll<Camera>();
        if (allLoadedCameras == null)
            return null;

        Camera lateOutputCamera = null;

        for (int i = 0; i < allLoadedCameras.Length; i++)
        {
            Camera candidate = allLoadedCameras[i];
            if (candidate == null || candidate == selectedCamera)
                continue;
            if (!IsHiResScreenshotOutputCamera(candidate))
                continue;
            if (!IsTrackableSpecialScreenshotCamera(candidate))
                continue;
            if (candidate.stereoEnabled != selectedCamera.stereoEnabled)
                continue;
            if (candidate.targetTexture == null)
                continue;
            if (GetCameraIdentityHash(candidate) != selectedIdentityHash)
                continue;

            lateOutputCamera = candidate;
            break;
        }

        cachedLateHiResScreenshotOutputCamera = lateOutputCamera;
        cachedLateHiResScreenshotSelectionIdentityHash = selectedIdentityHash;
        cachedLateHiResScreenshotCameraListSignature = cachedCameraListSignature;
        lateHiResScreenshotOutputCameraCacheValid = true;

        return lateOutputCamera;
    }

    private int GetCameraIdentityHash(Camera cam)
    {
        if (cam == null)
            return 0;

        int cameraID = cam.GetInstanceID();
        int identityHash;
        if (cameraListIdentityHashes != null && cameraListIdentityHashes.TryGetValue(cameraID, out identityHash))
            return identityHash;

        string objectName = NormalizeSpecialCameraIdentityName(GetCameraObjectName(cam));
        string cameraName = NormalizeSpecialCameraIdentityName(cam.name);
        identityHash = 17;
        identityHash = identityHash * 31 + (objectName != null ? objectName.GetHashCode() : 0);
        identityHash = identityHash * 31 + (cameraName != null ? cameraName.GetHashCode() : 0);
        return identityHash;
    }

    private bool IsAvailableTargetTextureMatchCamera(Camera cam)
    {
        if (cam == null)
            return false;

        GameObject go = cam.gameObject;
        if (go == null || !go.activeInHierarchy)
            return false;

        return !IsExcludedCameraID(cam.GetInstanceID());
    }

    private bool IsSelectedTargetTextureCameraMatch(Camera selectedCamera, Camera candidate)
    {
        if (selectedCamera == null || candidate == null || candidate == selectedCamera)
            return false;
        if (selectedCamera.stereoEnabled != candidate.stereoEnabled)
            return false;
        if (!IsAvailableTargetTextureMatchCamera(candidate))
            return false;
        if (candidate.targetTexture == null)
            return false;
        if (selectedCamera.targetTexture == null && !AllowsLateTargetTextureScreenshotMatch(selectedCamera))
            return false;

        if (AllowsLateTargetTextureScreenshotMatch(selectedCamera) && !IsHiResScreenshotOutputCamera(candidate))
            return false;

        return GetCameraIdentityHash(selectedCamera) == GetCameraIdentityHash(candidate);
    }

    private void BuildSelectedTargetTextureCameraList(Camera selectedCamera, Camera[] allCameras, int cameraCount)
    {
        selectedTargetTextureMatchCameras.Clear();
        if (selectedCamera == null)
            return;

        selectedTargetTextureMatchCameras.Add(selectedCamera);
        if (selectedCamera.targetTexture == null && !AllowsLateTargetTextureScreenshotMatch(selectedCamera))
            return;

        for (int i = 0; i < cameraCount; i++)
        {
            Camera cam = allCameras[i];
            if (!IsSelectedTargetTextureCameraMatch(selectedCamera, cam) || selectedTargetTextureMatchCameras.Contains(cam))
                continue;

            selectedTargetTextureMatchCameras.Add(cam);
        }

        if (AllowsLateTargetTextureScreenshotMatch(selectedCamera) && !ContainsHiResScreenshotOutputCamera(selectedTargetTextureMatchCameras))
        {
            Camera lateOutputCamera = FindLateHiResScreenshotOutputCamera(selectedCamera);
            if (lateOutputCamera != null && !selectedTargetTextureMatchCameras.Contains(lateOutputCamera))
                selectedTargetTextureMatchCameras.Add(lateOutputCamera);
        }
    }

    private Camera ResolveCameraFromSelection(string selection)
    {
        if (string.IsNullOrEmpty(selection) || selection == "Auto-Detect")
            return ResolveAutoDetectCamera();

        int cameraCount;
        Camera[] allCameras = GetCameraBuffer(out cameraCount);
        Camera displayNameMatch = null;
        Camera displayNameTargetTextureMatch = null;
        Camera objectNameMatch = null;
        Camera cameraNameMatch = null;
        Camera targetTextureMatch = null;

        for (int i = 0; i < cameraCount; i++)
        {
            Camera cam = allCameras[i];
            if (!IsSelectableCamera(cam))
                continue;

            string objectName = cam.gameObject != null ? cam.gameObject.name : cam.name;
            string displayName = GetCameraChoiceName(cam);
            if (displayName == selection)
            {
                if (cam.targetTexture != null && displayNameTargetTextureMatch == null)
                    displayNameTargetTextureMatch = cam;
                if (displayNameMatch == null)
                    displayNameMatch = cam;
                continue;
            }

            if (objectName == selection)
            {
                if (cam.targetTexture != null)
                    return cam;
                if (objectNameMatch == null)
                    objectNameMatch = cam;
            }

            if (cam.name == selection)
            {
                if (cam.targetTexture != null && targetTextureMatch == null)
                    targetTextureMatch = cam;
                if (cameraNameMatch == null)
                    cameraNameMatch = cam;
            }
        }

        if (displayNameTargetTextureMatch != null)
            return displayNameTargetTextureMatch;
        if (displayNameMatch != null)
            return displayNameMatch;
        if (targetTextureMatch != null)
            return targetTextureMatch;
        if (objectNameMatch != null)
            return objectNameMatch;
        if (cameraNameMatch != null)
            return cameraNameMatch;

        return null;
    }

    private Camera ResolveAutoDetectCamera()
    {
        if (SuperController.singleton == null)
            return Camera.main;

        if (SuperController.singleton.isOVR && SuperController.singleton.OVRCenterCamera != null)
            return SuperController.singleton.OVRCenterCamera;
        if (SuperController.singleton.isOpenVR && SuperController.singleton.ViveCenterCamera != null)
            return SuperController.singleton.ViveCenterCamera;

        return Camera.main;
    }

    private bool IsEligibleAutoDetectCamera(Camera cam)
    {
        return IsSelectableCamera(cam);
    }

    private int ComputeAutoDetectCameraSignature(Camera[] allCameras, int cameraCount)
    {
        int signature = 17;

        for (int i = 0; i < cameraCount; i++)
        {
            Camera cam = allCameras[i];
            if (!IsEligibleAutoDetectCamera(cam))
                continue;

            signature = signature * 31 + cam.GetInstanceID();
        }

        return signature;
    }

    private void BuildAutoDetectTargetCameraList(Camera[] allCameras, int cameraCount)
    {
        autoDetectTargetCameras.Clear();

        Camera preferredCamera = ResolveAutoDetectCamera();
        if (IsEligibleAutoDetectCamera(preferredCamera))
            autoDetectTargetCameras.Add(preferredCamera);

        for (int i = 0; i < cameraCount; i++)
        {
            Camera cam = allCameras[i];
            if (!IsEligibleAutoDetectCamera(cam) || autoDetectTargetCameras.Contains(cam))
                continue;

            autoDetectTargetCameras.Add(cam);
        }
    }

    private bool HasValidAttachedEffects()
    {
        if (attachedCameras == null || attachedEffects == null)
            return false;
        if (attachedCameras.Count == 0 || attachedCameras.Count != attachedEffects.Count)
            return false;

        for (int i = 0; i < attachedCameras.Count; i++)
        {
            if (attachedCameras[i] == null || attachedEffects[i] == null)
                return false;
        }

        return true;
    }

    private void RefreshAttachedEffects()
    {
        for (int i = 0; i < attachedEffects.Count; i++)
        {
            SkinSSSCameraEffect effect = attachedEffects[i];
            if (effect == null)
                continue;

            effect = EnsureEffectRunsAfterPostProcessing(attachedCameras[i], effect);
            attachedEffects[i] = effect;
            effect.SetOwner(this);
            effect.SetDebugView(GetDebugView());
        }

        UpdatePrimaryAttachedCamera();
        UpdateEffectState();
    }

    private void UpdatePrimaryAttachedCamera()
    {
        currentCamera = attachedCameras.Count > 0 ? attachedCameras[0] : null;
        currentEffect = attachedEffects.Count > 0 ? attachedEffects[0] : null;
    }

    private Component GetEnabledCameraComponent(Camera cam, string componentName)
    {
        if (cam == null || string.IsNullOrEmpty(componentName))
            return null;

        Component component = cam.GetComponent(componentName);
        Behaviour behaviour = component as Behaviour;
        if (behaviour != null && !behaviour.enabled)
            return null;

        return component;
    }

    private void ReplaceAttachedEffectReference(Camera cam, SkinSSSCameraEffect effect)
    {
        if (cam == null || effect == null)
            return;

        if (attachedCameras != null && attachedEffects != null)
        {
            int attachedIndex = attachedCameras.IndexOf(cam);
            if (attachedIndex >= 0 && attachedIndex < attachedEffects.Count)
                attachedEffects[attachedIndex] = effect;
        }

        if (currentCamera == cam)
            currentEffect = effect;
    }

    private SkinSSSCameraEffect EnsureEffectRunsAfterPostProcessing(Camera cam, SkinSSSCameraEffect effect)
    {
        if (cam == null || effect == null)
            return effect;

        Component postProcessComponent = GetEnabledCameraComponent(cam, "PostProcessingBehaviour");
        if (postProcessComponent == null)
            return effect;

        if (cameraComponentOrderBuffer == null)
            cameraComponentOrderBuffer = new List<MonoBehaviour>(8);

        cameraComponentOrderBuffer.Clear();
        cam.GetComponents<MonoBehaviour>(cameraComponentOrderBuffer);
        int effectIndex = -1;
        int postProcessIndex = -1;

        for (int i = 0; i < cameraComponentOrderBuffer.Count; i++)
        {
            MonoBehaviour behaviour = cameraComponentOrderBuffer[i];
            if (behaviour == null)
                continue;

            if (behaviour == effect)
                effectIndex = i;
            else if (behaviour == postProcessComponent)
                postProcessIndex = i;
        }

        if (effectIndex < 0 || postProcessIndex < 0 || effectIndex > postProcessIndex)
            return effect;

        bool effectEnabled = effect.enabled;
        Destroy(effect);

        SkinSSSCameraEffect replacement = cam.gameObject.AddComponent<SkinSSSCameraEffect>();
        replacement.SetOwner(this);
        replacement.SetDebugView(GetDebugView());
        replacement.enabled = effectEnabled;
        cam.depthTextureMode |= DepthTextureMode.Depth;

        ReplaceAttachedEffectReference(cam, replacement);
        return replacement;
    }

    private void AttachEffectToCamera(Camera cam)
    {
        if (cam == null)
            return;

        int existingIndex = attachedCameras.IndexOf(cam);
        if (existingIndex >= 0)
        {
            SkinSSSCameraEffect existingEffect = attachedEffects[existingIndex];
            if (existingEffect != null)
            {
                existingEffect = EnsureEffectRunsAfterPostProcessing(cam, existingEffect);
                attachedEffects[existingIndex] = existingEffect;
                existingEffect.SetOwner(this);
                existingEffect.SetDebugView(GetDebugView());
                return;
            }

            attachedCameras.RemoveAt(existingIndex);
            attachedEffects.RemoveAt(existingIndex);
        }

        SkinSSSCameraEffect effect = cam.GetComponent<SkinSSSCameraEffect>();
        if (effect == null)
            effect = cam.gameObject.AddComponent<SkinSSSCameraEffect>();

        effect = EnsureEffectRunsAfterPostProcessing(cam, effect);
        effect.SetOwner(this);
        effect.SetDebugView(GetDebugView());
        cam.depthTextureMode |= DepthTextureMode.Depth;
        attachedCameras.Add(cam);
        attachedEffects.Add(effect);
    }

    private void SyncAttachedCameras(List<Camera> targetCameras)
    {
        for (int i = attachedCameras.Count - 1; i >= 0; i--)
        {
            Camera attachedCamera = attachedCameras[i];
            if (attachedCamera != null && targetCameras.Contains(attachedCamera))
                continue;

            SkinSSSCameraEffect attachedEffect = attachedEffects[i];
            if (attachedEffect != null)
                Destroy(attachedEffect);

            attachedCameras.RemoveAt(i);
            attachedEffects.RemoveAt(i);
        }

        for (int i = 0; i < targetCameras.Count; i++)
            AttachEffectToCamera(targetCameras[i]);

        UpdatePrimaryAttachedCamera();
    }

    private bool DoAttachedCamerasMatch(List<Camera> targetCameras)
    {
        if (attachedCameras == null || targetCameras == null)
            return false;
        if (attachedCameras.Count != targetCameras.Count)
            return false;

        for (int i = 0; i < targetCameras.Count; i++)
        {
            if (attachedCameras[i] != targetCameras[i])
                return false;
        }

        return true;
    }

    public void PrepareSelectedTargetTextureMatches(Camera sourceCamera)
    {
        if (Time.frameCount == lastPreparedSelectedTargetTextureMatchFrame)
            return;

        lastPreparedSelectedTargetTextureMatchFrame = Time.frameCount;

        string selected = cameraChooserJSON != null ? cameraChooserJSON.val : "Auto-Detect";
        if (string.IsNullOrEmpty(selected) || selected == "Auto-Detect")
            return;

        Camera selectedCamera = selected == lastResolvedCameraSelection ? currentCamera : null;
        if (selectedCamera == null)
            selectedCamera = ResolveCameraFromSelection(selected);
        if (selectedCamera == null)
            selectedCamera = currentCamera;
        if (selectedCamera == null)
            return;

        int cameraCount;
        Camera[] allCameras = GetCameraBuffer(out cameraCount);
        BuildSelectedTargetTextureCameraList(selectedCamera, allCameras, cameraCount);

        if (!DoAttachedCamerasMatch(selectedTargetTextureMatchCameras))
            SyncAttachedCameras(selectedTargetTextureMatchCameras);

        lastResolvedCameraSelection = selected;
        lastResolvedAutoCameraSignature = 0;
        UpdateEffectState();
    }
    
    private void ResolveSelectedCamera(bool force)
    {
        string selected = cameraChooserJSON != null ? cameraChooserJSON.val : "Auto-Detect";
        if (string.IsNullOrEmpty(selected))
            selected = "Auto-Detect";

        int cameraCount;
        Camera[] allCameras = GetCameraBuffer(out cameraCount);

        if (selected == "Auto-Detect")
        {
            int expectedAutoSignature = ComputeAutoDetectCameraSignature(allCameras, cameraCount);
            int previousAutoSignature = lastResolvedAutoCameraSignature;
            if (!force && selected == lastResolvedCameraSelection && expectedAutoSignature == lastResolvedAutoCameraSignature && HasValidAttachedEffects())
            {
                RefreshAttachedEffects();
                return;
            }

            BuildAutoDetectTargetCameraList(allCameras, cameraCount);
            SyncAttachedCameras(autoDetectTargetCameras);
            lastResolvedCameraSelection = selected;
            lastResolvedAutoCameraSignature = expectedAutoSignature;

            if (attachedCameras.Count == 0)
            {
                if (DebugNormal)
                    SuperController.LogMessage("SkinSSS Warning: Could not find any active target cameras for Auto-Detect");
                return;
            }

            UpdateEffectState();
            UpdateKernel();

            if (force || expectedAutoSignature != previousAutoSignature)
            {
                if (DebugNormal)
                    SuperController.LogMessage("SkinSSS attached to auto-detected cameras: " + attachedCameras.Count);
            }

            return;
        }

        if (!force && selected == lastResolvedCameraSelection && currentCamera != null && currentEffect != null)
        {
            currentEffect.SetOwner(this);
            currentEffect.SetDebugView(GetDebugView());
            UpdateEffectState();
            return;
        }

        Camera targetCam = ResolveCameraFromSelection(selected);
        if (targetCam == null)
        {
            DetachCurrentEffect();
            if (DebugNormal)
                SuperController.LogMessage("SkinSSS Warning: Could not find target camera");
            return;
        }

        BuildSelectedTargetTextureCameraList(targetCam, allCameras, cameraCount);
        bool cameraChanged = !DoAttachedCamerasMatch(selectedTargetTextureMatchCameras);
        SyncAttachedCameras(selectedTargetTextureMatchCameras);
        lastResolvedCameraSelection = selected;
        lastResolvedAutoCameraSignature = 0;
        UpdateEffectState();
        
        if (cameraChanged || force)
            if (DebugNormal)
                SuperController.LogMessage("SkinSSS attached to camera: " + currentCamera.name);
        
        UpdateKernel();
    }
    
    private void DetachCurrentEffect()
    {
        if (attachedEffects != null)
        {
            for (int i = 0; i < attachedEffects.Count; i++)
            {
                if (attachedEffects[i] != null)
                    Destroy(attachedEffects[i]);
            }

            attachedEffects.Clear();
        }

        if (attachedCameras != null)
        {
            attachedCameras.Clear();
        }

        currentCamera = null;
        currentEffect = null;
        lastResolvedAutoCameraSignature = 0;
    }
    
    private void UpdateEffectState()
    {
        for (int i = 0; i < attachedEffects.Count; i++)
        {
            if (attachedEffects[i] != null)
                attachedEffects[i].enabled = enableSSSJSON.val;
        }
    }
    
    private void UpdateKernel()
    {
        if (kernelArray == null)
            return;
        
        Color color = HSVColorPicker.HSVToRGB(subsurfaceColorJSON.val);
        Color falloff = HSVColorPicker.HSVToRGB(subsurfaceFalloffJSON.val);
        
        Vector3 strength = Vector3.Normalize(new Vector3(color.r, color.g, color.b));
        Vector3 falloffVec = Vector3.Normalize(new Vector3(falloff.r, falloff.g, falloff.b));
        
        SeparableSSS.CalculateKernel(kernelArray, KernelSamples, strength, falloffVec);

        if (kernelBuffer == null || kernelBuffer.Length != KernelSamples)
            kernelBuffer = new Vector4[KernelSamples];

        for (int i = 0; i < KernelSamples; i++)
            kernelBuffer[i] = i < kernelArray.Count ? kernelArray[i] : Vector4.zero;

        for (int i = 0; i < KernelSamples - 1; i++)
        {
            int bestIndex = i;
            float bestAbsOffset = Mathf.Abs(kernelBuffer[i].w);

            for (int j = i + 1; j < KernelSamples; j++)
            {
                float absOffset = Mathf.Abs(kernelBuffer[j].w);
                if (absOffset < bestAbsOffset || (Mathf.Approximately(absOffset, bestAbsOffset) && kernelBuffer[j].w < kernelBuffer[bestIndex].w))
                {
                    bestIndex = j;
                    bestAbsOffset = absOffset;
                }
            }

            if (bestIndex != i)
            {
                Vector4 temp = kernelBuffer[i];
                kernelBuffer[i] = kernelBuffer[bestIndex];
                kernelBuffer[bestIndex] = temp;
            }
        }

        unchecked
        {
            kernelVersion++;
        }
    }
    
    private void LoadAssetBundle()
    {
        string bundlePath = GetPluginPath() + "/src/sssassets.assetbundle";
        
        if (DebugNormal)
            SuperController.LogMessage("SkinSSS: Loading AssetBundle from: " + bundlePath);
        
        AssetLoader.AssetBundleFromFileRequest request = new AssetLoader.AssetBundleFromFileRequest
        {
            path = bundlePath,
            callback = (AssetLoader.AssetBundleFromFileRequest req) =>
            {
                if (req.assetBundle != null)
                {
                    assetBundleRequest = req;
                    LoadShaders();
                }
                else
                {
                    SuperController.LogError("SkinSSS: AssetBundle failed to load from: " + bundlePath);
                    AssetLoader.DoneWithAssetBundleFromFile(req.path);
                }
            }
        };
        
        AssetLoader.QueueLoadAssetBundleFromFile(request);
    }
    
    private void LoadShaders()
    {
        if (assetBundleRequest == null || assetBundleRequest.assetBundle == null)
            return;
        
        var bundle = assetBundleRequest.assetBundle;
        
        Shader blurShader = bundle.LoadAsset<Shader>("SSS_SeparableBlur");
        if (blurShader == null)
        {
            SuperController.LogError("SkinSSS: Could not find blur shader in asset bundle");
            return;
        }
        
        blurMaterial = new Material(blurShader);

        Shader sceneEyeDepthCopyShader = bundle.LoadAsset<Shader>("SceneEyeDepthCopy");
        if (sceneEyeDepthCopyShader != null)
        {
            sceneEyeDepthCopyMaterial = new Material(sceneEyeDepthCopyShader);
        }
        else if (DebugNormal)
        {
            SuperController.LogMessage("SkinSSS: SceneEyeDepthCopy not in bundle, depth occlusion will use live camera depth");
        }

        skinDepthShader = bundle.LoadAsset<Shader>("SSS_SkinDepthCapture");
        if (skinDepthShader == null)
            if (DebugNormal)
                SuperController.LogMessage("SkinSSS: SSS_SkinDepthCapture not in bundle, depth occlusion disabled");

        skinMaskShader = bundle.LoadAsset<Shader>("SSS_SkinMaskCapture");
        if (skinMaskShader == null)
            if (DebugNormal)
                SuperController.LogMessage("SkinSSS: SSS_SkinMaskCapture not in bundle, painted SSS masks disabled");

        skinWireframeShader = bundle.LoadAsset<Shader>("SSS_SkinWireframe");
        if (skinWireframeShader == null)
            if (DebugNormal)
                SuperController.LogMessage("SkinSSS: SSS_SkinWireframe not in bundle, wireframe debug disabled");

        if (ExperimentalSkinSubdivision)
            LoadSkinSubdivisionAssets();

        assetsReady = true;
        if (DebugNormal)
            SuperController.LogMessage("SkinSSS: Loaded shaders from asset bundle");
        
        // Apply skin shaders if Person targets already resolved and SSS enabled
        RefreshPersonTargets();
        if (enableSSSJSON.val)
            ApplySkinShaders();
    }
    
    private string GetPluginPath()
    {
        string pluginId = storeId;
        if (string.IsNullOrEmpty(pluginId))
        {
            pluginId = "SkinSSS";
        }
        else
        {
            // Extract base ID before any underscore suffix
            int underscoreIndex = pluginId.IndexOf('_');
            if (underscoreIndex > 0)
                pluginId = pluginId.Substring(0, underscoreIndex);
        }
        
        MVRPluginManager pluginManager = manager;
        if (pluginManager == null)
        {
            SuperController.LogError("SkinSSS: Failed to get PluginManager");
            return "";
        }
        
        string pathToScriptFile = pluginManager.GetJSON(true, true)["plugins"][pluginId].Value;
        if (string.IsNullOrEmpty(pathToScriptFile))
        {
            SuperController.LogError("SkinSSS: Could not find plugin path for " + pluginId);
            return "";
        }
        
        int lastSlash = pathToScriptFile.LastIndexOf('/');
        int lastBackslash = pathToScriptFile.LastIndexOf('\\');
        int lastSeparator = Mathf.Max(lastSlash, lastBackslash);
        
        if (lastSeparator > 0)
            return pathToScriptFile.Substring(0, lastSeparator);
        
        return "";
    }

    private string NormalizeTexturePath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return string.Empty;

        return path.Replace(":L", "").Replace("SELF:/", "").Replace('\\', '/').ToLowerInvariant();
    }

    private string GetDefaultTextureFolder()
    {
        string pluginPath = GetPluginPath();
        if (string.IsNullOrEmpty(pluginPath))
            return string.Empty;

        return pluginPath + "/src/Textures";
    }

    private string GetFemaleMaskTextureFolder()
    {
        string textureFolder = GetDefaultTextureFolder();
        if (string.IsNullOrEmpty(textureFolder))
            return string.Empty;

        return textureFolder + "/Female Mask Textures";
    }

    private string GetMaleMaskTextureFolder()
    {
        string textureFolder = GetDefaultTextureFolder();
        if (string.IsNullOrEmpty(textureFolder))
            return string.Empty;

        return textureFolder + "/Male Mask Textures";
    }

    private string GetSkinDetailTextureFolder()
    {
        string textureFolder = GetDefaultTextureFolder();
        if (string.IsNullOrEmpty(textureFolder))
            return string.Empty;

        return textureFolder + "/Skin Detail Textures";
    }

    private void ConfigureTextureUrlBrowse(JSONStorableUrl textureUrl)
    {
        if (textureUrl == null)
            return;

        string defaultTextureFolder = GetDefaultTextureFolder();
        if (string.IsNullOrEmpty(defaultTextureFolder))
            return;

        List<MVR.FileManagementSecure.ShortCut> shortCuts = MVR.FileManagementSecure.FileManagerSecure.GetShortCutsForDirectory(defaultTextureFolder);
        AddBrowseShortcut(shortCuts, "Female Mask Textures", GetFemaleMaskTextureFolder());
        AddBrowseShortcut(shortCuts, "Male Mask Textures", GetMaleMaskTextureFolder());
        AddBrowseShortcut(shortCuts, "Skin Detail Textures", GetSkinDetailTextureFolder());
        AddBrowseShortcut(shortCuts, "Person Textures", CustomPersonTextureFolder);
        textureUrl.shortCuts = shortCuts;
    }

    private void AddBrowseShortcut(List<MVR.FileManagementSecure.ShortCut> shortCuts, string displayName, string path)
    {
        if (shortCuts == null || string.IsNullOrEmpty(path))
            return;

        string normalizedPath = NormalizeTexturePath(path);
        for (int i = 0; i < shortCuts.Count; i++)
        {
            MVR.FileManagementSecure.ShortCut existingShortcut = shortCuts[i];
            if (existingShortcut != null && NormalizeTexturePath(existingShortcut.path) == normalizedPath)
                return;
        }

        MVR.FileManagementSecure.ShortCut shortcut = new MVR.FileManagementSecure.ShortCut();
        shortcut.displayName = displayName;
        shortcut.path = path;
        shortCuts.Add(shortcut);
    }

    private string GetDefaultTessMaskPath(string region)
    {
        string pluginPath = GetPluginPath();
        if (string.IsNullOrEmpty(pluginPath))
            return string.Empty;

        string texturePath = GetFemaleMaskTextureFolder() + "/";
        switch (region)
        {
            case "Face": return texturePath + "faceT.jpg";
            case "Mouth": return texturePath + "mouthT.jpg";
            case "Torso": return texturePath + "torsoT.jpg";
            case "Limbs": return texturePath + "limbsT.jpg";
            case "Genitals": return texturePath + "genitalsT.jpg";
        }

        return string.Empty;
    }

    private string GetDefaultMaskPath(string region)
    {
        string pluginPath = GetPluginPath();
        if (string.IsNullOrEmpty(pluginPath))
            return string.Empty;

        string texturePath = GetFemaleMaskTextureFolder() + "/";
        switch (region)
        {
            case "Face": return texturePath + "faceSSS.jpg";
            case "Mouth": return texturePath + "mouthSSS.jpg";
            case "Torso": return texturePath + "torsoSSS.jpg";
            case "Limbs": return texturePath + "limbsSSS.jpg";
            case "Genitals": return texturePath + "genitalsSSS.jpg";
        }

        return string.Empty;
    }

    private string GetDefaultDetailNormalPath()
    {
        string pluginPath = GetPluginPath();
        if (string.IsNullOrEmpty(pluginPath))
            return string.Empty;

        return GetSkinDetailTextureFolder() + "/Detail3.png";
    }

    private string GetDefaultTessCullOverridePath(string region)
    {
        string pluginPath = GetPluginPath();
        if (string.IsNullOrEmpty(pluginPath))
            return string.Empty;

        string texturePath = GetFemaleMaskTextureFolder() + "/";
        switch (region)
        {
            case "Face": return texturePath + "faceOT.jpg";
            case "Mouth": return texturePath + "mouthOT.jpg";
            case "Torso": return texturePath + "torsoOT.jpg";
            case "Limbs": return texturePath + "limbsOT.jpg";
            case "Genitals": return texturePath + "genitalsOT.jpg";
        }

        return string.Empty;
    }

    private string GetDefaultMaleMaskPath(string region)
    {
        string texturePath = GetMaleMaskTextureFolder();
        if (string.IsNullOrEmpty(texturePath))
            return string.Empty;

        texturePath += "/";
        switch (region)
        {
            case "Face": return texturePath + "faceSSS.jpg";
            case "Torso": return texturePath + "torsoSSS.jpg";
            case "Mouth": return texturePath + "Inclusion.jpg";
            case "Limbs": return texturePath + "Inclusion.jpg";
            case "Genitals": return texturePath + "Inclusion.jpg";
        }

        return string.Empty;
    }

    private string GetDefaultMaleTessMaskPath(string region)
    {
        string texturePath = GetMaleMaskTextureFolder();
        if (string.IsNullOrEmpty(texturePath))
            return string.Empty;

        texturePath += "/";
        switch (region)
        {
            case "Face": return texturePath + "faceT.jpg";
            case "Torso": return texturePath + "torsoT.jpg";
            case "Mouth": return texturePath + "Inclusion.jpg";
            case "Limbs": return texturePath + "Inclusion.jpg";
            case "Genitals": return texturePath + "Inclusion.jpg";
        }

        return string.Empty;
    }

    private string GetDefaultMaleTessCullOverridePath(string region)
    {
        if (region != "Face" && region != "Mouth" && region != "Torso" && region != "Limbs" && region != "Genitals")
            return string.Empty;

        string texturePath = GetMaleMaskTextureFolder();
        if (string.IsNullOrEmpty(texturePath))
            return string.Empty;

        return texturePath + "/Exclusion.jpg";
    }

    private string GetLegacyDefaultMaskPath(string region)
    {
        string texturePath = GetDefaultTextureFolder();
        if (string.IsNullOrEmpty(texturePath))
            return string.Empty;

        texturePath += "/";
        switch (region)
        {
            case "Face": return texturePath + "faceSSS.jpg";
            case "Mouth": return texturePath + "mouthSSS.jpg";
            case "Torso": return texturePath + "torsoSSS.jpg";
            case "Limbs": return texturePath + "limbsSSS.jpg";
            case "Genitals": return texturePath + "genitalsSSS.jpg";
        }

        return string.Empty;
    }

    private string GetLegacyDefaultTessMaskPath(string region)
    {
        string texturePath = GetDefaultTextureFolder();
        if (string.IsNullOrEmpty(texturePath))
            return string.Empty;

        texturePath += "/";
        switch (region)
        {
            case "Face": return texturePath + "faceT.jpg";
            case "Mouth": return texturePath + "mouthT.jpg";
            case "Torso": return texturePath + "torsoT.jpg";
            case "Limbs": return texturePath + "limbsT.jpg";
            case "Genitals": return texturePath + "genitalsT.jpg";
        }

        return string.Empty;
    }

    private string GetLegacyDefaultTessCullOverridePath(string region)
    {
        string texturePath = GetDefaultTextureFolder();
        if (string.IsNullOrEmpty(texturePath))
            return string.Empty;

        texturePath += "/";
        switch (region)
        {
            case "Face": return texturePath + "faceOT.jpg";
            case "Mouth": return texturePath + "mouthOT.jpg";
            case "Torso": return texturePath + "torsoOT.jpg";
            case "Limbs": return texturePath + "limbsOT.jpg";
            case "Genitals": return texturePath + "genitalsOT.jpg";
        }

        return string.Empty;
    }

    private string GetLegacyDefaultDetailNormalPath()
    {
        string texturePath = GetDefaultTextureFolder();
        if (string.IsNullOrEmpty(texturePath))
            return string.Empty;

        return texturePath + "/Detail3.png";
    }

    private bool IsLegacyDefaultMaskPath(string url, string region)
    {
        string normalizedLegacy = NormalizeTexturePath(GetLegacyDefaultMaskPath(region));
        return !string.IsNullOrEmpty(normalizedLegacy) && NormalizeTexturePath(url) == normalizedLegacy;
    }

    private bool IsLegacyDefaultTessMaskPath(string url, string region)
    {
        string normalizedLegacy = NormalizeTexturePath(GetLegacyDefaultTessMaskPath(region));
        return !string.IsNullOrEmpty(normalizedLegacy) && NormalizeTexturePath(url) == normalizedLegacy;
    }

    private bool IsLegacyDefaultTessCullOverridePath(string url, string region)
    {
        string normalizedLegacy = NormalizeTexturePath(GetLegacyDefaultTessCullOverridePath(region));
        return !string.IsNullOrEmpty(normalizedLegacy) && NormalizeTexturePath(url) == normalizedLegacy;
    }

    private bool IsLegacyDefaultDetailNormalPath(string url)
    {
        string normalizedLegacy = NormalizeTexturePath(GetLegacyDefaultDetailNormalPath());
        return !string.IsNullOrEmpty(normalizedLegacy) && NormalizeTexturePath(url) == normalizedLegacy;
    }

    private bool IsDefaultTessMaskPath(string url, string region)
    {
        string normalizedUrl = NormalizeTexturePath(url);
        string normalizedDefault = NormalizeTexturePath(GetDefaultTessMaskPath(region));
        return !string.IsNullOrEmpty(normalizedDefault) && normalizedUrl == normalizedDefault;
    }

    private bool IsDefaultDetailNormalPath(string url)
    {
        string normalizedUrl = NormalizeTexturePath(url);
        string normalizedDefault = NormalizeTexturePath(GetDefaultDetailNormalPath());
        return !string.IsNullOrEmpty(normalizedDefault) && normalizedUrl == normalizedDefault;
    }

    private bool IsDefaultMaleMaskPath(string url, string region)
    {
        string normalizedUrl = NormalizeTexturePath(url);
        string normalizedDefault = NormalizeTexturePath(GetDefaultMaleMaskPath(region));
        return !string.IsNullOrEmpty(normalizedDefault) && normalizedUrl == normalizedDefault;
    }

    private bool IsDefaultMaleTessMaskPath(string url, string region)
    {
        string normalizedUrl = NormalizeTexturePath(url);
        string normalizedDefault = NormalizeTexturePath(GetDefaultMaleTessMaskPath(region));
        return !string.IsNullOrEmpty(normalizedDefault) && normalizedUrl == normalizedDefault;
    }

    private bool IsDefaultMaleTessCullOverridePath(string url, string region)
    {
        string normalizedUrl = NormalizeTexturePath(url);
        string normalizedDefault = NormalizeTexturePath(GetDefaultMaleTessCullOverridePath(region));
        return !string.IsNullOrEmpty(normalizedDefault) && normalizedUrl == normalizedDefault;
    }

    private void ClearAllMasks()
    {
        if (maskFaceURL != null) maskFaceURL.val = GetDefaultMaskPath("Face");
        if (maskMouthURL != null) maskMouthURL.val = GetDefaultMaskPath("Mouth");
        if (maskTorsoURL != null) maskTorsoURL.val = GetDefaultMaskPath("Torso");
        if (maskLimbsURL != null) maskLimbsURL.val = GetDefaultMaskPath("Limbs");
        if (maskGenitalsURL != null) maskGenitalsURL.val = GetDefaultMaskPath("Genitals");
    }

    private void ClearAllTessMasks()
    {
        if (tessMaskFaceURL != null) tessMaskFaceURL.val = GetDefaultTessMaskPath("Face");
        if (tessMaskMouthURL != null) tessMaskMouthURL.val = GetDefaultTessMaskPath("Mouth");
        if (tessMaskTorsoURL != null) tessMaskTorsoURL.val = GetDefaultTessMaskPath("Torso");
        if (tessMaskLimbsURL != null) tessMaskLimbsURL.val = GetDefaultTessMaskPath("Limbs");
        if (tessMaskGenitalsURL != null) tessMaskGenitalsURL.val = GetDefaultTessMaskPath("Genitals");
    }

    private void ClearAllTessCullOverrideMasks()
    {
        if (tessCullOverrideFaceURL != null) tessCullOverrideFaceURL.val = GetDefaultTessCullOverridePath("Face");
        if (tessCullOverrideMouthURL != null) tessCullOverrideMouthURL.val = GetDefaultTessCullOverridePath("Mouth");
        if (tessCullOverrideTorsoURL != null) tessCullOverrideTorsoURL.val = GetDefaultTessCullOverridePath("Torso");
        if (tessCullOverrideLimbsURL != null) tessCullOverrideLimbsURL.val = GetDefaultTessCullOverridePath("Limbs");
        if (tessCullOverrideGenitalsURL != null) tessCullOverrideGenitalsURL.val = GetDefaultTessCullOverridePath("Genitals");
    }

    private void ClearAllMaleMasks()
    {
        if (maleMaskFaceURL != null) maleMaskFaceURL.val = GetDefaultMaleMaskPath("Face");
        if (maleMaskMouthURL != null) maleMaskMouthURL.val = GetDefaultMaleMaskPath("Mouth");
        if (maleMaskTorsoURL != null) maleMaskTorsoURL.val = GetDefaultMaleMaskPath("Torso");
        if (maleMaskLimbsURL != null) maleMaskLimbsURL.val = GetDefaultMaleMaskPath("Limbs");
        if (maleMaskGenitalsURL != null) maleMaskGenitalsURL.val = GetDefaultMaleMaskPath("Genitals");
    }

    private void ClearAllMaleTessMasks()
    {
        if (maleTessMaskFaceURL != null) maleTessMaskFaceURL.val = GetDefaultMaleTessMaskPath("Face");
        if (maleTessMaskMouthURL != null) maleTessMaskMouthURL.val = GetDefaultMaleTessMaskPath("Mouth");
        if (maleTessMaskTorsoURL != null) maleTessMaskTorsoURL.val = GetDefaultMaleTessMaskPath("Torso");
        if (maleTessMaskLimbsURL != null) maleTessMaskLimbsURL.val = GetDefaultMaleTessMaskPath("Limbs");
        if (maleTessMaskGenitalsURL != null) maleTessMaskGenitalsURL.val = GetDefaultMaleTessMaskPath("Genitals");
    }

    private void ClearAllMaleTessCullOverrideMasks()
    {
        if (maleTessCullOverrideFaceURL != null) maleTessCullOverrideFaceURL.val = GetDefaultMaleTessCullOverridePath("Face");
        if (maleTessCullOverrideMouthURL != null) maleTessCullOverrideMouthURL.val = GetDefaultMaleTessCullOverridePath("Mouth");
        if (maleTessCullOverrideTorsoURL != null) maleTessCullOverrideTorsoURL.val = GetDefaultMaleTessCullOverridePath("Torso");
        if (maleTessCullOverrideLimbsURL != null) maleTessCullOverrideLimbsURL.val = GetDefaultMaleTessCullOverridePath("Limbs");
        if (maleTessCullOverrideGenitalsURL != null) maleTessCullOverrideGenitalsURL.val = GetDefaultMaleTessCullOverridePath("Genitals");
    }

    private void ClearAllDetailNormalTextures()
    {
        string defaultPath = GetDefaultDetailNormalPath();
        if (detailNormalURL != null && detailNormalURL.val != defaultPath)
            detailNormalURL.val = defaultPath;
        else
            OnDetailNormalTextureChanged(defaultPath);
    }

    private void OnTessMaskTextureChanged(string url, string region)
    {
        if (string.IsNullOrEmpty(url))
        {
            SetTessMaskTexture(region, null);
            StartCoroutine(EnsureDefaultTessMaskTexturesLoaded());
            return;
        }

        if (IsLegacyDefaultTessMaskPath(url, region))
            url = GetDefaultTessMaskPath(region);

        if (IsDefaultTessMaskPath(url, region))
        {
            SetTessMaskTexture(region, null);
            StartCoroutine(EnsureDefaultTessMaskTexturesLoaded());
            return;
        }

        StartCoroutine(LoadTessMaskTextureCoroutine(url, region));
    }

    private void OnTessCullOverrideTextureChanged(string url, string region)
    {
        if (string.IsNullOrEmpty(url))
        {
            SetTessCullOverrideTexture(region, null);
            return;
        }

        if (IsLegacyDefaultTessCullOverridePath(url, region))
            url = GetDefaultTessCullOverridePath(region);

        StartCoroutine(LoadTessCullOverrideTextureCoroutine(url, region));
    }

    private void OnMaskTextureChanged(string url, string region)
    {
        if (string.IsNullOrEmpty(url))
        {
            SetMaskTexture(region, null);
            return;
        }

        if (IsLegacyDefaultMaskPath(url, region))
            url = GetDefaultMaskPath(region);

        StartCoroutine(LoadMaskTextureCoroutine(url, region));
    }

    private void OnDetailNormalTextureChanged(string url)
    {
        if (string.IsNullOrEmpty(url))
        {
            SetDetailNormalTexture(null);
            return;
        }

        if (IsLegacyDefaultDetailNormalPath(url))
            url = GetDefaultDetailNormalPath();

        StartCoroutine(LoadDetailNormalTextureCoroutine(url, IsDefaultDetailNormalPath(url)));
    }

    private void OnMaleMaskTextureChanged(string url, string region)
    {
        if (string.IsNullOrEmpty(url) || IsDefaultMaleMaskPath(url, region))
        {
            SetMaleMaskTexture(region, null);
            StartCoroutine(EnsureMaleDefaultMaskTexturesLoaded());
            return;
        }

        StartCoroutine(LoadMaleTextureCoroutine(url, region, "SSS"));
    }

    private void OnMaleTessMaskTextureChanged(string url, string region)
    {
        if (string.IsNullOrEmpty(url) || IsDefaultMaleTessMaskPath(url, region))
        {
            SetMaleTessMaskTexture(region, null);
            StartCoroutine(EnsureMaleDefaultMaskTexturesLoaded());
            return;
        }

        StartCoroutine(LoadMaleTextureCoroutine(url, region, "Tess"));
    }

    private void OnMaleTessCullOverrideTextureChanged(string url, string region)
    {
        if (string.IsNullOrEmpty(url) || IsDefaultMaleTessCullOverridePath(url, region))
        {
            SetMaleTessCullOverrideTexture(region, null);
            StartCoroutine(EnsureMaleDefaultMaskTexturesLoaded());
            return;
        }

        StartCoroutine(LoadMaleTextureCoroutine(url, region, "Override"));
    }

    private IEnumerator LoadMaskTextureCoroutine(string url, string region)
    {
        string path = url.Replace(":L", "").Replace("SELF:/", "");
        if (!MVR.FileManagementSecure.FileManagerSecure.FileExists(path))
        {
            SuperController.LogError("SkinSSS: SSS mask file not found - " + path);
            yield break;
        }

        bool loadComplete = false;
        Texture2D loadedTex = null;

        var queuedImage = new ImageLoaderThreaded.QueuedImage
        {
            imgPath = path,
            createMipMaps = true,
            compress = false,
            linear = true,
            callback = (ImageLoaderThreaded.QueuedImage qi) =>
            {
                if (!qi.hadError && qi.tex != null)
                {
                    loadedTex = qi.tex;
                    loadedTex.wrapMode = TextureWrapMode.Clamp;
                    loadedTex.filterMode = FilterMode.Bilinear;
                }
                else if (qi.hadError)
                {
                    SuperController.LogError("SkinSSS: Error loading SSS mask - " + qi.errorText);
                }
                loadComplete = true;
            }
        };

        ImageLoaderThreaded.singleton.QueueImage(queuedImage);

        while (!loadComplete)
            yield return null;

        SetMaskTexture(region, loadedTex);
    }

    private IEnumerator LoadDetailNormalTextureCoroutine(string url, bool allowMissing)
    {
        string path = url.Replace(":L", "").Replace("SELF:/", "");
        if (!MVR.FileManagementSecure.FileManagerSecure.FileExists(path))
        {
            SetDetailNormalTexture(null);
            if (!allowMissing)
                SuperController.LogError("SkinSSS: Detail normal map file not found - " + path);
            yield break;
        }

        bool loadComplete = false;
        Texture2D loadedTex = null;

        var queuedImage = new ImageLoaderThreaded.QueuedImage
        {
            imgPath = path,
            createMipMaps = true,
            compress = false,
            linear = true,
            callback = (ImageLoaderThreaded.QueuedImage qi) =>
            {
                if (!qi.hadError && qi.tex != null)
                {
                    loadedTex = qi.tex;
                    loadedTex.wrapMode = TextureWrapMode.Repeat;
                    loadedTex.filterMode = FilterMode.Trilinear;
                    loadedTex.anisoLevel = 4;
                }
                else if (qi.hadError)
                {
                    SuperController.LogError("SkinSSS: Error loading detail normal map - " + qi.errorText);
                }
                loadComplete = true;
            }
        };

        ImageLoaderThreaded.singleton.QueueImage(queuedImage);

        while (!loadComplete)
            yield return null;

        SetDetailNormalTexture(loadedTex);
    }

    private IEnumerator EnsureDefaultTextureSetLoaded()
    {
        if (defaultTextureSetLoaded || defaultTextureSetLoading)
            yield break;

        defaultTextureSetLoading = true;
        BeginMaskTextureBatch();
        yield return StartCoroutine(EnsureDefaultMaskTexturesLoaded());
        yield return StartCoroutine(EnsureDefaultTessMaskTexturesLoaded());
        yield return StartCoroutine(EnsureDefaultTessCullOverrideTexturesLoaded());
        yield return StartCoroutine(EnsureMaleDefaultMaskTexturesLoaded());
        yield return StartCoroutine(EnsureDetailNormalTexturesLoaded());
        defaultTextureSetLoading = false;
        defaultTextureSetLoaded = true;
        EndMaskTextureBatch();
    }

    private void BeginMaskTextureBatch()
    {
        maskTextureBatchDepth++;
    }

    private void EndMaskTextureBatch()
    {
        if (maskTextureBatchDepth > 0)
            maskTextureBatchDepth--;

        if (maskTextureBatchDepth != 0 || !maskTextureParamsDirty)
            return;

        maskTextureParamsDirty = false;
        OnMaskTextureParamsChanged();
    }

    private void OnMaskTextureParamsChanged()
    {
        if (maskTextureBatchDepth > 0)
        {
            maskTextureParamsDirty = true;
            return;
        }

        RequestDebugMasksLog();
        UpdateSkinMaterialParams();
    }

    private IEnumerator LoadTessMaskTextureCoroutine(string url, string region)
    {
        string path = url.Replace(":L", "").Replace("SELF:/", "");
        if (!MVR.FileManagementSecure.FileManagerSecure.FileExists(path))
        {
            SuperController.LogError("SkinSSS: Tessellation mask file not found - " + path);
            yield break;
        }

        bool loadComplete = false;
        Texture2D loadedTex = null;

        var queuedImage = new ImageLoaderThreaded.QueuedImage
        {
            imgPath = path,
            createMipMaps = true,
            compress = false,
            linear = true,
            callback = (ImageLoaderThreaded.QueuedImage qi) =>
            {
                if (!qi.hadError && qi.tex != null)
                {
                    loadedTex = qi.tex;
                    loadedTex.wrapMode = TextureWrapMode.Clamp;
                    loadedTex.filterMode = FilterMode.Bilinear;
                }
                else if (qi.hadError)
                {
                    SuperController.LogError("SkinSSS: Error loading tessellation mask - " + qi.errorText);
                }
                loadComplete = true;
            }
        };

        ImageLoaderThreaded.singleton.QueueImage(queuedImage);

        while (!loadComplete)
            yield return null;

        SetTessMaskTexture(region, loadedTex);
    }

    private IEnumerator LoadTessCullOverrideTextureCoroutine(string url, string region)
    {
        string path = url.Replace(":L", "").Replace("SELF:/", "");
        if (!MVR.FileManagementSecure.FileManagerSecure.FileExists(path))
        {
            SuperController.LogError("SkinSSS: Tessellation cull override mask file not found - " + path);
            yield break;
        }

        bool loadComplete = false;
        Texture2D loadedTex = null;

        var queuedImage = new ImageLoaderThreaded.QueuedImage
        {
            imgPath = path,
            createMipMaps = true,
            compress = false,
            linear = true,
            callback = (ImageLoaderThreaded.QueuedImage qi) =>
            {
                if (!qi.hadError && qi.tex != null)
                {
                    loadedTex = qi.tex;
                    loadedTex.wrapMode = TextureWrapMode.Clamp;
                    loadedTex.filterMode = FilterMode.Bilinear;
                }
                else if (qi.hadError)
                {
                    SuperController.LogError("SkinSSS: Error loading tessellation cull override mask - " + qi.errorText);
                }
                loadComplete = true;
            }
        };

        ImageLoaderThreaded.singleton.QueueImage(queuedImage);

        while (!loadComplete)
            yield return null;

        SetTessCullOverrideTexture(region, loadedTex);
    }

    private IEnumerator EnsureDefaultTessMaskTexturesLoaded()
    {
        if (defaultTessMaskTexturesLoaded || defaultTessMaskTexturesLoading)
        {
            if (defaultTessMaskTexturesLoaded)
                UpdateSkinMaterialParams();
            yield break;
        }

        defaultTessMaskTexturesLoading = true;

        yield return StartCoroutine(LoadDefaultTessMaskTexture(GetDefaultTessMaskPath("Face"), "Face"));
        yield return StartCoroutine(LoadDefaultTessMaskTexture(GetDefaultTessMaskPath("Mouth"), "Mouth"));
        yield return StartCoroutine(LoadDefaultTessMaskTexture(GetDefaultTessMaskPath("Torso"), "Torso"));
        yield return StartCoroutine(LoadDefaultTessMaskTexture(GetDefaultTessMaskPath("Limbs"), "Limbs"));
        yield return StartCoroutine(LoadDefaultTessMaskTexture(GetDefaultTessMaskPath("Genitals"), "Genitals"));

        defaultTessMaskTexturesLoading = false;
        defaultTessMaskTexturesLoaded = true;
        OnMaskTextureParamsChanged();
    }

    private IEnumerator EnsureDefaultMaskTexturesLoaded()
    {
        string facePath = maskFaceURL != null && !string.IsNullOrEmpty(maskFaceURL.val) ? maskFaceURL.val : GetDefaultMaskPath("Face");
        if (IsLegacyDefaultMaskPath(facePath, "Face"))
            facePath = GetDefaultMaskPath("Face");
        if (maskFaceTex == null && !string.IsNullOrEmpty(facePath))
            yield return StartCoroutine(LoadMaskTextureCoroutine(facePath, "Face"));

        string mouthPath = maskMouthURL != null && !string.IsNullOrEmpty(maskMouthURL.val) ? maskMouthURL.val : GetDefaultMaskPath("Mouth");
        if (IsLegacyDefaultMaskPath(mouthPath, "Mouth"))
            mouthPath = GetDefaultMaskPath("Mouth");
        if (maskMouthTex == null && !string.IsNullOrEmpty(mouthPath) && MVR.FileManagementSecure.FileManagerSecure.FileExists(mouthPath.Replace(":L", "").Replace("SELF:/", "")))
            yield return StartCoroutine(LoadMaskTextureCoroutine(mouthPath, "Mouth"));

        string torsoPath = maskTorsoURL != null && !string.IsNullOrEmpty(maskTorsoURL.val) ? maskTorsoURL.val : GetDefaultMaskPath("Torso");
        if (IsLegacyDefaultMaskPath(torsoPath, "Torso"))
            torsoPath = GetDefaultMaskPath("Torso");
        if (maskTorsoTex == null && !string.IsNullOrEmpty(torsoPath))
            yield return StartCoroutine(LoadMaskTextureCoroutine(torsoPath, "Torso"));

        string limbsPath = maskLimbsURL != null && !string.IsNullOrEmpty(maskLimbsURL.val) ? maskLimbsURL.val : GetDefaultMaskPath("Limbs");
        if (IsLegacyDefaultMaskPath(limbsPath, "Limbs"))
            limbsPath = GetDefaultMaskPath("Limbs");
        if (maskLimbsTex == null && !string.IsNullOrEmpty(limbsPath))
            yield return StartCoroutine(LoadMaskTextureCoroutine(limbsPath, "Limbs"));

        string genitalsPath = maskGenitalsURL != null && !string.IsNullOrEmpty(maskGenitalsURL.val) ? maskGenitalsURL.val : GetDefaultMaskPath("Genitals");
        if (IsLegacyDefaultMaskPath(genitalsPath, "Genitals"))
            genitalsPath = GetDefaultMaskPath("Genitals");
        if (maskGenitalsTex == null && !string.IsNullOrEmpty(genitalsPath))
            yield return StartCoroutine(LoadMaskTextureCoroutine(genitalsPath, "Genitals"));
    }

    private IEnumerator EnsureDefaultTessCullOverrideTexturesLoaded()
    {
        string facePath = GetDefaultTessCullOverridePath("Face");
        if (tessCullOverrideFaceTex == null && !string.IsNullOrEmpty(facePath))
            yield return StartCoroutine(LoadTessCullOverrideTextureCoroutine(facePath, "Face"));

        string mouthPath = GetDefaultTessCullOverridePath("Mouth");
        if (tessCullOverrideMouthTex == null && !string.IsNullOrEmpty(mouthPath) && MVR.FileManagementSecure.FileManagerSecure.FileExists(mouthPath.Replace(":L", "").Replace("SELF:/", "")))
            yield return StartCoroutine(LoadTessCullOverrideTextureCoroutine(mouthPath, "Mouth"));

        string torsoPath = GetDefaultTessCullOverridePath("Torso");
        if (tessCullOverrideTorsoTex == null && !string.IsNullOrEmpty(torsoPath))
            yield return StartCoroutine(LoadTessCullOverrideTextureCoroutine(torsoPath, "Torso"));

        string limbsPath = GetDefaultTessCullOverridePath("Limbs");
        if (tessCullOverrideLimbsTex == null && !string.IsNullOrEmpty(limbsPath))
            yield return StartCoroutine(LoadTessCullOverrideTextureCoroutine(limbsPath, "Limbs"));

        string genitalsPath = GetDefaultTessCullOverridePath("Genitals");
        if (tessCullOverrideGenitalsTex == null && !string.IsNullOrEmpty(genitalsPath))
            yield return StartCoroutine(LoadTessCullOverrideTextureCoroutine(genitalsPath, "Genitals"));
    }

    private IEnumerator EnsureMaleDefaultMaskTexturesLoaded()
    {
        if (maleDefaultMaskTexturesLoaded || maleDefaultMaskTexturesLoading)
        {
            if (maleDefaultMaskTexturesLoaded)
                UpdateSkinMaterialParams();
            yield break;
        }

        maleDefaultMaskTexturesLoading = true;

        yield return StartCoroutine(LoadMaleDefaultTexture(GetDefaultMaleMaskPath("Face"), "MaskFace"));
        yield return StartCoroutine(LoadMaleDefaultTexture(GetDefaultMaleMaskPath("Torso"), "MaskTorso"));
        yield return StartCoroutine(LoadMaleDefaultTexture(GetDefaultMaleTessMaskPath("Face"), "TessFace"));
        yield return StartCoroutine(LoadMaleDefaultTexture(GetDefaultMaleTessMaskPath("Torso"), "TessTorso"));
        yield return StartCoroutine(LoadMaleDefaultTexture(GetDefaultMaleMaskPath("Mouth"), "Inclusion"));
        yield return StartCoroutine(LoadMaleDefaultTexture(GetDefaultMaleTessCullOverridePath("Face"), "Exclusion"));

        maleDefaultMaskTexturesLoading = false;
        maleDefaultMaskTexturesLoaded = true;
        OnMaskTextureParamsChanged();
    }

    private IEnumerator EnsureDetailNormalTexturesLoaded()
    {
        string detailPath = detailNormalURL != null && !string.IsNullOrEmpty(detailNormalURL.val) ? detailNormalURL.val : GetDefaultDetailNormalPath();
        if (IsLegacyDefaultDetailNormalPath(detailPath))
            detailPath = GetDefaultDetailNormalPath();
        if (detailNormalTex == null && !string.IsNullOrEmpty(detailPath))
            yield return StartCoroutine(LoadDetailNormalTextureCoroutine(detailPath, IsDefaultDetailNormalPath(detailPath)));
    }

    private IEnumerator LoadDefaultTessMaskTexture(string path, string region)
    {
        if (string.IsNullOrEmpty(path) || !MVR.FileManagementSecure.FileManagerSecure.FileExists(path))
            yield break;

        bool loadComplete = false;
        Texture2D loadedTex = null;

        var queuedImage = new ImageLoaderThreaded.QueuedImage
        {
            imgPath = path,
            createMipMaps = true,
            compress = false,
            linear = true,
            callback = (ImageLoaderThreaded.QueuedImage qi) =>
            {
                if (!qi.hadError && qi.tex != null)
                {
                    loadedTex = qi.tex;
                    loadedTex.wrapMode = TextureWrapMode.Clamp;
                    loadedTex.filterMode = FilterMode.Bilinear;
                }
                else if (qi.hadError)
                {
                    SuperController.LogError("SkinSSS: Error loading default tessellation mask - " + qi.errorText);
                }
                loadComplete = true;
            }
        };

        ImageLoaderThreaded.singleton.QueueImage(queuedImage);

        while (!loadComplete)
            yield return null;

        SetDefaultTessMaskTexture(region, loadedTex);
    }

    private IEnumerator LoadMaleDefaultTexture(string path, string slot)
    {
        if (string.IsNullOrEmpty(path) || !MVR.FileManagementSecure.FileManagerSecure.FileExists(path))
            yield break;

        bool loadComplete = false;
        Texture2D loadedTex = null;

        var queuedImage = new ImageLoaderThreaded.QueuedImage
        {
            imgPath = path,
            createMipMaps = true,
            compress = false,
            linear = true,
            callback = (ImageLoaderThreaded.QueuedImage qi) =>
            {
                if (!qi.hadError && qi.tex != null)
                {
                    loadedTex = qi.tex;
                    loadedTex.wrapMode = TextureWrapMode.Clamp;
                    loadedTex.filterMode = FilterMode.Bilinear;
                }
                else if (qi.hadError)
                {
                    SuperController.LogError("SkinSSS: Error loading male default mask texture - " + qi.errorText);
                }
                loadComplete = true;
            }
        };

        ImageLoaderThreaded.singleton.QueueImage(queuedImage);

        while (!loadComplete)
            yield return null;

        SetMaleDefaultTexture(slot, loadedTex);
    }

    private IEnumerator LoadMaleTextureCoroutine(string url, string region, string slot)
    {
        string path = url.Replace(":L", "").Replace("SELF:/", "");
        if (!MVR.FileManagementSecure.FileManagerSecure.FileExists(path))
        {
            SuperController.LogError("SkinSSS: Male " + slot + " mask file not found - " + path);
            yield break;
        }

        bool loadComplete = false;
        Texture2D loadedTex = null;

        var queuedImage = new ImageLoaderThreaded.QueuedImage
        {
            imgPath = path,
            createMipMaps = true,
            compress = false,
            linear = true,
            callback = (ImageLoaderThreaded.QueuedImage qi) =>
            {
                if (!qi.hadError && qi.tex != null)
                {
                    loadedTex = qi.tex;
                    loadedTex.wrapMode = TextureWrapMode.Clamp;
                    loadedTex.filterMode = FilterMode.Bilinear;
                }
                else if (qi.hadError)
                {
                    SuperController.LogError("SkinSSS: Error loading male " + slot + " mask texture - " + qi.errorText);
                }
                loadComplete = true;
            }
        };

        ImageLoaderThreaded.singleton.QueueImage(queuedImage);

        while (!loadComplete)
            yield return null;

        if (slot == "SSS")
            SetMaleMaskTexture(region, loadedTex);
        else if (slot == "Tess")
            SetMaleTessMaskTexture(region, loadedTex);
        else
            SetMaleTessCullOverrideTexture(region, loadedTex);
    }

    private void SetMaleDefaultTexture(string slot, Texture2D tex)
    {
        Texture2D oldTex = null;
        switch (slot)
        {
            case "MaskFace": oldTex = maleDefaultMaskFaceTex; maleDefaultMaskFaceTex = tex; break;
            case "MaskTorso": oldTex = maleDefaultMaskTorsoTex; maleDefaultMaskTorsoTex = tex; break;
            case "TessFace": oldTex = maleDefaultTessMaskFaceTex; maleDefaultTessMaskFaceTex = tex; break;
            case "TessTorso": oldTex = maleDefaultTessMaskTorsoTex; maleDefaultTessMaskTorsoTex = tex; break;
            case "Inclusion": oldTex = maleDefaultInclusionTex; maleDefaultInclusionTex = tex; break;
            case "Exclusion": oldTex = maleDefaultExclusionTex; maleDefaultExclusionTex = tex; break;
        }

        if (oldTex != null && oldTex != tex)
            Destroy(oldTex);
    }

    private void SetMaleMaskTexture(string region, Texture2D tex)
    {
        Texture2D oldTex = null;
        switch (region)
        {
            case "Face": oldTex = maleMaskFaceTex; maleMaskFaceTex = tex; break;
            case "Mouth": oldTex = maleMaskMouthTex; maleMaskMouthTex = tex; break;
            case "Torso": oldTex = maleMaskTorsoTex; maleMaskTorsoTex = tex; break;
            case "Limbs": oldTex = maleMaskLimbsTex; maleMaskLimbsTex = tex; break;
            case "Genitals": oldTex = maleMaskGenitalsTex; maleMaskGenitalsTex = tex; break;
        }

        if (oldTex != null && oldTex != tex)
            Destroy(oldTex);

        OnMaskTextureParamsChanged();
    }

    private void SetMaleTessMaskTexture(string region, Texture2D tex)
    {
        Texture2D oldTex = null;
        switch (region)
        {
            case "Face": oldTex = maleTessMaskFaceTex; maleTessMaskFaceTex = tex; break;
            case "Mouth": oldTex = maleTessMaskMouthTex; maleTessMaskMouthTex = tex; break;
            case "Torso": oldTex = maleTessMaskTorsoTex; maleTessMaskTorsoTex = tex; break;
            case "Limbs": oldTex = maleTessMaskLimbsTex; maleTessMaskLimbsTex = tex; break;
            case "Genitals": oldTex = maleTessMaskGenitalsTex; maleTessMaskGenitalsTex = tex; break;
        }

        if (oldTex != null && oldTex != tex)
            Destroy(oldTex);

        OnMaskTextureParamsChanged();
    }

    private void SetMaleTessCullOverrideTexture(string region, Texture2D tex)
    {
        Texture2D oldTex = null;
        switch (region)
        {
            case "Face": oldTex = maleTessCullOverrideFaceTex; maleTessCullOverrideFaceTex = tex; break;
            case "Mouth": oldTex = maleTessCullOverrideMouthTex; maleTessCullOverrideMouthTex = tex; break;
            case "Torso": oldTex = maleTessCullOverrideTorsoTex; maleTessCullOverrideTorsoTex = tex; break;
            case "Limbs": oldTex = maleTessCullOverrideLimbsTex; maleTessCullOverrideLimbsTex = tex; break;
            case "Genitals": oldTex = maleTessCullOverrideGenitalsTex; maleTessCullOverrideGenitalsTex = tex; break;
        }

        if (oldTex != null && oldTex != tex)
            Destroy(oldTex);

        OnMaskTextureParamsChanged();
    }

    private void SetDefaultTessMaskTexture(string region, Texture2D tex)
    {
        Texture2D oldTex = null;
        switch (region)
        {
            case "Face": oldTex = defaultTessMaskFaceTex; defaultTessMaskFaceTex = tex; break;
            case "Mouth": oldTex = defaultTessMaskMouthTex; defaultTessMaskMouthTex = tex; break;
            case "Torso": oldTex = defaultTessMaskTorsoTex; defaultTessMaskTorsoTex = tex; break;
            case "Limbs": oldTex = defaultTessMaskLimbsTex; defaultTessMaskLimbsTex = tex; break;
            case "Genitals": oldTex = defaultTessMaskGenitalsTex; defaultTessMaskGenitalsTex = tex; break;
        }

        if (oldTex != null && oldTex != tex)
            Destroy(oldTex);
    }

    private void SetMaskTexture(string region, Texture2D tex)
    {
        Texture2D oldTex = null;
        switch (region)
        {
            case "Face": oldTex = maskFaceTex; maskFaceTex = tex; break;
            case "Mouth": oldTex = maskMouthTex; maskMouthTex = tex; break;
            case "Torso": oldTex = maskTorsoTex; maskTorsoTex = tex; break;
            case "Limbs": oldTex = maskLimbsTex; maskLimbsTex = tex; break;
            case "Genitals": oldTex = maskGenitalsTex; maskGenitalsTex = tex; break;
        }

        if (oldTex != null && oldTex != tex)
            Destroy(oldTex);

        OnMaskTextureParamsChanged();
    }

    private void SetDetailNormalTexture(Texture2D tex)
    {
        Texture2D oldTex = detailNormalTex;
        detailNormalTex = tex;

        if (oldTex != null && oldTex != tex)
            Destroy(oldTex);

        if (oldTex != tex)
            UpdateSkinMaterialParams();
    }

    private void SetTessMaskTexture(string region, Texture2D tex)
    {
        Texture2D oldTex = null;
        switch (region)
        {
            case "Face": oldTex = tessMaskFaceTex; tessMaskFaceTex = tex; break;
            case "Mouth": oldTex = tessMaskMouthTex; tessMaskMouthTex = tex; break;
            case "Torso": oldTex = tessMaskTorsoTex; tessMaskTorsoTex = tex; break;
            case "Limbs": oldTex = tessMaskLimbsTex; tessMaskLimbsTex = tex; break;
            case "Genitals": oldTex = tessMaskGenitalsTex; tessMaskGenitalsTex = tex; break;
        }

        if (oldTex != null && oldTex != tex)
            Destroy(oldTex);

        OnMaskTextureParamsChanged();
    }

    private void SetTessCullOverrideTexture(string region, Texture2D tex)
    {
        Texture2D oldTex = null;
        switch (region)
        {
            case "Face": oldTex = tessCullOverrideFaceTex; tessCullOverrideFaceTex = tex; break;
            case "Mouth": oldTex = tessCullOverrideMouthTex; tessCullOverrideMouthTex = tex; break;
            case "Torso": oldTex = tessCullOverrideTorsoTex; tessCullOverrideTorsoTex = tex; break;
            case "Limbs": oldTex = tessCullOverrideLimbsTex; tessCullOverrideLimbsTex = tex; break;
            case "Genitals": oldTex = tessCullOverrideGenitalsTex; tessCullOverrideGenitalsTex = tex; break;
        }

        if (oldTex != null && oldTex != tex)
            Destroy(oldTex);

        OnMaskTextureParamsChanged();
    }

    private Texture2D GetSSSMaskTexture(string region)
    {
        return GetSSSMaskTexture(null, region);
    }

    private Texture2D GetSSSMaskTexture(PersonSkinTarget target, string region)
    {
        if (target != null && target.isMale)
        {
            switch (region)
            {
                case "Face": return maleMaskFaceTex != null ? maleMaskFaceTex : maleDefaultMaskFaceTex;
                case "Mouth": return maleMaskMouthTex != null ? maleMaskMouthTex : maleDefaultInclusionTex;
                case "Torso": return maleMaskTorsoTex != null ? maleMaskTorsoTex : maleDefaultMaskTorsoTex;
                case "Limbs": return maleMaskLimbsTex != null ? maleMaskLimbsTex : maleDefaultInclusionTex;
                case "Genitals": return maleMaskGenitalsTex != null ? maleMaskGenitalsTex : maleDefaultInclusionTex;
            }
        }

        switch (region)
        {
            case "Face": return maskFaceTex;
            case "Mouth": return maskMouthTex;
            case "Torso": return maskTorsoTex;
            case "Limbs": return maskLimbsTex;
            case "Genitals": return maskGenitalsTex;
        }

        return null;
    }

    private Texture2D GetDetailNormalTexture(string region)
    {
        return region == "Mouth" ? null : detailNormalTex;
    }

    private Texture2D GetTessMaskTexture(string region)
    {
        return GetTessMaskTexture(null, region);
    }

    private Texture2D GetTessMaskTexture(PersonSkinTarget target, string region)
    {
        if (target != null && target.isMale)
        {
            switch (region)
            {
                case "Face": return maleTessMaskFaceTex != null ? maleTessMaskFaceTex : maleDefaultTessMaskFaceTex;
                case "Mouth": return maleTessMaskMouthTex != null ? maleTessMaskMouthTex : maleDefaultInclusionTex;
                case "Torso": return maleTessMaskTorsoTex != null ? maleTessMaskTorsoTex : maleDefaultTessMaskTorsoTex;
                case "Limbs": return maleTessMaskLimbsTex != null ? maleTessMaskLimbsTex : maleDefaultInclusionTex;
                case "Genitals": return maleTessMaskGenitalsTex != null ? maleTessMaskGenitalsTex : maleDefaultInclusionTex;
            }
        }

        switch (region)
        {
            case "Face": return tessMaskFaceTex != null ? tessMaskFaceTex : defaultTessMaskFaceTex;
            case "Mouth": return tessMaskMouthTex != null ? tessMaskMouthTex : defaultTessMaskMouthTex;
            case "Torso": return tessMaskTorsoTex != null ? tessMaskTorsoTex : defaultTessMaskTorsoTex;
            case "Limbs": return tessMaskLimbsTex != null ? tessMaskLimbsTex : defaultTessMaskLimbsTex;
            case "Genitals": return tessMaskGenitalsTex != null ? tessMaskGenitalsTex : defaultTessMaskGenitalsTex;
        }

        return null;
    }

    private Texture2D GetTessCullOverrideTexture(string region)
    {
        return GetTessCullOverrideTexture(null, region);
    }

    private Texture2D GetTessCullOverrideTexture(PersonSkinTarget target, string region)
    {
        if (target != null && target.isMale)
        {
            switch (region)
            {
                case "Face": return maleTessCullOverrideFaceTex != null ? maleTessCullOverrideFaceTex : maleDefaultExclusionTex;
                case "Mouth": return maleTessCullOverrideMouthTex != null ? maleTessCullOverrideMouthTex : maleDefaultExclusionTex;
                case "Torso": return maleTessCullOverrideTorsoTex != null ? maleTessCullOverrideTorsoTex : maleDefaultExclusionTex;
                case "Limbs": return maleTessCullOverrideLimbsTex != null ? maleTessCullOverrideLimbsTex : maleDefaultExclusionTex;
                case "Genitals": return maleTessCullOverrideGenitalsTex != null ? maleTessCullOverrideGenitalsTex : maleDefaultExclusionTex;
            }
        }

        switch (region)
        {
            case "Face": return tessCullOverrideFaceTex;
            case "Mouth": return tessCullOverrideMouthTex;
            case "Torso": return tessCullOverrideTorsoTex;
            case "Limbs": return tessCullOverrideLimbsTex;
            case "Genitals": return tessCullOverrideGenitalsTex;
        }

        return null;
    }

    private void ReleaseMaskTextures()
    {
        if (maskFaceTex != null) Destroy(maskFaceTex);
        if (maskMouthTex != null) Destroy(maskMouthTex);
        if (maskTorsoTex != null) Destroy(maskTorsoTex);
        if (maskLimbsTex != null) Destroy(maskLimbsTex);
        if (maskGenitalsTex != null) Destroy(maskGenitalsTex);

        maskFaceTex = null;
        maskMouthTex = null;
        maskTorsoTex = null;
        maskLimbsTex = null;
        maskGenitalsTex = null;
    }

    private void ReleaseTessMaskTextures()
    {
        if (detailNormalTex != null) Destroy(detailNormalTex);
        if (tessMaskFaceTex != null) Destroy(tessMaskFaceTex);
        if (tessMaskMouthTex != null) Destroy(tessMaskMouthTex);
        if (tessMaskTorsoTex != null) Destroy(tessMaskTorsoTex);
        if (tessMaskLimbsTex != null) Destroy(tessMaskLimbsTex);
        if (tessMaskGenitalsTex != null) Destroy(tessMaskGenitalsTex);
        if (tessCullOverrideFaceTex != null) Destroy(tessCullOverrideFaceTex);
        if (tessCullOverrideMouthTex != null) Destroy(tessCullOverrideMouthTex);
        if (tessCullOverrideTorsoTex != null) Destroy(tessCullOverrideTorsoTex);
        if (tessCullOverrideLimbsTex != null) Destroy(tessCullOverrideLimbsTex);
        if (tessCullOverrideGenitalsTex != null) Destroy(tessCullOverrideGenitalsTex);
        if (defaultTessMaskFaceTex != null) Destroy(defaultTessMaskFaceTex);
        if (defaultTessMaskMouthTex != null) Destroy(defaultTessMaskMouthTex);
        if (defaultTessMaskTorsoTex != null) Destroy(defaultTessMaskTorsoTex);
        if (defaultTessMaskLimbsTex != null) Destroy(defaultTessMaskLimbsTex);
        if (defaultTessMaskGenitalsTex != null) Destroy(defaultTessMaskGenitalsTex);
        if (maleMaskFaceTex != null) Destroy(maleMaskFaceTex);
        if (maleMaskMouthTex != null) Destroy(maleMaskMouthTex);
        if (maleMaskTorsoTex != null) Destroy(maleMaskTorsoTex);
        if (maleMaskLimbsTex != null) Destroy(maleMaskLimbsTex);
        if (maleMaskGenitalsTex != null) Destroy(maleMaskGenitalsTex);
        if (maleTessMaskFaceTex != null) Destroy(maleTessMaskFaceTex);
        if (maleTessMaskMouthTex != null) Destroy(maleTessMaskMouthTex);
        if (maleTessMaskTorsoTex != null) Destroy(maleTessMaskTorsoTex);
        if (maleTessMaskLimbsTex != null) Destroy(maleTessMaskLimbsTex);
        if (maleTessMaskGenitalsTex != null) Destroy(maleTessMaskGenitalsTex);
        if (maleTessCullOverrideFaceTex != null) Destroy(maleTessCullOverrideFaceTex);
        if (maleTessCullOverrideMouthTex != null) Destroy(maleTessCullOverrideMouthTex);
        if (maleTessCullOverrideTorsoTex != null) Destroy(maleTessCullOverrideTorsoTex);
        if (maleTessCullOverrideLimbsTex != null) Destroy(maleTessCullOverrideLimbsTex);
        if (maleTessCullOverrideGenitalsTex != null) Destroy(maleTessCullOverrideGenitalsTex);
        if (maleDefaultMaskFaceTex != null) Destroy(maleDefaultMaskFaceTex);
        if (maleDefaultMaskTorsoTex != null) Destroy(maleDefaultMaskTorsoTex);
        if (maleDefaultTessMaskFaceTex != null) Destroy(maleDefaultTessMaskFaceTex);
        if (maleDefaultTessMaskTorsoTex != null) Destroy(maleDefaultTessMaskTorsoTex);
        if (maleDefaultInclusionTex != null) Destroy(maleDefaultInclusionTex);
        if (maleDefaultExclusionTex != null) Destroy(maleDefaultExclusionTex);

        detailNormalTex = null;
        tessMaskFaceTex = null;
        tessMaskMouthTex = null;
        tessMaskTorsoTex = null;
        tessMaskLimbsTex = null;
        tessMaskGenitalsTex = null;
        tessCullOverrideFaceTex = null;
        tessCullOverrideMouthTex = null;
        tessCullOverrideTorsoTex = null;
        tessCullOverrideLimbsTex = null;
        tessCullOverrideGenitalsTex = null;
        defaultTessMaskFaceTex = null;
        defaultTessMaskMouthTex = null;
        defaultTessMaskTorsoTex = null;
        defaultTessMaskLimbsTex = null;
        defaultTessMaskGenitalsTex = null;
        maleMaskFaceTex = null;
        maleMaskMouthTex = null;
        maleMaskTorsoTex = null;
        maleMaskLimbsTex = null;
        maleMaskGenitalsTex = null;
        maleTessMaskFaceTex = null;
        maleTessMaskMouthTex = null;
        maleTessMaskTorsoTex = null;
        maleTessMaskLimbsTex = null;
        maleTessMaskGenitalsTex = null;
        maleTessCullOverrideFaceTex = null;
        maleTessCullOverrideMouthTex = null;
        maleTessCullOverrideTorsoTex = null;
        maleTessCullOverrideLimbsTex = null;
        maleTessCullOverrideGenitalsTex = null;
        maleDefaultMaskFaceTex = null;
        maleDefaultMaskTorsoTex = null;
        maleDefaultTessMaskFaceTex = null;
        maleDefaultTessMaskTorsoTex = null;
        maleDefaultInclusionTex = null;
        maleDefaultExclusionTex = null;
        defaultTessMaskTexturesLoading = false;
        defaultTessMaskTexturesLoaded = false;
        maleDefaultMaskTexturesLoading = false;
        maleDefaultMaskTexturesLoaded = false;
        defaultTextureSetLoading = false;
        defaultTextureSetLoaded = false;
    }
    
    // Public API for SkinSSSCameraEffect
    public bool IsSSSEnabled()
    {
        return enableSSSJSON != null && enableSSSJSON.val;
    }
    
    public Material GetBlurMaterial()
    {
        return blurMaterial;
    }

    public Material GetSceneEyeDepthCopyMaterial()
    {
        return sceneEyeDepthCopyMaterial;
    }
    
    public Vector4[] GetKernelArray()
    {
        return kernelBuffer;
    }

    public int GetKernelVersion()
    {
        return kernelVersion;
    }
    
    public float GetSubsurfaceScaler()
    {
        return subsurfaceScalerJSON != null ? subsurfaceScalerJSON.val : 0.25f;
    }

    public float GetSSSBlend()
    {
        return sssBlendJSON != null ? Mathf.Clamp01(sssBlendJSON.val) : 1f;
    }

    public int GetBlurSampleCount()
    {
        return CoerceOddSampleCount(blurSamplesJSON != null ? blurSamplesJSON.val : KernelSamples);
    }

    private int CoerceOddSampleCount(float value)
    {
        int sampleCount = Mathf.RoundToInt(value);
        sampleCount = Mathf.Clamp(sampleCount, 1, KernelSamples);
        if (sampleCount > 1 && (sampleCount % 2) == 0)
            sampleCount -= 1;

        return sampleCount;
    }

    public float GetBlurJitterStrength()
    {
        return DefaultSSSJitter;
    }

    public float GetBlurBilateralStrength()
    {
        return blurBilateralJSON != null ? blurBilateralJSON.val : 0.35f;
    }

    public bool UseBlurDenoiser()
    {
        return useBlurDenoiserJSON != null && useBlurDenoiserJSON.val;
    }
    
    public string GetDebugView()
    {
        string view = debugViewJSON != null ? debugViewJSON.val : "Composite";
        if (!DebugDepth && (view == DebugViewSceneDepth || view == DebugViewSkinDepth))
            return "Composite";
        if (!ExperimentalSkinSubdivision && view == DebugViewSubdivision)
            return "Composite";

        return view;
    }
    
    public float GetSkinDepthThreshold()
    {
        return DefaultSkinDepthThreshold;
    }

    public float GetLuminanceAttenuation()
    {
        return DefaultLuminanceAttenuation;
    }
    
    public Shader GetSkinDepthShader()
    {
        return skinDepthShader;
    }

    public Shader GetSkinMaskShader()
    {
        return skinMaskShader;
    }

    public Shader GetSkinWireframeShader()
    {
        return skinWireframeShader;
    }

    public float GetLuminanceRange()
    {
        return luminanceRangeJSON != null ? luminanceRangeJSON.val : DefaultLuminanceRange;
    }

    public bool IsDepthMaskEnabled()
    {
        return DefaultDepthMaskEnabled;
    }

    public bool AreMasksDisabled()
    {
        return disableMasksJSON != null && disableMasksJSON.val;
    }

    public float GetSceneDepthThreshold()
    {
        return DefaultSceneDepthThreshold;
    }

    public float GetDepthMaskDilation()
    {
        return depthMaskDilationJSON != null ? depthMaskDilationJSON.val : 0f;
    }

    public float GetBlackForegroundThreshold()
    {
        return blackForegroundThresholdJSON != null ? blackForegroundThresholdJSON.val : DefaultBlackForegroundThreshold;
    }

    public float GetSceneDepthSkinSlopeScale()
    {
        return SceneDepthSkinSlopeScale;
    }

    public float GetSceneDepthSkinFloor()
    {
        return SceneDepthSkinFloor;
    }

    public float GetSceneDepthSkinRelative()
    {
        return SceneDepthSkinRelative;
    }

    public bool HasSSSMaskTextures()
    {
        return maskFaceTex != null
            || maskMouthTex != null
            || maskTorsoTex != null
            || maskLimbsTex != null
            || maskGenitalsTex != null
            || maleMaskFaceTex != null
            || maleMaskMouthTex != null
            || maleMaskTorsoTex != null
            || maleMaskLimbsTex != null
            || maleMaskGenitalsTex != null
            || maleDefaultMaskFaceTex != null
            || maleDefaultMaskTorsoTex != null
            || maleDefaultInclusionTex != null;
    }

    public DAZSkinV2 GetSkin()
    {
        PersonSkinTarget target = GetPrimarySkinTarget();
        return target != null ? target.skin : skin;
    }

    public long GetHeapDebugBytes()
    {
        if (!HeapDebug)
            return 0L;

        return System.GC.GetTotalMemory(false);
    }

    private void RecordHeapAlloc(ref long accumulator, long beforeBytes)
    {
        if (!HeapDebug)
            return;

        long afterBytes = System.GC.GetTotalMemory(false);
        if (afterBytes > beforeBytes)
            accumulator += afterBytes - beforeBytes;
    }

    public void RecordHeapCallbackAlloc(long beforeBytes)
    {
        RecordHeapAlloc(ref heapDebugCallbackAlloc, beforeBytes);
    }

    public void RecordHeapPreCullAlloc(long beforeBytes)
    {
        RecordHeapAlloc(ref heapDebugPreCullAlloc, beforeBytes);
    }

    public void RecordHeapCaptureAlloc(long beforeBytes)
    {
        RecordHeapAlloc(ref heapDebugCaptureAlloc, beforeBytes);
    }

    public void RecordHeapEnsureRTAlloc(long beforeBytes)
    {
        RecordHeapAlloc(ref heapDebugEnsureRTAlloc, beforeBytes);
    }

    public void RecordHeapRenderImageAlloc(long beforeBytes)
    {
        RecordHeapAlloc(ref heapDebugRenderImageAlloc, beforeBytes);
    }

    public void RecordHeapRenderAlloc(long beforeBytes)
    {
        RecordHeapAlloc(ref heapDebugRenderAlloc, beforeBytes);
    }

    private string FormatHeapBytes(long bytes)
    {
        if (bytes < 1024L)
            return bytes + "B";
        if (bytes < 1048576L)
            return (bytes / 1024f).ToString("F1") + "K";

        return (bytes / 1048576f).ToString("F2") + "M";
    }

    private string FormatSignedHeapBytes(long bytes)
    {
        if (bytes == 0L)
            return "0B";

        return (bytes > 0L ? "+" : "-") + FormatHeapBytes(System.Math.Abs(bytes));
    }

    private string FormatHeapRate(float mbPerSec)
    {
        if (mbPerSec >= 0f)
            return "+" + mbPerSec.ToString("F3");

        return mbPerSec.ToString("F3");
    }

    private void EnsureHeapDebugState()
    {
        if (!HeapDebug)
            return;

        if (heapDebugRateHistoryMBs == null)
            heapDebugRateHistoryMBs = new float[60];

        if (heapDebugLastSampleTime > 0f)
            return;

        long usedBytes = System.GC.GetTotalMemory(false);
        float now = Time.realtimeSinceStartup;
        heapDebugLastUsedBytes = usedBytes;
        heapDebugLastSampleTime = now;
        heapDebugLastGCCount0 = System.GC.CollectionCount(0);
        heapDebugLastGCCount1 = System.GC.CollectionCount(1);
    }

    private void ResetHeapDebugBuckets()
    {
        heapDebugUpdateAlloc = 0L;
        heapDebugRefreshAlloc = 0L;
        heapDebugPrepareAlloc = 0L;
        heapDebugCallbackAlloc = 0L;
        heapDebugPreCullAlloc = 0L;
        heapDebugCaptureAlloc = 0L;
        heapDebugEnsureRTAlloc = 0L;
        heapDebugRenderImageAlloc = 0L;
        heapDebugRenderAlloc = 0L;
    }

    public void TickHeapDebugFrame()
    {
        if (!HeapDebug)
            return;

        EnsureHeapDebugState();

        int currentFrame = Time.frameCount;
        if (heapDebugLastTickFrame == currentFrame)
            return;

        heapDebugLastTickFrame = currentFrame;
        heapDebugFrameCounter++;
        if (heapDebugFrameCounter < heapDebugLogIntervalFrames)
            return;

        LogHeapDebugSummary();
        ResetHeapDebugBuckets();
        heapDebugFrameCounter = 0;
    }

    private void LogHeapDebugSummary()
    {
        if (!HeapDebug)
            return;

        EnsureHeapDebugState();

        float now = Time.realtimeSinceStartup;
        float dt = now - heapDebugLastSampleTime;
        if (dt <= 0f)
            return;

        long usedBytes = System.GC.GetTotalMemory(false);
        long usedDelta = usedBytes - heapDebugLastUsedBytes;
        float rateMBs = (float)usedDelta / (1048576f * dt);

        heapDebugRateHistoryMBs[heapDebugRateHistoryIndex] = rateMBs;
        heapDebugRateHistoryIndex = (heapDebugRateHistoryIndex + 1) % heapDebugRateHistoryMBs.Length;
        if (heapDebugRateHistoryCount < heapDebugRateHistoryMBs.Length)
            heapDebugRateHistoryCount++;

        float smoothedRate = 0f;
        for (int i = 0; i < heapDebugRateHistoryCount; i++)
            smoothedRate += heapDebugRateHistoryMBs[i];
        if (heapDebugRateHistoryCount > 0)
            smoothedRate /= heapDebugRateHistoryCount;

        int gc0 = System.GC.CollectionCount(0);
        int gc1 = System.GC.CollectionCount(1);

        SuperController.LogMessage("SkinSSS Heap: cb=" + FormatHeapBytes(heapDebugCallbackAlloc)
            + " pc=" + FormatHeapBytes(heapDebugPreCullAlloc)
            + " cp=" + FormatHeapBytes(heapDebugCaptureAlloc)
            + " rt=" + FormatHeapBytes(heapDebugEnsureRTAlloc)
            + " ri=" + FormatHeapBytes(heapDebugRenderImageAlloc)
            + " re=" + FormatHeapBytes(heapDebugRenderAlloc)
            + " h=" + FormatHeapBytes(usedBytes)
            + " d=" + FormatSignedHeapBytes(usedDelta)
            + " r=" + FormatHeapRate(rateMBs)
            + " sr=" + FormatHeapRate(smoothedRate)
            + " g0=" + (gc0 - heapDebugLastGCCount0)
            + " g1=" + (gc1 - heapDebugLastGCCount1));

        heapDebugLastUsedBytes = usedBytes;
        heapDebugLastSampleTime = now;
        heapDebugLastGCCount0 = gc0;
        heapDebugLastGCCount1 = gc1;
    }
    
    private void OnDebugViewChanged(string val)
    {
        if (!DebugDepth && (val == DebugViewSceneDepth || val == DebugViewSkinDepth))
            val = "Composite";
        if (!ExperimentalSkinSubdivision && val == DebugViewSubdivision)
            val = "Composite";

        for (int i = 0; i < attachedEffects.Count; i++)
        {
            if (attachedEffects[i] != null)
                attachedEffects[i].SetDebugView(val);
        }
    }

    private void OnGlobalCameraPreCull(Camera cam)
    {
        long heapBefore = GetHeapDebugBytes();
        try
        {
            if (cam == null)
                return;
            if (!enabled || enableSSSJSON == null || !enableSSSJSON.val || !assetsReady)
                return;
            if (cam.targetTexture == null)
                return;

            if (!IsHiResScreenshotPreviewCamera(cam) && !IsHiResScreenshotOutputCamera(cam))
                return;

            SkinSSSCameraEffect effect = cam.GetComponent<SkinSSSCameraEffect>();
            if (effect != null)
            {
                effect = EnsureEffectRunsAfterPostProcessing(cam, effect);
                effect.SetOwner(this);
                effect.SetDebugView(GetDebugView());
            }
            else
            {
                effect = cam.gameObject.AddComponent<SkinSSSCameraEffect>();
                effect = EnsureEffectRunsAfterPostProcessing(cam, effect);
                effect.SetOwner(this);
                effect.SetDebugView(GetDebugView());
                cam.depthTextureMode |= DepthTextureMode.Depth;
            }
        }
        finally
        {
            RecordHeapAlloc(ref heapDebugCallbackAlloc, heapBefore);
        }
    }
    
    void Update()
    {
        UpdateColorPickerBoundsWorkaround();

        bool sceneLoading = SuperController.singleton != null && SuperController.singleton.isLoading;
        if (sceneLoading)
        {
            if (!wasSceneLoading)
            {
                wasSceneLoading = true;
                ClearPersonTargets(true);
                InvalidateSkinState();
                DetachCurrentEffect();
            }
            return;
        }

        if (wasSceneLoading)
        {
            wasSceneLoading = false;
            QueueInitializationRecovery();
        }

        PollPersonSkinSelections();

        bool cameraListChanged = RefreshCameraList();

        string currentSelection = cameraChooserJSON != null ? cameraChooserJSON.val : "Auto-Detect";
        if (string.IsNullOrEmpty(currentSelection))
            currentSelection = "Auto-Detect";

        bool selectionChanged = currentSelection != lastResolvedCameraSelection;
        bool effectMissing = false;
        bool autoDetectChanged = false;
        bool explicitCameraListChanged = false;

        if (currentSelection == "Auto-Detect")
        {
            int cameraCount;
            Camera[] allCameras = GetCameraBuffer(out cameraCount);
            effectMissing = attachedCameras.Count > 0 ? !HasValidAttachedEffects() : lastResolvedAutoCameraSignature == 0;
            autoDetectChanged = lastResolvedAutoCameraSignature != ComputeAutoDetectCameraSignature(allCameras, cameraCount);
        }
        else
        {
            effectMissing = currentCamera == null || currentEffect == null;
            explicitCameraListChanged = cameraListChanged;
        }

        if (selectionChanged || effectMissing || autoDetectChanged || explicitCameraListChanged)
        {
            if (explicitCameraListChanged)
                lastPreparedSelectedTargetTextureMatchFrame = -1;

            ResolveSelectedCamera(selectionChanged || effectMissing || explicitCameraListChanged);
        }

        if (currentSelection != "Auto-Detect")
        {
            if (cameraListChanged)
                lastPreparedSelectedTargetTextureMatchFrame = -1;

            PrepareSelectedTargetTextureMatches(currentCamera);
        }
    }

    private void UpdateColorPickerBoundsWorkaround()
    {
        bool colorPickerUIActive = IsColorPickerUIActive();
        if (!colorPickerUIActive)
        {
            colorPickerUIWasActive = false;
            colorPickerWorkaroundFrame = 0;
            return;
        }

        if (!colorPickerUIWasActive)
        {
            colorPickerUIWasActive = true;
            colorPickerWorkaroundFrame = 1;
            CaptureColorPickerWorkaroundValues();
            return;
        }

        if (colorPickerWorkaroundFrame == 1)
        {
            SetNudgedColorPickerValues();
            colorPickerWorkaroundFrame = 2;
            return;
        }

        if (colorPickerWorkaroundFrame == 2)
        {
            RestoreColorPickerWorkaroundValues();
            colorPickerWorkaroundFrame = 3;
        }
    }

    private bool IsColorPickerUIActive()
    {
        return IsUIDynamicActiveInHierarchy(subsurfaceColorPicker)
            || IsUIDynamicActiveInHierarchy(subsurfaceFalloffPicker)
            || IsUIDynamicActiveInHierarchy(sssTranslucencyPicker);
    }

    private bool IsUIDynamicActiveInHierarchy(UIDynamic control)
    {
        return control != null && control.gameObject != null && control.gameObject.activeInHierarchy;
    }

    private void CaptureColorPickerWorkaroundValues()
    {
        colorPickerRestoreSubsurfaceColor = GetColorStorableRGB(subsurfaceColorJSON, Color.white);
        colorPickerRestoreSubsurfaceFalloff = GetColorStorableRGB(subsurfaceFalloffJSON, Color.white);
        colorPickerRestoreTranslucency = GetColorStorableRGB(sssTranslucencyJSON, Color.white);
    }

    private Color GetColorStorableRGB(JSONStorableColor storable, Color fallback)
    {
        return storable != null ? HSVColorPicker.HSVToRGB(storable.val) : fallback;
    }

    private void SetNudgedColorPickerValues()
    {
        SetColorStorableRGB(subsurfaceColorJSON, GetNudgedColorPickerValue(colorPickerRestoreSubsurfaceColor));
        SetColorStorableRGB(subsurfaceFalloffJSON, GetNudgedColorPickerValue(colorPickerRestoreSubsurfaceFalloff));
        SetColorStorableRGB(sssTranslucencyJSON, GetNudgedColorPickerValue(colorPickerRestoreTranslucency));
    }

    private Color GetNudgedColorPickerValue(Color color)
    {
        return new Color(
            Mathf.Clamp01(color.r - ColorPickerWorkaroundNudge),
            Mathf.Clamp01(color.g - ColorPickerWorkaroundNudge),
            Mathf.Clamp01(color.b - ColorPickerWorkaroundNudge),
            color.a);
    }

    private void RestoreColorPickerWorkaroundValues()
    {
        SetColorStorableRGB(subsurfaceColorJSON, colorPickerRestoreSubsurfaceColor);
        SetColorStorableRGB(subsurfaceFalloffJSON, colorPickerRestoreSubsurfaceFalloff);
        SetColorStorableRGB(sssTranslucencyJSON, colorPickerRestoreTranslucency);
    }

    private void SetColorStorableRGB(JSONStorableColor storable, Color color)
    {
        if (storable != null)
            storable.val = HSVColorPicker.RGBToHSV(color.r, color.g, color.b);
    }
    
    void OnDestroy()
    {
        StopAllPersonTargetApplyWhenReady();
        UnregisterAtomCallbacks();

        if (globalCameraCallbackRegistered)
        {
            Camera.onPreCull -= OnGlobalCameraPreCull;
            globalCameraCallbackRegistered = false;
        }

        DetachCurrentEffect();
        ReleaseSkinSubdivisionDebugResources();
        
        if (blurMaterial != null)
        {
            Destroy(blurMaterial);
        }

        if (sceneEyeDepthCopyMaterial != null)
        {
            Destroy(sceneEyeDepthCopyMaterial);
        }
        
        if (assetBundleRequest != null && !string.IsNullOrEmpty(assetBundleRequest.path))
        {
            AssetLoader.DoneWithAssetBundleFromFile(assetBundleRequest.path);
        }
        
        RestoreOriginalShaders();
        Skynet.ToolTipManager.Destroy();
        cameraBuffer = null;
        ReleaseMaskTextures();
        ReleaseTessMaskTextures();
    }

    void OnEnable()
    {
        if (enableSSSJSON == null)
            return;

        RegisterAtomCallbacks();
        cachedCameraListCount = -1;
        cachedCameraListSignature = 0;
        InvalidateCameraCaches();
        QueueInitializationRecovery();
    }

    void OnDisable()
    {
        initializationRecoveryRunning = false;
        StopAllPersonTargetApplyWhenReady();
        UnregisterAtomCallbacks();
        InvalidateCameraCaches();
        ReleaseSkinSubdivisionCaches();
        RestoreOriginalShaders();
    }

    void QueueInitializationRecovery()
    {
        if (!enabled || initializationRecoveryRunning)
            return;

        StartCoroutine(RecoverInitializationWhenReady());
    }

    IEnumerator RecoverInitializationWhenReady()
    {
        initializationRecoveryRunning = true;

        yield return new WaitUntil(() => !enabled || (SuperController.singleton == null || !SuperController.singleton.isLoading));
        if (!enabled)
        {
            initializationRecoveryRunning = false;
            yield break;
        }

        yield return new WaitUntil(() => !enabled || assetsReady);
        if (!enabled)
        {
            initializationRecoveryRunning = false;
            yield break;
        }

        RefreshPersonTargets();
        int retryCount = 0;
        while (enabled && HasPendingSelectedPersonTargets() && retryCount < 60)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            RefreshPersonTargets();
            retryCount++;
        }

        RefreshCameraList();
        ResolveSelectedCamera(true);

        if (enableSSSJSON != null && enableSSSJSON.val)
            ApplySkinShaders();

        UpdateEffectState();
        initializationRecoveryRunning = false;
    }

    void InvalidateSkinState()
    {
        skin = null;
        shadersApplied = false;

        if (personTargets == null)
            return;

        for (int i = 0; i < personTargets.Count; i++)
        {
            PersonSkinTarget target = personTargets[i];
            if (target == null)
                continue;

            RestoreSubdivisionOriginalDazMaterialDraw(target);
            target.skin = null;
            target.skinResolved = false;
            target.shadersApplied = false;
            StopPersonTargetApplyWhenReady(target);
            target.nativeTessTextureCaptured = null;
            target.nativeTessTextureMaterials = null;
            target.nativeTessTextures = null;
            target.nativeTessTextureScales = null;
            target.nativeTessTextureOffsets = null;
            ClearSkinMaterialClassificationCache(target);
        }
    }
    
    // --- Skin Shader Replacement ---
    
    bool ResolveSkin()
    {
        RefreshPersonTargets();
        bool resolvedAny = false;

        if (personTargets == null)
            return false;

        for (int i = 0; i < personTargets.Count; i++)
        {
            PersonSkinTarget target = personTargets[i];
            if (ResolveSkin(target))
            {
                if (!resolvedAny)
                {
                    skin = target.skin;
                }
                resolvedAny = true;
            }
        }

        return resolvedAny;
    }

    bool ResolveSkin(PersonSkinTarget target)
    {
        if (target == null)
            return false;
        if (!IsPersonAtom(target.atom))
            return false;
        
        DAZCharacterSelector dcs = target.atom.GetComponentInChildren<DAZCharacterSelector>();
        DAZSkinV2 resolvedSkin = dcs != null && dcs.selectedCharacter != null ? dcs.selectedCharacter.skin : null;
        if (resolvedSkin == null)
        {
            RestoreSubdivisionOriginalDazMaterialDraw(target);
            target.skin = null;
            target.skinResolved = false;
            target.shadersApplied = false;
            target.nativeTessTextureCaptured = null;
            target.nativeTessTextureMaterials = null;
            target.nativeTessTextures = null;
            target.nativeTessTextureScales = null;
            target.nativeTessTextureOffsets = null;
            ClearSkinMaterialClassificationCache(target);
            return false;
        }

        target.isMale = dcs.selectedCharacter != null ? dcs.selectedCharacter.isMale : dcs.gender == DAZCharacterSelector.Gender.Male;

        if (target.skinResolved && target.skin == resolvedSkin)
            return true;

        if (target.skin != null && target.skin != resolvedSkin)
        {
            RestoreSubdivisionOriginalDazMaterialDraw(target);
            target.shadersApplied = false;
            target.nativeTessTextureCaptured = null;
            target.nativeTessTextureMaterials = null;
            target.nativeTessTextures = null;
            target.nativeTessTextureScales = null;
            target.nativeTessTextureOffsets = null;
            ClearSkinMaterialClassificationCache(target);
        }

        target.skin = resolvedSkin;
        target.skinResolved = true;
        if (DebugNormal)
        {
            int materialCount = target.skin.GPUmaterials != null ? target.skin.GPUmaterials.Length : 0;
            SuperController.LogMessage("SkinSSS: Found DAZSkinV2 skin on " + target.atomKey + " with " + materialCount + " GPU materials");
        }
        InitExcludedMatNames();
        LogNativeShaderParams(target);
        return true;
    }

    void InitExcludedMatNames()
    {
        if (excludedMatNames != null) return;
        excludedMatNames = new HashSet<string>();
        excludedMatNames.Add("EyeReflection");
        excludedMatNames.Add("EyeReflection-1");
        excludedMatNames.Add("Irises");
        excludedMatNames.Add("Irises-1");
        excludedMatNames.Add("Eyelashes");
        excludedMatNames.Add("Eyelashes-1");
        excludedMatNames.Add("Cornea");
        excludedMatNames.Add("Cornea-1");
        excludedMatNames.Add("Pupils");
        excludedMatNames.Add("Pupils-1");
        excludedMatNames.Add("Tear");
        excludedMatNames.Add("Tear-1");
        excludedMatNames.Add("Lacrimals");
        excludedMatNames.Add("Lacrimals-1");
        excludedMatNames.Add("Sclera");
        excludedMatNames.Add("Sclera-1");
    }
    
    string GetRegionForMaterial(string matName)
    {
        if (string.IsNullOrEmpty(matName)) return null;
        
        string lower = matName.ToLower();
        
        // Mouth region: InnerMouth, Tongue, Gums, Teeth
        if (lower.Contains("innermouth") || lower.Contains("tongue") || lower.Contains("gums") || lower.Contains("teeth"))
            return "Mouth";

        // Eyes region: Irises, Cornea, EyeReflection, Lacrimals, Pupils, Tear, Sclera
        if (lower.Contains("irises") || lower.Contains("cornea") || lower.Contains("eyereflection") ||
            lower.Contains("lacrimals") || lower.Contains("pupils") || lower.Contains("tear") || lower.Contains("sclera"))
            return "Eyes";

        // EyeLashes region
        if (lower.Contains("eyelash"))
            return "EyeLashes";

        // Face region
        if (lower.Contains("nostril") || lower.Contains("lip") || lower.Contains("face"))
            return "Face";
        
        if (lower.Contains("shoulder") || lower.Contains("forearm") || lower.Contains("hand") ||
            lower.Contains("fingernail") || lower.Contains("leg") || lower.Contains("feet") ||
            lower.Contains("foot") || lower.Contains("toenail"))
            return "Limbs";
        
        if (lower.Contains("ear") || lower.Contains("head") || lower.Contains("neck") ||
            lower.Contains("torso") || lower.Contains("nipple") || lower.Contains("hip"))
            return "Torso";
        
        if (lower.Contains("defaultmat") || lower.Contains("genitalia") || lower.Contains("vagina") || lower.Contains("anus"))
            return "Genitals";
            
        return null;
    }

    bool IsTeethMaterial(string matName)
    {
        return !string.IsNullOrEmpty(matName) && matName.ToLower().Contains("teeth");
    }

    bool IsIgnoredMouthAreaMaterial(string matName)
    {
        if (string.IsNullOrEmpty(matName))
            return false;

        string lower = matName.ToLower();
        if (lower.Contains("innermouth"))
            return false;

        return lower.Contains("teeth") || lower.Contains("gums") || lower.Contains("tongue");
    }

    bool IsIgnoredMaleHeadAreaMaterial(string matName)
    {
        if (string.IsNullOrEmpty(matName))
            return false;

        string lower = matName.ToLower();
        return lower.Contains("head")
            || lower.Contains("face")
            || lower.Contains("nostril")
            || lower.Contains("lip")
            || lower.Contains("innermouth")
            || lower == "ear"
            || lower.StartsWith("ear-")
            || lower.Contains("ears");
    }

    void ClearSkinMaterialClassificationCache(PersonSkinTarget target)
    {
        if (target == null)
            return;

        target.skinMaterialCacheMaterials = null;
        target.skinMaterialCacheRegions = null;
        target.skinMaterialCacheEligible = null;
        target.skinMaterialCacheTeeth = null;
        target.skinMaterialCacheIgnoredMouthArea = null;
        target.skinMaterialCacheIgnoredMaleHeadArea = null;
    }

    void EnsureSkinMaterialClassificationCache(PersonSkinTarget target, int materialCount)
    {
        if (target == null || materialCount <= 0)
            return;

        if (target.skinMaterialCacheMaterials != null && target.skinMaterialCacheMaterials.Length == materialCount
            && target.skinMaterialCacheRegions != null && target.skinMaterialCacheRegions.Length == materialCount
            && target.skinMaterialCacheEligible != null && target.skinMaterialCacheEligible.Length == materialCount
            && target.skinMaterialCacheTeeth != null && target.skinMaterialCacheTeeth.Length == materialCount
            && target.skinMaterialCacheIgnoredMouthArea != null && target.skinMaterialCacheIgnoredMouthArea.Length == materialCount
            && target.skinMaterialCacheIgnoredMaleHeadArea != null && target.skinMaterialCacheIgnoredMaleHeadArea.Length == materialCount)
            return;

        target.skinMaterialCacheMaterials = new Material[materialCount];
        target.skinMaterialCacheRegions = new string[materialCount];
        target.skinMaterialCacheEligible = new bool[materialCount];
        target.skinMaterialCacheTeeth = new bool[materialCount];
        target.skinMaterialCacheIgnoredMouthArea = new bool[materialCount];
        target.skinMaterialCacheIgnoredMaleHeadArea = new bool[materialCount];
    }

    bool TryResolveSkinMaterial(PersonSkinTarget target, int index, out Material mat, out string region, out bool isTeeth)
    {
        mat = null;
        region = null;
        isTeeth = false;

        if (target == null || target.skin == null || target.skin.GPUmaterials == null)
            return false;
        if (index < 0 || index >= target.skin.GPUmaterials.Length)
            return false;

        mat = target.skin.GPUmaterials[index];
        if (mat == null)
            return false;
        if (target.skin.materialsEnabled != null && index < target.skin.materialsEnabled.Length && !target.skin.materialsEnabled[index])
        {
            if (!IsSubdivisionOriginalDazMaterialSuppressed(target, index))
                return false;
        }

        EnsureSkinMaterialClassificationCache(target, target.skin.GPUmaterials.Length);
        if (target.skinMaterialCacheMaterials == null || index >= target.skinMaterialCacheMaterials.Length)
            return false;

        if (target.skinMaterialCacheMaterials[index] != mat)
        {
            if (excludedMatNames == null)
                InitExcludedMatNames();

            string matName = mat.name;
            bool eligible = false;
            string cachedRegion = null;
            bool cachedTeeth = false;
            bool cachedIgnoredMouthArea = false;
            bool cachedIgnoredMaleHeadArea = false;

            if (excludedMatNames == null || !excludedMatNames.Contains(matName))
            {
                cachedRegion = GetRegionForMaterial(matName);
                eligible = cachedRegion != null;
                cachedTeeth = IsTeethMaterial(matName);
                cachedIgnoredMouthArea = IsIgnoredMouthAreaMaterial(matName);
                cachedIgnoredMaleHeadArea = IsIgnoredMaleHeadAreaMaterial(matName);
            }

            target.skinMaterialCacheMaterials[index] = mat;
            target.skinMaterialCacheRegions[index] = cachedRegion;
            target.skinMaterialCacheEligible[index] = eligible;
            target.skinMaterialCacheTeeth[index] = cachedTeeth;
            target.skinMaterialCacheIgnoredMouthArea[index] = cachedIgnoredMouthArea;
            target.skinMaterialCacheIgnoredMaleHeadArea[index] = cachedIgnoredMaleHeadArea;
        }

        region = target.skinMaterialCacheRegions[index];
        isTeeth = target.skinMaterialCacheTeeth[index];
        if (ShouldIgnoreMouthArea(target) && target.skinMaterialCacheIgnoredMouthArea != null && index < target.skinMaterialCacheIgnoredMouthArea.Length && target.skinMaterialCacheIgnoredMouthArea[index])
            return false;
        if (ShouldIgnoreMaleHeadArea(target) && target.skinMaterialCacheIgnoredMaleHeadArea != null && index < target.skinMaterialCacheIgnoredMaleHeadArea.Length && target.skinMaterialCacheIgnoredMaleHeadArea[index])
            return false;

        return target.skinMaterialCacheEligible[index];
    }

    bool IsSkinMaterial(int index)
    {
        return IsSkinMaterial(GetPrimarySkinTarget(), index);
    }

    bool IsSkinMaterial(PersonSkinTarget target, int index)
    {
        Material mat;
        string region;
        bool isTeeth;
        return TryResolveSkinMaterial(target, index, out mat, out region, out isTeeth);
    }

    PersonSkinTarget GetPrimarySkinTarget()
    {
        if (personTargets == null)
            return null;

        for (int i = 0; i < personTargets.Count; i++)
        {
            PersonSkinTarget target = personTargets[i];
            if (target != null && target.skin != null)
                return target;
        }

        return null;
    }

    void EnsureNativeTessTextureCache(PersonSkinTarget target)
    {
        int materialCount = target != null && target.skin != null && target.skin.GPUmaterials != null ? target.skin.GPUmaterials.Length : 0;
        if (materialCount <= 0)
            return;

        if (target.nativeTessTextureCaptured != null && target.nativeTessTextureCaptured.Length == materialCount)
            return;

        target.nativeTessTextureCaptured = new bool[materialCount];
        target.nativeTessTextureMaterials = new Material[materialCount];
        target.nativeTessTextures = new Texture[materialCount];
        target.nativeTessTextureScales = new Vector2[materialCount];
        target.nativeTessTextureOffsets = new Vector2[materialCount];
    }

    bool IsSkinSSSShader(Material mat)
    {
        if (mat == null || mat.shader == null)
            return false;

        return mat.shader == sssSkinShader || mat.shader.name == "Custom/SSS_Skin_Surface";
    }

    bool HasSkinSSSShaderMaterials()
    {
        if (personTargets == null)
            return false;

        for (int i = 0; i < personTargets.Count; i++)
        {
            if (HasSkinSSSShaderMaterials(personTargets[i]))
                return true;
        }

        return false;
    }

    bool HasSkinSSSShaderMaterials(PersonSkinTarget target)
    {
        if (target == null || target.skin == null || target.skin.GPUmaterials == null)
            return false;

        for (int i = 0; i < target.skin.GPUmaterials.Length; i++)
        {
            if (IsSkinSSSShader(target.skin.GPUmaterials[i]))
                return true;
        }

        return false;
    }

    void CaptureNativeTessTexture(PersonSkinTarget target, int index, Material mat)
    {
        EnsureNativeTessTextureCache(target);
        if (target == null || mat == null || target.nativeTessTextureCaptured == null || index < 0 || index >= target.nativeTessTextureCaptured.Length)
            return;

        if (target.nativeTessTextureCaptured[index] && target.nativeTessTextureMaterials[index] == mat)
            return;

        if (IsSkinSSSShader(mat))
            return;

        if (mat.HasProperty("_TessTex"))
        {
            target.nativeTessTextureCaptured[index] = true;
            target.nativeTessTextureMaterials[index] = mat;
            target.nativeTessTextures[index] = mat.GetTexture("_TessTex");
            target.nativeTessTextureScales[index] = mat.GetTextureScale("_TessTex");
            target.nativeTessTextureOffsets[index] = mat.GetTextureOffset("_TessTex");
        }
    }

    void RestoreNativeTessTexture(PersonSkinTarget target, int index, Material mat)
    {
        if (target == null || mat == null || target.nativeTessTextureCaptured == null || index < 0 || index >= target.nativeTessTextureCaptured.Length)
            return;

        if (!target.nativeTessTextureCaptured[index] || target.nativeTessTextureMaterials[index] != mat || !mat.HasProperty("_TessTex"))
            return;

        mat.SetTexture("_TessTex", target.nativeTessTextures[index]);
        mat.SetTextureScale("_TessTex", target.nativeTessTextureScales[index]);
        mat.SetTextureOffset("_TessTex", target.nativeTessTextureOffsets[index]);
    }
    
    bool EnsureSSSSkinShader()
    {
        if (sssSkinShader == null)
        {
            if (assetBundleRequest == null || assetBundleRequest.assetBundle == null)
            {
                SuperController.LogError("SkinSSS: Cannot apply shaders - asset bundle not loaded");
                return false;
            }
            sssSkinShader = assetBundleRequest.assetBundle.LoadAsset<Shader>("SSS_Skin_Surface");
            if (sssSkinShader == null)
            {
                SuperController.LogError("SkinSSS: Could not find skin surface shader in asset bundle");
                return false;
            }
        }

        return true;
    }
    
    void ApplySkinShaders()
    {
        if (!EnsureSSSSkinShader())
            return;
        
        RefreshPersonTargets();
        if (personTargets == null)
            return;

        for (int i = 0; i < personTargets.Count; i++)
        {
            PersonSkinTarget target = personTargets[i];
            if (target == null)
                continue;

            ApplyPersonTargetIgnoreState(target, true);
            if (!target.selected || IsPersonTargetIgnored(target))
                continue;

            if (!ApplySkinShaders(target))
                StartPersonTargetApplyWhenReady(target);
        }

        shadersApplied = HasSkinSSSShaderMaterials();
    }

    bool ApplySkinShaders(PersonSkinTarget target)
    {
        if (target == null || !target.selected)
            return false;
        if (ApplyPersonTargetIgnoreState(target, true))
        {
            PruneSkinSubdivisionCaches();
            UpdateEffectState();
        }
        if (!target.selected || IsPersonTargetIgnored(target))
            return false;
        if (!EnsureSSSSkinShader())
            return false;
        
        if (!ResolveSkin(target)) return false;
        if (target.shadersApplied && HasSkinSSSShaderMaterials(target)) return true;
        target.shadersApplied = false;

        DAZSkinV2 targetSkin = target.skin;
        if (targetSkin == null || targetSkin.GPUmaterials == null)
            return false;

        int skinMaterialCount = 0;
        
        for (int i = 0; i < targetSkin.GPUmaterials.Length; i++)
        {
            Material mat;
            string region;
            bool isTeeth;
            if (!TryResolveSkinMaterial(target, i, out mat, out region, out isTeeth)) continue;

            skinMaterialCount++;

            CaptureNativeTessTexture(target, i, mat);
            
            mat.shader = sssSkinShader;
            
            // Set RenderType tag so RenderWithShader only renders SSS-enabled materials.
            mat.SetOverrideTag("RenderType", "SSSSkin");
            
            // Do NOT override renderQueue. The shader's native Queue tag "Geometry-1" (1999) ensures
            // correct depth sorting: skin renders before alpha-tested objects (eyelashes at 2450),
            // so eyelashes correctly render on top of skin where they're closer.
            // The blur uses alpha=0.985 to identify skin pixels — when eyelashes/hair render on top,
            // they overwrite the skin alpha, so the blur correctly skips those covered pixels.
            
            if (DebugNormal)
                SuperController.LogMessage("SkinSSS: Replaced shader on " + target.atomKey + ":" + mat.name);
        }

        if (skinMaterialCount <= 0)
            return false;
        
        target.shadersApplied = true;
        shadersApplied = true;
        if (skin == null)
        {
            skin = targetSkin;
        }
        if (!defaultTextureSetLoading)
            RequestDebugMasksLog();
        UpdateSkinMaterialParams(target);
        targetSkin.BroadcastMessage("OnApplicationFocus", true);
        return true;
    }
    
    void RestoreOriginalShaders()
    {
        if (personTargets == null)
            return;

        for (int i = 0; i < personTargets.Count; i++)
            RestoreOriginalShaders(personTargets[i]);

        shadersApplied = HasSkinSSSShaderMaterials();
    }

    void RestoreOriginalShaders(PersonSkinTarget target)
    {
        if (target == null || target.skin == null || target.skin.GPUmaterials == null) return;
        RestoreSubdivisionOriginalDazMaterialDraw(target);
        if (!target.shadersApplied && !HasSkinSSSShaderMaterials(target)) return;

        DAZSkinV2 targetSkin = target.skin;
        
        for (int i = 0; i < targetSkin.GPUmaterials.Length; i++)
        {
            Material mat = targetSkin.GPUmaterials[i];
            if (mat == null) continue;

            mat.SetFloat("_SkinSSSHideOriginalSurface", 0.0f);
            mat.SetFloat("_SkinUseSubdividedMeshInput", 0.0f);
            mat.SetFloat("_SkinHasSubdividedUVBuffer", 0.0f);
            mat.SetFloat("_SkinHasSubdividedNormalBuffer", 0.0f);
            mat.SetFloat("_SkinHasSubdividedTangentBuffer", 0.0f);

            NativeShaderDefault shaderDefault = GetNativeShaderDefault(target, mat.name);
            if (shaderDefault == null)
            {
                SuperController.LogError("SkinSSS: No hardcoded native shader restore entry for material " + mat.name);
                continue;
            }

            Shader nativeShader = Shader.Find(shaderDefault.shaderName);
            if (nativeShader == null)
            {
                SuperController.LogError("SkinSSS: Could not find native shader " + shaderDefault.shaderName + " for material " + mat.name);
                continue;
            }

            mat.shader = nativeShader;
            mat.SetOverrideTag("RenderType", string.Empty);

            if (shaderDefault.hasTess && mat.HasProperty("_Tess"))
                mat.SetFloat("_Tess", shaderDefault.tess);

            if (shaderDefault.hasTessPhong && mat.HasProperty("_TessPhong"))
                mat.SetFloat("_TessPhong", shaderDefault.tessPhong);

            RestoreNativeTessTexture(target, i, mat);
        }
        
        target.shadersApplied = false;
        targetSkin.BroadcastMessage("OnApplicationFocus", true);
    }
    
    void UpdateSkinMaterialParams()
    {
        if (personTargets == null) return;

        for (int i = 0; i < personTargets.Count; i++)
            UpdateSkinMaterialParams(personTargets[i]);
    }

    void UpdateSkinMaterialParams(PersonSkinTarget target)
    {
        if (target == null || !target.shadersApplied || target.skin == null || target.skin.GPUmaterials == null) return;
        
        Color color = HSVColorPicker.HSVToRGB(subsurfaceColorJSON.val);
        Color falloff = HSVColorPicker.HSVToRGB(subsurfaceFalloffJSON.val);
        Color translucency = sssTranslucencyJSON != null ? HSVColorPicker.HSVToRGB(sssTranslucencyJSON.val) : new Color(0.15f, 0.0f, 0.0f, 1.0f);
        
        DAZSkinV2 targetSkin = target.skin;
        bool appliedTextures = false;
        for (int i = 0; i < targetSkin.GPUmaterials.Length; i++)
        {
            Material mat;
            string region;
            bool isTeeth;
            if (!TryResolveSkinMaterial(target, i, out mat, out region, out isTeeth)) continue;
            
            mat.SetFloat("_SSSScale", subsurfaceScalerJSON.val);
            mat.SetColor("_SSSColor", color);
            mat.SetColor("_SSSFalloff", falloff);
            
            // Luminance attenuation
            mat.SetFloat("_SSSDarknessAttenuation", DefaultLuminanceAttenuation);
            mat.SetFloat("_SSSDarknessRange", luminanceRangeJSON != null ? luminanceRangeJSON.val : DefaultLuminanceRange);
            mat.SetFloat("_UseUnityGGXSpecular", useUnityGGXSpecularJSON != null && useUnityGGXSpecularJSON.val ? 1.0f : 0.0f);
            mat.SetFloat("_EnableTranslucency", enableTranslucencyJSON != null && enableTranslucencyJSON.val ? 1.0f : 0.0f);
            mat.SetFloat("_TranslucencyWrap", translucencyWrapJSON != null ? Mathf.Clamp(translucencyWrapJSON.val, 0f, 2f) : 1.0f);
            mat.SetFloat("_TranslucencyScaler", translucencyScalerJSON != null ? Mathf.Clamp(translucencyScalerJSON.val, 0.01f, 1f) : 0.15f);
            mat.SetFloat("_TranslucencyIntensity", Mathf.Clamp(translucencyIntensity, 0f, 2f));
            mat.SetColor("_SSSTranslucency", isTeeth ? TeethTranslucencyColor : translucency);
            
            // Apply Tessellation overrides
            float tessAmount = enableTessellationJSON != null && enableTessellationJSON.val ? EnabledTessellationAmount : DisabledTessellationAmount;
            Texture2D tessMaskTexture = GetTessMaskTexture(target, region) ?? Texture2D.whiteTexture;
            Texture2D detailNormalTexture = GetDetailNormalTexture(region);
            bool useDetailMaps = useDetailMapsJSON != null && useDetailMapsJSON.val;
            float detailNormalBlend = useDetailMaps && detailNormalTexture != null && detailNormalBlendJSON != null ? Mathf.Clamp01(detailNormalBlendJSON.val) : 0.0f;
            float detailNormalStrength = detailNormalStrengthJSON != null ? Mathf.Clamp(detailNormalStrengthJSON.val, 0f, 10f) : 1.0f;
            float detailNormalTiling = detailNormalTilingJSON != null ? Mathf.Round(detailNormalTilingJSON.val) : 60.0f;
            float detailNormalFlipY = detailNormalFlipYJSON != null && detailNormalFlipYJSON.val ? 1.0f : 0.0f;
            mat.SetFloat("_Tess", tessAmount);
            mat.SetFloat("_TessAmount", tessAmount);
            mat.SetFloat("_TessPhong", DefaultTessellationSmoothing);
            mat.SetFloat("_TessMin", DefaultTessellationMinDistance);
            mat.SetFloat("_TessMax", DefaultTessellationMaxDistance);
            mat.SetFloat("_TessCullAngle", tessCullAngleJSON != null ? tessCullAngleJSON.val : 15f);
            mat.SetFloat("_EnableTessellationCulling", enableTessellationCullingJSON != null && enableTessellationCullingJSON.val ? 1.0f : 0.0f);
            mat.SetFloat("_SkinSSSHideOriginalSurface", 0.0f);
            mat.SetFloat("_SkinUseSubdividedMeshInput", 0.0f);
            mat.SetFloat("_SkinHasSubdividedUVBuffer", 0.0f);
            mat.SetFloat("_SkinHasSubdividedNormalBuffer", 0.0f);
            mat.SetFloat("_SkinHasSubdividedTangentBuffer", 0.0f);
            mat.SetTexture("_SSSMaskTex", GetSSSMaskTexture(target, region) ?? Texture2D.whiteTexture);
            mat.SetTexture("_TessTex", tessMaskTexture);
            mat.SetTexture("_TessMaskTex", tessMaskTexture);
            mat.SetTexture("_TessCullOverrideTex", GetTessCullOverrideTexture(target, region) ?? Texture2D.blackTexture);
            mat.SetTexture("_DetailMap", detailNormalTexture != null ? detailNormalTexture : Texture2D.whiteTexture);
            mat.SetFloat("_DetailWeight", detailNormalBlend);
            mat.SetFloat("_DetailStrength", detailNormalStrength);
            mat.SetFloat("_DetailNormalFlipY", detailNormalFlipY);
            mat.SetTextureScale("_DetailMap", new Vector2(detailNormalTiling, detailNormalTiling));
            mat.SetTextureOffset("_DetailMap", Vector2.zero);
            appliedTextures = true;
            
            // Removed manual overrides for Shininess, SpecInt, DiffuseBumpiness, SpecularBumpiness.
            // VaM native parameter values will be preserved and automatically applied!
        }

        LogDebugMasksIfPending(target, appliedTextures);
    }

    private void RequestDebugMasksLog()
    {
        if (DebugMasks)
            debugMasksLogPending = true;
    }

    private void LogDebugMasksIfPending(PersonSkinTarget target, bool appliedTextures)
    {
        if (!DebugMasks || !debugMasksLogPending || !appliedTextures)
            return;

        if (debugMasksLastLogFrame == Time.frameCount)
        {
            debugMasksLogPending = false;
            return;
        }

        debugMasksLastLogFrame = Time.frameCount;
        debugMasksLogPending = false;
        string targetLabel = target != null && target.isMale ? "Male" : "Female";
        SuperController.LogMessage("SkinSSS DebugMasks (" + targetLabel + "): "
            + FormatDebugMaskRegion(target, "Face") + "; "
            + FormatDebugMaskRegion(target, "Mouth") + "; "
            + FormatDebugMaskRegion(target, "Torso") + "; "
            + FormatDebugMaskRegion(target, "Limbs") + "; "
            + FormatDebugMaskRegion(target, "Genitals"));
    }

    private string FormatDebugMaskRegion(PersonSkinTarget target, string region)
    {
        return region
            + " SSS=" + FormatDebugTexture(GetSSSMaskTexture(target, region), GetConfiguredMaskPath(target, region), "white fallback")
            + ", T=" + FormatDebugTexture(GetTessMaskTexture(target, region), GetConfiguredTessMaskPath(target, region), "white fallback")
            + ", OT=" + FormatDebugTexture(GetTessCullOverrideTexture(target, region), GetConfiguredTessCullOverridePath(target, region), "black fallback");
    }

    private string FormatDebugTexture(Texture2D tex, string configuredPath, string fallbackName)
    {
        string pathName = GetTexturePathDebugName(configuredPath);
        string textureName = tex != null ? GetTextureDebugName(tex) : fallbackName;
        if (string.IsNullOrEmpty(pathName))
            return textureName;

        return textureName + " [" + pathName + "]";
    }

    private string GetTexturePathDebugName(string path)
    {
        if (string.IsNullOrEmpty(path))
            return string.Empty;

        string normalized = path.Replace(":L", "").Replace("SELF:/", "").Replace('\\', '/');
        int slash = normalized.LastIndexOf('/');
        if (slash >= 0 && slash < normalized.Length - 1)
            return normalized.Substring(slash + 1);

        return normalized;
    }

    private string GetConfiguredMaskPath(string region)
    {
        return GetConfiguredMaskPath(null, region);
    }

    private string GetConfiguredMaskPath(PersonSkinTarget target, string region)
    {
        if (target != null && target.isMale)
        {
            if (region == "Face" && maleMaskFaceURL != null && !string.IsNullOrEmpty(maleMaskFaceURL.val)) return maleMaskFaceURL.val;
            if (region == "Mouth" && maleMaskMouthURL != null && !string.IsNullOrEmpty(maleMaskMouthURL.val)) return maleMaskMouthURL.val;
            if (region == "Torso" && maleMaskTorsoURL != null && !string.IsNullOrEmpty(maleMaskTorsoURL.val)) return maleMaskTorsoURL.val;
            if (region == "Limbs" && maleMaskLimbsURL != null && !string.IsNullOrEmpty(maleMaskLimbsURL.val)) return maleMaskLimbsURL.val;
            if (region == "Genitals" && maleMaskGenitalsURL != null && !string.IsNullOrEmpty(maleMaskGenitalsURL.val)) return maleMaskGenitalsURL.val;
            return GetDefaultMaleMaskPath(region);
        }

        if (region == "Face" && maskFaceURL != null && !string.IsNullOrEmpty(maskFaceURL.val)) return maskFaceURL.val;
        if (region == "Mouth" && maskMouthURL != null && !string.IsNullOrEmpty(maskMouthURL.val)) return maskMouthURL.val;
        if (region == "Torso" && maskTorsoURL != null && !string.IsNullOrEmpty(maskTorsoURL.val)) return maskTorsoURL.val;
        if (region == "Limbs" && maskLimbsURL != null && !string.IsNullOrEmpty(maskLimbsURL.val)) return maskLimbsURL.val;
        if (region == "Genitals" && maskGenitalsURL != null && !string.IsNullOrEmpty(maskGenitalsURL.val)) return maskGenitalsURL.val;
        return GetDefaultMaskPath(region);
    }

    private string GetConfiguredTessMaskPath(string region)
    {
        return GetConfiguredTessMaskPath(null, region);
    }

    private string GetConfiguredTessMaskPath(PersonSkinTarget target, string region)
    {
        if (target != null && target.isMale)
        {
            if (region == "Face" && maleTessMaskFaceURL != null && !string.IsNullOrEmpty(maleTessMaskFaceURL.val)) return maleTessMaskFaceURL.val;
            if (region == "Mouth" && maleTessMaskMouthURL != null && !string.IsNullOrEmpty(maleTessMaskMouthURL.val)) return maleTessMaskMouthURL.val;
            if (region == "Torso" && maleTessMaskTorsoURL != null && !string.IsNullOrEmpty(maleTessMaskTorsoURL.val)) return maleTessMaskTorsoURL.val;
            if (region == "Limbs" && maleTessMaskLimbsURL != null && !string.IsNullOrEmpty(maleTessMaskLimbsURL.val)) return maleTessMaskLimbsURL.val;
            if (region == "Genitals" && maleTessMaskGenitalsURL != null && !string.IsNullOrEmpty(maleTessMaskGenitalsURL.val)) return maleTessMaskGenitalsURL.val;
            return GetDefaultMaleTessMaskPath(region);
        }

        if (region == "Face" && tessMaskFaceURL != null && !string.IsNullOrEmpty(tessMaskFaceURL.val)) return tessMaskFaceURL.val;
        if (region == "Mouth" && tessMaskMouthURL != null && !string.IsNullOrEmpty(tessMaskMouthURL.val)) return tessMaskMouthURL.val;
        if (region == "Torso" && tessMaskTorsoURL != null && !string.IsNullOrEmpty(tessMaskTorsoURL.val)) return tessMaskTorsoURL.val;
        if (region == "Limbs" && tessMaskLimbsURL != null && !string.IsNullOrEmpty(tessMaskLimbsURL.val)) return tessMaskLimbsURL.val;
        if (region == "Genitals" && tessMaskGenitalsURL != null && !string.IsNullOrEmpty(tessMaskGenitalsURL.val)) return tessMaskGenitalsURL.val;
        return GetDefaultTessMaskPath(region);
    }

    private string GetConfiguredTessCullOverridePath(string region)
    {
        return GetConfiguredTessCullOverridePath(null, region);
    }

    private string GetConfiguredTessCullOverridePath(PersonSkinTarget target, string region)
    {
        if (target != null && target.isMale)
        {
            if (region == "Face" && maleTessCullOverrideFaceURL != null && !string.IsNullOrEmpty(maleTessCullOverrideFaceURL.val)) return maleTessCullOverrideFaceURL.val;
            if (region == "Mouth" && maleTessCullOverrideMouthURL != null && !string.IsNullOrEmpty(maleTessCullOverrideMouthURL.val)) return maleTessCullOverrideMouthURL.val;
            if (region == "Torso" && maleTessCullOverrideTorsoURL != null && !string.IsNullOrEmpty(maleTessCullOverrideTorsoURL.val)) return maleTessCullOverrideTorsoURL.val;
            if (region == "Limbs" && maleTessCullOverrideLimbsURL != null && !string.IsNullOrEmpty(maleTessCullOverrideLimbsURL.val)) return maleTessCullOverrideLimbsURL.val;
            if (region == "Genitals" && maleTessCullOverrideGenitalsURL != null && !string.IsNullOrEmpty(maleTessCullOverrideGenitalsURL.val)) return maleTessCullOverrideGenitalsURL.val;
            return GetDefaultMaleTessCullOverridePath(region);
        }

        if (region == "Face" && tessCullOverrideFaceURL != null && !string.IsNullOrEmpty(tessCullOverrideFaceURL.val)) return tessCullOverrideFaceURL.val;
        if (region == "Mouth" && tessCullOverrideMouthURL != null && !string.IsNullOrEmpty(tessCullOverrideMouthURL.val)) return tessCullOverrideMouthURL.val;
        if (region == "Torso" && tessCullOverrideTorsoURL != null && !string.IsNullOrEmpty(tessCullOverrideTorsoURL.val)) return tessCullOverrideTorsoURL.val;
        if (region == "Limbs" && tessCullOverrideLimbsURL != null && !string.IsNullOrEmpty(tessCullOverrideLimbsURL.val)) return tessCullOverrideLimbsURL.val;
        if (region == "Genitals" && tessCullOverrideGenitalsURL != null && !string.IsNullOrEmpty(tessCullOverrideGenitalsURL.val)) return tessCullOverrideGenitalsURL.val;
        return GetDefaultTessCullOverridePath(region);
    }
}
