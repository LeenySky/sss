using UnityEngine;
using MeshVR;

public partial class SkinSSS
{
    private class NativeShaderDefault
    {
        public string materialKey;
        public string shaderName;
        public bool hasTess;
        public float tess;
        public bool hasTessPhong;
        public float tessPhong;

        public NativeShaderDefault(string materialKey, string shaderName)
        {
            this.materialKey = materialKey;
            this.shaderName = shaderName;
        }

        public NativeShaderDefault(string materialKey, string shaderName, float tess, float tessPhong)
        {
            this.materialKey = materialKey;
            this.shaderName = shaderName;
            this.hasTess = true;
            this.tess = tess;
            this.hasTessPhong = true;
            this.tessPhong = tessPhong;
        }
    }

    private static readonly NativeShaderDefault[] NativeShaderDefaults = new NativeShaderDefault[]
    {
        new NativeShaderDefault("Legs", "Custom/Subsurface/GlossNMTessMappedFixedComputeBuff", 3.35f, 0.5f),
        new NativeShaderDefault("EyeReflection", "Marmoset/Transparent/Simple Glass/Specular IBLComputeBuff"),
        new NativeShaderDefault("Nostrils", "Custom/Subsurface/GlossCullComputeBuff"),
        new NativeShaderDefault("Lacrimals", "Custom/Subsurface/CullComputeBuff"),
        new NativeShaderDefault("Pupils", "Custom/Subsurface/CullComputeBuff"),
        new NativeShaderDefault("Lips", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Tear", "Custom/Subsurface/TransparentComputeBuff"),
        new NativeShaderDefault("Gums", "Custom/Subsurface/CullComputeBuff"),
        new NativeShaderDefault("Irises", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Teeth", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Cornea", "Custom/Subsurface/AlphaMaskComputeBuff"),
        new NativeShaderDefault("Face", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Toenails", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Sclera", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Fingernails", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Head", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Hands", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Shoulders", "Custom/Subsurface/GlossNMTessMappedFixedComputeBuff", 3.35f, 0.5f),
        new NativeShaderDefault("Neck", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Hips", "Custom/Subsurface/GlossNMTessMappedFixedComputeBuff", 3.35f, 0.5f),
        new NativeShaderDefault("Torso", "Custom/Subsurface/GlossNMTessMappedFixedComputeBuff", 3.35f, 0.5f),
        new NativeShaderDefault("Nipples", "Custom/Subsurface/GlossNMTessMappedFixedComputeBuff", 3.35f, 0.5f),
        new NativeShaderDefault("Forearms", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Feet", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Eyelashes", "Custom/Subsurface/TransparentGlossNoCullSeparateAlphaComputeBuff"),
        new NativeShaderDefault("Tongue", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("InnerMouth", "Custom/Subsurface/CullComputeBuff"),
        new NativeShaderDefault("Ears", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("defaultMat", "Custom/Subsurface/GlossNMTessMappedFixedComputeBuff", 3.35f, 0.5f)
    };

    private static readonly NativeShaderDefault[] MaleNativeShaderDefaults = new NativeShaderDefault[]
    {
        new NativeShaderDefault("Legs", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("EyeReflection", "Marmoset/Transparent/Simple Glass/Specular IBLComputeBuff"),
        new NativeShaderDefault("Nostrils", "Custom/Subsurface/GlossCullComputeBuff"),
        new NativeShaderDefault("Lacrimals", "Custom/Subsurface/CullComputeBuff"),
        new NativeShaderDefault("Pupils", "Custom/Subsurface/CullComputeBuff"),
        new NativeShaderDefault("Lips", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Tear", "Custom/Subsurface/TransparentGlossComputeBuff"),
        new NativeShaderDefault("Gums", "Custom/Subsurface/CullComputeBuff"),
        new NativeShaderDefault("Irises", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Teeth", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Cornea", "Custom/Subsurface/TransparentComputeBuff"),
        new NativeShaderDefault("Face", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Toenails", "Custom/Subsurface/GlossCullComputeBuff"),
        new NativeShaderDefault("Sclera", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Fingernails", "Custom/Subsurface/GlossCullComputeBuff"),
        new NativeShaderDefault("Head", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Ears", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Hands", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Shoulders", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Neck", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Hips", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Torso", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Nipples", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Forearms", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Feet", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Eyelashes", "Custom/Subsurface/TransparentGlossNoCullSeparateAlphaComputeBuff"),
        new NativeShaderDefault("Tongue", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("InnerMouth", "Custom/Subsurface/CullComputeBuff"),
        new NativeShaderDefault("Genitalia", "Custom/Subsurface/GlossNMCullComputeBuff"),
        new NativeShaderDefault("Anus", "Custom/Subsurface/TransparentGlossSeparateAlphaComputeBuff"),
        new NativeShaderDefault("defaultMat", "Custom/Subsurface/GlossNMCullComputeBuff")
    };

    void LogNativeShaderParams()
    {
        if (personTargets == null)
            return;

        for (int i = 0; i < personTargets.Count; i++)
            LogNativeShaderParams(personTargets[i]);
    }

    void LogNativeShaderParams(PersonSkinTarget target)
    {
        if (!DebugNativeShaderParams || target == null || target.skin == null || target.skin.GPUmaterials == null)
            return;

        DAZSkinV2 targetSkin = target.skin;
        for (int i = 0; i < targetSkin.GPUmaterials.Length; i++)
        {
            Material mat = targetSkin.GPUmaterials[i];
            if (mat == null)
                continue;

            string shaderName = mat.shader != null ? mat.shader.name : "<null shader>";
            bool isSkinRegion = IsSkinMaterial(target, i);
            float tessValue;
            float phongValue;
            bool hasTess = TryGetMaterialFloatProperty(mat, out tessValue, "_Tess", "_TessAmount", "_Tessellation", "_TessValue");
            bool hasPhong = TryGetMaterialFloatProperty(mat, out phongValue, "_TessPhong", "_PhongStrength", "_Phong", "_TessellationSmoothing");
            Texture tessTexture;
            bool hasTessTexture = TryGetMaterialTextureProperty(mat, out tessTexture, "_TessTex", "_TessMaskTex");

            string region = isSkinRegion ? GetRegionForMaterial(mat.name) : "NonSkin";
            string enabledState = targetSkin.materialsEnabled != null && i < targetSkin.materialsEnabled.Length && targetSkin.materialsEnabled[i] ? "enabled" : "disabled";
            string tessText = hasTess ? tessValue.ToString("F3") : "n/a";
            string phongText = hasPhong ? phongValue.ToString("F3") : "n/a";
            string tessTextureText = hasTessTexture ? GetTextureDebugName(tessTexture) : "n/a";

            SuperController.LogMessage(
                "SkinSSS NativeShaderParams: atom='" + target.atomKey +
                "', material='" + mat.name +
                "', region='" + region +
                "', state='" + enabledState +
                "', shader='" + shaderName +
                "', tess='" + tessText +
                "', phong='" + phongText +
                "', tessTex='" + tessTextureText +
                "'");
        }
    }

    bool TryGetMaterialFloatProperty(Material mat, out float value, params string[] propertyNames)
    {
        value = 0f;
        if (mat == null || propertyNames == null)
            return false;

        for (int i = 0; i < propertyNames.Length; i++)
        {
            string propertyName = propertyNames[i];
            if (string.IsNullOrEmpty(propertyName))
                continue;

            if (mat.HasProperty(propertyName))
            {
                value = mat.GetFloat(propertyName);
                return true;
            }
        }

        return false;
    }

    bool TryGetMaterialTextureProperty(Material mat, out Texture value, params string[] propertyNames)
    {
        value = null;
        if (mat == null || propertyNames == null)
            return false;

        for (int i = 0; i < propertyNames.Length; i++)
        {
            string propertyName = propertyNames[i];
            if (string.IsNullOrEmpty(propertyName))
                continue;

            if (mat.HasProperty(propertyName))
            {
                value = mat.GetTexture(propertyName);
                return true;
            }
        }

        return false;
    }

    string GetTextureDebugName(Texture tex)
    {
        if (tex == null)
            return "<null>";

        return !string.IsNullOrEmpty(tex.name) ? tex.name : "<unnamed>";
    }

    string GetMaterialDefaultKey(string matName)
    {
        if (string.IsNullOrEmpty(matName)) return string.Empty;

        int lastDash = matName.LastIndexOf('-');
        if (lastDash > 0 && lastDash < matName.Length - 1)
        {
            bool numericSuffix = true;
            for (int i = lastDash + 1; i < matName.Length; i++)
            {
                if (!char.IsDigit(matName[i]))
                {
                    numericSuffix = false;
                    break;
                }
            }

            if (numericSuffix)
                return matName.Substring(0, lastDash);
        }

        return matName;
    }

    NativeShaderDefault GetNativeShaderDefault(string matName)
    {
        return GetNativeShaderDefault(NativeShaderDefaults, matName);
    }

    NativeShaderDefault GetNativeShaderDefault(PersonSkinTarget target, string matName)
    {
        if (target != null && target.isMale)
        {
            NativeShaderDefault maleDefault = GetNativeShaderDefault(MaleNativeShaderDefaults, matName);
            if (maleDefault != null)
                return maleDefault;
        }

        return GetNativeShaderDefault(matName);
    }

    NativeShaderDefault GetNativeShaderDefault(NativeShaderDefault[] defaults, string matName)
    {
        string materialKey = GetMaterialDefaultKey(matName);
        if (defaults == null)
            return null;

        for (int i = 0; i < defaults.Length; i++)
        {
            if (defaults[i].materialKey == materialKey)
                return defaults[i];
        }

        return null;
    }
}