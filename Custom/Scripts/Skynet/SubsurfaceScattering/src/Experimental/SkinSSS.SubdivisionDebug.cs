using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using MeshVR;  

public partial class SkinSSS
{
    private const string DebugViewSubdivision = "Subdivision";
    private const string SkinSubdivisionComputeAssetName = "FluidSkinSubdivision";
    private const string SkinSubdivisionRenderShaderAssetName = "SkinMeshVerticesRender";
    private const string SkinSubdivisionMergeKernelName = "MergeOverlappingVertices";
    private const string SkinSubdivisionKernelName = "SubdivideTrianglesOnce";

    private ComputeShader skinSubdivisionComputeShader;
    private int skinSubdivisionMergeKernel = -1;
    private int skinSubdivisionKernel = -1;
    private bool hasSkinSubdivisionMergeKernel;
    private bool hasSkinSubdivisionKernel;
    private Material skinSubdivisionWireframeMaterial;
    private Dictionary<DAZSkinV2, SkinSubdivisionTriangleCache> skinSubdivisionCaches;
    private List<DAZSkinV2> skinSubdivisionStaleSkins;
    private bool skinSubdivisionMissingAssetsLogged;
    private bool subdivisionSkinBufferOverrideWasActive;
    private static float SubdivisionMeshEdgesOpacity = 0.6f;
    private static float SubdivisionCheckeredTextureOpacity = 0.90f;
    private static bool DebugSubdivisionSkinMeshDraw = true;
    private static readonly int SkinVertexBufferID = Shader.PropertyToID("_SkinVertexBuffer");
    private static readonly int SkinTriangleIndexBufferID = Shader.PropertyToID("_SkinTriangleIndexBuffer");
    private static readonly int SkinSubdividedVertexBufferID = Shader.PropertyToID("_SkinSubdividedVertexBuffer");
    private static readonly int SkinUVBufferID = Shader.PropertyToID("_SkinUVBuffer");
    private static readonly int SkinSubdividedUVBufferID = Shader.PropertyToID("_SkinSubdividedUVBuffer");
    private static readonly int SkinUseSubdividedVerticesID = Shader.PropertyToID("_SkinUseSubdividedVertices");
    private static readonly int SkinUseCheckerID = Shader.PropertyToID("_SkinUseChecker");
    private static readonly int SkinCheckerScaleID = Shader.PropertyToID("_SkinCheckerScale");
    private static readonly int SkinLocalToWorldID = Shader.PropertyToID("_SkinLocalToWorld");
    private static readonly int SkinViewProjectionID = Shader.PropertyToID("_SkinViewProjection");
    private static readonly int SkinProjectionFlipYID = Shader.PropertyToID("_SkinProjectionFlipY");
    private static readonly int ColorID = Shader.PropertyToID("_Color");
    private static readonly int WireColorID = Shader.PropertyToID("_WireColor");
    private static readonly int WireThicknessID = Shader.PropertyToID("_WireThickness");
    private static readonly int SkinSSSHideOriginalSurfaceID = Shader.PropertyToID("_SkinSSSHideOriginalSurface");
    private static readonly int SkinUseSubdividedMeshInputID = Shader.PropertyToID("_SkinUseSubdividedMeshInput");
    private static readonly int SkinHasSubdividedUVBufferID = Shader.PropertyToID("_SkinHasSubdividedUVBuffer");
    private static readonly int SkinHasSubdividedNormalBufferID = Shader.PropertyToID("_SkinHasSubdividedNormalBuffer");
    private static readonly int SkinHasSubdividedTangentBufferID = Shader.PropertyToID("_SkinHasSubdividedTangentBuffer");
    private static readonly int TessID = Shader.PropertyToID("_Tess");
    private static readonly int TessPhongID = Shader.PropertyToID("_TessPhong");
    private static readonly int SkinSubdividedNormalBufferID = Shader.PropertyToID("_SkinSubdividedNormalBuffer");
    private static readonly int SkinSubdividedTangentBufferID = Shader.PropertyToID("_SkinSubdividedTangentBuffer");
    private static readonly int DazVertsBufferID = Shader.PropertyToID("verts");

    private static readonly Color[] SkinSubdivisionMaterialTints = new Color[]
    {
        new Color(0.05f, 0.95f, 1.00f, 1.0f),
        new Color(0.35f, 1.00f, 0.55f, 1.0f),
        new Color(1.00f, 0.80f, 0.25f, 1.0f),
        new Color(1.00f, 0.35f, 0.55f, 1.0f),
        new Color(0.55f, 0.65f, 1.00f, 1.0f),
        new Color(0.95f, 0.55f, 1.00f, 1.0f),
        new Color(0.35f, 0.95f, 0.75f, 1.0f),
        new Color(1.00f, 0.55f, 0.25f, 1.0f)
    };

    private class SkinSubdivisionTriangleCache
    {
        internal ComputeBuffer indexBuffer;
        internal int[] sourceArray;
        internal int[] filteredIndices;
        internal Mesh filteredMesh;
        internal int filteredSignature;
        internal int filteredVertexLimit;
        internal int indexCount;
        internal int vertexLimit;
        internal ComputeBuffer sourceUVBuffer;
        internal Mesh sourceUVMesh;
        internal int sourceUVVertexLimit;
        internal int sourceUVCount;
        internal SkinSubdivisionTriangleCache[] materialSlotCaches;
        internal ComputeBuffer subdividedVertexBuffer;
        internal ComputeBuffer subdividedUVBuffer;
        internal ComputeBuffer subdividedNormalBuffer;
        internal ComputeBuffer subdividedTangentBuffer;
        internal Mesh subdividedDrawMesh;
        internal MaterialPropertyBlock subdividedDrawProperties;
        internal int subdividedVertexCount;
        internal int subdividedUVCount;
        internal int subdividedNormalCount;
        internal int subdividedTangentCount;
        internal int subdividedDrawMeshVertexCount;
        internal int subdividedSourceIndexCount;
        internal ComputeBuffer faceAdjacencyBuffer;
        internal ComputeBuffer vertexFaceOffsetBuffer;
        internal ComputeBuffer vertexFaceCountBuffer;
        internal ComputeBuffer vertexFaceIndexBuffer;
        internal ComputeBuffer vertexNeighborOffsetBuffer;
        internal ComputeBuffer vertexNeighborCountBuffer;
        internal ComputeBuffer vertexNeighborIndexBuffer;
        internal ComputeBuffer vertexBoundaryNeighborOffsetBuffer;
        internal ComputeBuffer vertexBoundaryNeighborCountBuffer;
        internal ComputeBuffer vertexBoundaryNeighborIndexBuffer;
        internal ComputeBuffer topologyIndexBuffer;
        internal ComputeBuffer triangleTopologyFaceBuffer;
        internal ComputeBuffer vertexMergeIndexBuffer;
        internal ComputeBuffer vertexMergeGroupOffsetBuffer;
        internal ComputeBuffer vertexMergeGroupCountBuffer;
        internal ComputeBuffer vertexMergeGroupIndexBuffer;
        internal ComputeBuffer mergedVertexBuffer;
        internal ComputeBuffer mergedNormalBuffer;
        internal ComputeBuffer mergedTangentBuffer;
        internal int[] subdivisionTopologySourceArray;
        internal int subdivisionTopologyIndexCount;
        internal int subdivisionTopologyVertexLimit;
        internal int[] vertexMergeIndices;
        internal Mesh vertexMergeMesh;
        internal int vertexMergeLimit;
        internal int vertexMergeGroupIndexCount;
        internal int mergedVertexCount;
        internal int mergedNormalCount;
        internal int mergedTangentCount;
        internal int[] triangleTopologyMapSourceArray;
        internal int[] triangleTopologyMapTopologyArray;
        internal int triangleTopologyMapIndexCount;
        internal int triangleTopologyMapTopologyIndexCount;
        internal bool inputProbeLogged;
        internal int inputProbeSignature;
        internal bool debugStatusLogged;
        internal int debugStatusSignature;

        internal void Release()
        {
            ReleaseMaterialSlotCaches();
            ReleaseBuffer(ref indexBuffer);
            ReleaseBuffer(ref sourceUVBuffer);
            ReleaseSubdivisionBuffers();

            sourceArray = null;
            filteredIndices = null;
            filteredMesh = null;
            filteredSignature = 0;
            filteredVertexLimit = 0;
            indexCount = 0;
            vertexLimit = 0;
            sourceUVMesh = null;
            sourceUVVertexLimit = 0;
            sourceUVCount = 0;
        }

        internal void ReleaseMaterialSlotCaches()
        {
            if (materialSlotCaches == null)
                return;

            for (int slotIndex = 0; slotIndex < materialSlotCaches.Length; slotIndex++)
            {
                if (materialSlotCaches[slotIndex] != null)
                    materialSlotCaches[slotIndex].Release();
            }

            materialSlotCaches = null;
        }

        internal void ReleaseSubdivisionBuffers()
        {
            ReleaseBuffer(ref subdividedVertexBuffer);
            ReleaseBuffer(ref subdividedUVBuffer);
            ReleaseBuffer(ref subdividedNormalBuffer);
            ReleaseBuffer(ref subdividedTangentBuffer);
            ReleaseDrawMesh();
            ReleaseBuffer(ref faceAdjacencyBuffer);
            ReleaseBuffer(ref vertexFaceOffsetBuffer);
            ReleaseBuffer(ref vertexFaceCountBuffer);
            ReleaseBuffer(ref vertexFaceIndexBuffer);
            ReleaseBuffer(ref vertexNeighborOffsetBuffer);
            ReleaseBuffer(ref vertexNeighborCountBuffer);
            ReleaseBuffer(ref vertexNeighborIndexBuffer);
            ReleaseBuffer(ref vertexBoundaryNeighborOffsetBuffer);
            ReleaseBuffer(ref vertexBoundaryNeighborCountBuffer);
            ReleaseBuffer(ref vertexBoundaryNeighborIndexBuffer);
            ReleaseBuffer(ref topologyIndexBuffer);
            ReleaseBuffer(ref triangleTopologyFaceBuffer);
            ReleaseBuffer(ref vertexMergeIndexBuffer);
            ReleaseBuffer(ref vertexMergeGroupOffsetBuffer);
            ReleaseBuffer(ref vertexMergeGroupCountBuffer);
            ReleaseBuffer(ref vertexMergeGroupIndexBuffer);
            ReleaseBuffer(ref mergedVertexBuffer);
            ReleaseBuffer(ref mergedNormalBuffer);
            ReleaseBuffer(ref mergedTangentBuffer);

            subdividedVertexCount = 0;
            subdividedUVCount = 0;
            subdividedNormalCount = 0;
            subdividedTangentCount = 0;
            subdividedDrawMeshVertexCount = 0;
            subdividedSourceIndexCount = 0;
            subdivisionTopologySourceArray = null;
            subdivisionTopologyIndexCount = 0;
            subdivisionTopologyVertexLimit = 0;
            vertexMergeIndices = null;
            vertexMergeMesh = null;
            vertexMergeLimit = 0;
            vertexMergeGroupIndexCount = 0;
            mergedVertexCount = 0;
            mergedNormalCount = 0;
            mergedTangentCount = 0;
            triangleTopologyMapSourceArray = null;
            triangleTopologyMapTopologyArray = null;
            triangleTopologyMapIndexCount = 0;
            triangleTopologyMapTopologyIndexCount = 0;
            inputProbeLogged = false;
            inputProbeSignature = 0;
            debugStatusLogged = false;
            debugStatusSignature = 0;
        }

        internal void ReleaseDrawMesh()
        {
            if (subdividedDrawMesh != null)
            {
                UnityEngine.Object.Destroy(subdividedDrawMesh);
                subdividedDrawMesh = null;
            }

            subdividedDrawMeshVertexCount = 0;
        }

        private void ReleaseBuffer(ref ComputeBuffer buffer)
        {
            if (buffer == null)
                return;

            buffer.Release();
            buffer = null;
        }
    }

    void LoadSkinSubdivisionAssets()
    {
        if (assetBundleRequest == null || assetBundleRequest.assetBundle == null)
            return;

        skinSubdivisionComputeShader = assetBundleRequest.assetBundle.LoadAsset<ComputeShader>(SkinSubdivisionComputeAssetName);
        ResolveSkinSubdivisionKernel();

        Shader subdivisionWireframeShader = assetBundleRequest.assetBundle.LoadAsset<Shader>(SkinSubdivisionRenderShaderAssetName);
        if (subdivisionWireframeShader != null)
        {
            if (skinSubdivisionWireframeMaterial == null || skinSubdivisionWireframeMaterial.shader != subdivisionWireframeShader)
            {
                if (skinSubdivisionWireframeMaterial != null)
                    Destroy(skinSubdivisionWireframeMaterial);

                skinSubdivisionWireframeMaterial = new Material(subdivisionWireframeShader);
            }
        }

        bool ready = HasSkinSubdivisionDebugResources();
        if (DebugNormal && !ready && !skinSubdivisionMissingAssetsLogged)
        {
            SuperController.LogMessage("SkinSSS: Subdivision needs FluidSkinSubdivision compute with merge/subdivide kernels and SkinMeshVerticesRender shader in sssassets.assetbundle");
            skinSubdivisionMissingAssetsLogged = true;
        }
    }

    void ResolveSkinSubdivisionKernel()
    {
        hasSkinSubdivisionKernel = false;
        hasSkinSubdivisionMergeKernel = false;
        skinSubdivisionMergeKernel = -1;
        skinSubdivisionKernel = -1;

        if (skinSubdivisionComputeShader == null)
            return;

        try
        {
            skinSubdivisionMergeKernel = skinSubdivisionComputeShader.FindKernel(SkinSubdivisionMergeKernelName);
            skinSubdivisionKernel = skinSubdivisionComputeShader.FindKernel(SkinSubdivisionKernelName);
            hasSkinSubdivisionMergeKernel = true;
            hasSkinSubdivisionKernel = true;
        }
        catch (Exception)
        {
            hasSkinSubdivisionMergeKernel = false;
            hasSkinSubdivisionKernel = false;
            skinSubdivisionMergeKernel = -1;
            skinSubdivisionKernel = -1;
        }
    }

    public Material GetSkinSubdivisionWireframeMaterial()
    {
        return skinSubdivisionWireframeMaterial;
    }

    public bool HasSkinSubdivisionDebugResources()
    {
        return skinSubdivisionWireframeMaterial != null
            && skinSubdivisionWireframeMaterial.shader != null
            && skinSubdivisionComputeShader != null
            && hasSkinSubdivisionMergeKernel
            && hasSkinSubdivisionKernel;
    }

    public int GetSkinSubdivisionDebugSkinCount()
    {
        if (personTargets == null)
            return 0;

        int count = 0;
        for (int targetIndex = 0; targetIndex < personTargets.Count; targetIndex++)
        {
            if (IsSubdivisionDebugTargetActive(personTargets[targetIndex]))
                count++;
        }

        return count;
    }

    public int GetSkinSubdivisionDebugDrawCount()
    {
        int skinCount = GetSkinSubdivisionDebugSkinCount();
        int drawCount = 0;
        for (int skinIndex = 0; skinIndex < skinCount; skinIndex++)
            drawCount += GetSkinSubdivisionDebugMaterialSlotCount(skinIndex);

        return drawCount;
    }

    public int GetSkinSubdivisionDebugMaterialSlotCount(int skinIndex)
    {
        DAZSkinV2 skin = GetSkinSubdivisionDebugSkin(skinIndex);
        if (skin == null || skin.dazMesh == null || skin.dazMesh.morphedUVMappedMesh == null)
            return 0;

        Mesh sourceMesh = skin.dazMesh.morphedUVMappedMesh;
        int count = 0;
        for (int materialSlot = 0; materialSlot < sourceMesh.subMeshCount; materialSlot++)
        {
            if (IsSkinSubdivisionMaterialSlotDrawn(skin, materialSlot))
                count++;
        }

        return count;
    }

    public int ConfigureSkinSubdivisionWireframeProperties(MaterialPropertyBlock properties, Camera renderCamera, int skinIndex, int stereoEye, bool renderIntoTexture)
    {
        return ConfigureSkinSubdivisionWireframeProperties(properties, renderCamera, skinIndex, 0, stereoEye, renderIntoTexture);
    }

    public int ConfigureSkinSubdivisionWireframeProperties(MaterialPropertyBlock properties, Camera renderCamera, int skinIndex, int materialSlotOrdinal, int stereoEye, bool renderIntoTexture)
    {
        if (properties == null || renderCamera == null || !HasSkinSubdivisionDebugResources())
            return 0;

        DAZSkinV2 skin = GetSkinSubdivisionDebugSkin(skinIndex);
        if (skin == null)
            return 0;

        ComputeBuffer vertexBuffer = ResolvePreferredSkinVertexBuffer(skin);
        int vertexCount = ResolveSkinVertexCount(skin, vertexBuffer);
        if (vertexBuffer == null || vertexCount <= 0)
            return 0;

        int materialSlot = ResolveSkinSubdivisionMaterialSlot(skin, materialSlotOrdinal);
        if (materialSlot < 0)
            return 0;

        string triangleLabel;
        int triangleIndexCount;
        SkinSubdivisionTriangleCache rootCache = GetSkinSubdivisionCache(skin);
        SkinSubdivisionTriangleCache slotCache = GetSkinSubdivisionMaterialSlotCache(skin, materialSlot);
        ComputeBuffer triangleIndexBuffer = EnsureSkinMaterialSlotTriangleIndexBuffer(skin, vertexCount, materialSlot, slotCache, false, out triangleLabel, out triangleIndexCount);
        if (rootCache == null || slotCache == null || triangleIndexBuffer == null || triangleIndexCount <= 0)
            return 0;

        string topologyLabel;
        int topologyIndexCount;
        int[] topologyTriangles = ResolveSkinTriangleSource(skin, vertexCount, rootCache, false, out topologyLabel, out topologyIndexCount);
        if (topologyTriangles == null || topologyIndexCount <= 0)
            return 0;

        if (!PrepareSkinSubdivisionMergedInput(rootCache, skin, vertexBuffer, vertexCount, null, null))
            return 0;

        bool hasUVBuffer;
        ComputeBuffer uvBuffer = EnsureSkinSubdivisionUVBuffer(skin, vertexCount, rootCache, out hasUVBuffer);
        int subdividedVertexCount = PrepareSkinSubdivisionBuffer(slotCache, rootCache, triangleIndexBuffer, triangleIndexCount, vertexCount, topologyTriangles, topologyIndexCount, uvBuffer, null, null);
        if (subdividedVertexCount <= 0 || slotCache.subdividedVertexBuffer == null)
            return 0;

        Matrix4x4 viewMatrix;
        Matrix4x4 projectionMatrix;
        if (stereoEye == 0)
        {
            viewMatrix = renderCamera.GetStereoViewMatrix(Camera.StereoscopicEye.Left);
            projectionMatrix = renderCamera.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left);
        }
        else if (stereoEye == 1)
        {
            viewMatrix = renderCamera.GetStereoViewMatrix(Camera.StereoscopicEye.Right);
            projectionMatrix = renderCamera.GetStereoProjectionMatrix(Camera.StereoscopicEye.Right);
        }
        else
        {
            viewMatrix = renderCamera.worldToCameraMatrix;
            projectionMatrix = renderCamera.projectionMatrix;
        }

        Matrix4x4 gpuProjectionMatrix = GL.GetGPUProjectionMatrix(projectionMatrix, renderIntoTexture);
        Matrix4x4 skinDrawMatrix = Matrix4x4.identity;
        skinDrawMatrix.m03 += skin.drawOffset.x;
        skinDrawMatrix.m13 += skin.drawOffset.y;
        skinDrawMatrix.m23 += skin.drawOffset.z;

        properties.Clear();
        properties.SetBuffer(SkinVertexBufferID, vertexBuffer);
        properties.SetBuffer(SkinTriangleIndexBufferID, triangleIndexBuffer);
        properties.SetBuffer(SkinSubdividedVertexBufferID, slotCache.subdividedVertexBuffer);
        if (uvBuffer != null && slotCache.subdividedUVBuffer != null)
        {
            properties.SetBuffer(SkinUVBufferID, uvBuffer);
            properties.SetBuffer(SkinSubdividedUVBufferID, slotCache.subdividedUVBuffer);
        }
        properties.SetFloat(SkinUseSubdividedVerticesID, 1.0f);
        properties.SetFloat(SkinUseCheckerID, hasUVBuffer && slotCache.subdividedUVBuffer != null ? 1.0f : 0.0f);
        properties.SetFloat(SkinCheckerScaleID, 42.0f);
        properties.SetMatrix(SkinLocalToWorldID, skinDrawMatrix);
        properties.SetMatrix(SkinViewProjectionID, gpuProjectionMatrix * viewMatrix);
        properties.SetFloat(SkinProjectionFlipYID, -1.0f);
        Color tint = GetSkinSubdivisionMaterialTint(materialSlot);
        Color wireTint = Color.Lerp(tint, Color.white, 0.35f);
        properties.SetColor(ColorID, new Color(tint.r, tint.g, tint.b, SubdivisionCheckeredTextureOpacity));
        properties.SetColor(WireColorID, new Color(wireTint.r, wireTint.g, wireTint.b, SubdivisionMeshEdgesOpacity));
        properties.SetFloat(WireThicknessID, 1.0f);

        return subdividedVertexCount;
    }

    void LogSkinSubdivisionDebugStatus(SkinSubdivisionTriangleCache cache, int skinIndex, int materialSlot, string materialName, int subdividedVertexCount, string triangleLabel, string bufferLabel, bool hasUVBuffer)
    {
        if (cache == null)
            return;

        int signature = subdividedVertexCount;
        signature = signature * 31 + materialSlot;
        signature = signature * 31 + (hasUVBuffer ? 1 : 0);
        signature = signature * 31 + (triangleLabel != null ? triangleLabel.GetHashCode() : 0);
        signature = signature * 31 + (bufferLabel != null ? bufferLabel.GetHashCode() : 0);
        if (cache.debugStatusLogged && cache.debugStatusSignature == signature)
            return;

        cache.debugStatusLogged = true;
        cache.debugStatusSignature = signature;

        SuperController.LogMessage("SkinSSS: Subdivision debug skin " + skinIndex + " material slot " + materialSlot + " " + materialName + " drawing " + (subdividedVertexCount / 3) + " checkered triangles from " + triangleLabel + " using " + bufferLabel + " uv=" + (hasUVBuffer ? "on" : "off"));
    }

    void LogSkinSubdivisionInputProbe(DAZSkinV2 skin, int skinIndex, SkinSubdivisionTriangleCache cache, ComputeBuffer vertexBuffer, string vertexLabel, string triangleLabel, int triangleIndexCount, int vertexCount)
    {
        if (!DebugNormal || skin == null || cache == null)
            return;

        int signature = ComputeSkinSubdivisionInputProbeSignature(skin, vertexBuffer, vertexLabel, triangleLabel, triangleIndexCount, vertexCount);
        if (cache.inputProbeLogged && cache.inputProbeSignature == signature)
            return;

        cache.inputProbeLogged = true;
        cache.inputProbeSignature = signature;

        string normalLabel;
        ComputeBuffer normalBuffer = ResolvePreferredSkinNormalBuffer(skin, out normalLabel);
        string tangentLabel;
        ComputeBuffer tangentBuffer = ResolvePreferredSkinTangentBuffer(skin, out tangentLabel);

        SuperController.LogMessage(
            "SkinSSS SubdivisionProbe: skin " + skinIndex +
            " smoothing=" + (skin.useSmoothing ? "on" : "off") +
            " vertexSource=" + vertexLabel + " " + FormatSkinSubdivisionBufferProbe(vertexBuffer, vertexCount) +
            " triangleSource=" + triangleLabel +
            " triangles=" + (triangleIndexCount / 3));

        LogSkinSubdivisionBufferProbe("rawVertsBuffer", skin.rawVertsBuffer, vertexCount);
        LogSkinSubdivisionBufferProbe("smoothedVertsBuffer", skin.smoothedVertsBuffer, vertexCount);
        LogSkinSubdivisionBufferProbe("delayedVertsBuffer", skin.delayedVertsBuffer, vertexCount);
        LogSkinSubdivisionBufferProbe("verticesBuffer1", skin._verticesBuffer1, vertexCount);
        LogSkinSubdivisionBufferProbe("verticesBuffer2", skin._verticesBuffer2, vertexCount);
        LogSkinSubdivisionBufferProbe("normalsBuffer", skin.normalsBuffer, vertexCount);
        LogSkinSubdivisionBufferProbe("surfaceNormalsBuffer", skin.surfaceNormalsBuffer, vertexCount);
        LogSkinSubdivisionBufferProbe("delayedNormalsBuffer", skin.delayedNormalsBuffer, vertexCount);
        LogSkinSubdivisionBufferProbe("tangentsBuffer", skin.tangentsBuffer, vertexCount);
        LogSkinSubdivisionBufferProbe("delayedTangentsBuffer", skin.delayedTangentsBuffer, vertexCount);

        SuperController.LogMessage("SkinSSS SubdivisionProbe: preferred normal=" + normalLabel + " " + FormatSkinSubdivisionBufferProbe(normalBuffer, vertexCount) + " preferred tangent=" + tangentLabel + " " + FormatSkinSubdivisionBufferProbe(tangentBuffer, vertexCount));
        LogSkinSubdivisionMeshProbe(skin, vertexCount);
        LogSkinSubdivisionMaterialProbe(skin);
    }

    int ComputeSkinSubdivisionInputProbeSignature(DAZSkinV2 skin, ComputeBuffer vertexBuffer, string vertexLabel, string triangleLabel, int triangleIndexCount, int vertexCount)
    {
        unchecked
        {
            int signature = 17;
            signature = signature * 31 + vertexCount;
            signature = signature * 31 + triangleIndexCount;
            signature = signature * 31 + (skin != null && skin.useSmoothing ? 1 : 0);
            signature = signature * 31 + (vertexLabel != null ? vertexLabel.GetHashCode() : 0);
            signature = signature * 31 + (triangleLabel != null ? triangleLabel.GetHashCode() : 0);
            signature = AddSkinSubdivisionBufferSignature(signature, vertexBuffer);

            if (skin != null)
            {
                signature = AddSkinSubdivisionBufferSignature(signature, skin.rawVertsBuffer);
                signature = AddSkinSubdivisionBufferSignature(signature, skin.smoothedVertsBuffer);
                signature = AddSkinSubdivisionBufferSignature(signature, skin.delayedVertsBuffer);
                signature = AddSkinSubdivisionBufferSignature(signature, skin._verticesBuffer1);
                signature = AddSkinSubdivisionBufferSignature(signature, skin._verticesBuffer2);
                signature = AddSkinSubdivisionBufferSignature(signature, skin.normalsBuffer);
                signature = AddSkinSubdivisionBufferSignature(signature, skin.surfaceNormalsBuffer);
                signature = AddSkinSubdivisionBufferSignature(signature, skin.delayedNormalsBuffer);
                signature = AddSkinSubdivisionBufferSignature(signature, skin.tangentsBuffer);
                signature = AddSkinSubdivisionBufferSignature(signature, skin.delayedTangentsBuffer);

                if (skin.dazMesh != null)
                {
                    signature = signature * 31 + skin.dazMesh.numUVVertices;
                    signature = signature * 31 + (skin.dazMesh.baseVertices != null ? skin.dazMesh.baseVertices.Length : 0);
                    signature = signature * 31 + (skin.dazMesh.baseTriangles != null ? skin.dazMesh.baseTriangles.Length : 0);
                    signature = signature * 31 + (skin.dazMesh.UVTriangles != null ? skin.dazMesh.UVTriangles.Length : 0);
                    signature = signature * 31 + (skin.dazMesh.morphedUVMappedMesh != null ? skin.dazMesh.morphedUVMappedMesh.GetInstanceID() : 0);
                    signature = signature * 31 + (skin.dazMesh.morphedUVMappedMesh != null ? skin.dazMesh.morphedUVMappedMesh.vertexCount : 0);
                    signature = signature * 31 + (skin.dazMesh.morphedUVMappedMesh != null ? skin.dazMesh.morphedUVMappedMesh.subMeshCount : 0);
                }

                signature = signature * 31 + (skin.GPUmaterials != null ? skin.GPUmaterials.Length : 0);
                signature = signature * 31 + (skin.materialsEnabled != null ? skin.materialsEnabled.Length : 0);
            }

            return signature;
        }
    }

    int AddSkinSubdivisionBufferSignature(int signature, ComputeBuffer buffer)
    {
        unchecked
        {
            signature = signature * 31 + (buffer != null ? buffer.count : 0);
            signature = signature * 31 + (buffer != null ? buffer.stride : 0);
            return signature;
        }
    }

    ComputeBuffer ResolvePreferredSkinNormalBuffer(DAZSkinV2 skin, out string label)
    {
        label = "none";
        if (skin == null)
            return null;

        if (skin.delayDisplayOneFrame && skin.delayedNormalsBuffer != null)
        {
            label = "delayedNormalsBuffer";
            return skin.delayedNormalsBuffer;
        }

        if (skin.normalsBuffer != null)
        {
            label = "normalsBuffer";
            return skin.normalsBuffer;
        }

        if (skin.delayedNormalsBuffer != null)
        {
            label = "delayedNormalsBuffer";
            return skin.delayedNormalsBuffer;
        }

        return null;
    }

    ComputeBuffer ResolvePreferredSkinNormalBuffer(DAZSkinV2 skin)
    {
        if (skin == null)
            return null;

        if (skin.delayDisplayOneFrame && skin.delayedNormalsBuffer != null)
            return skin.delayedNormalsBuffer;

        if (skin.normalsBuffer != null)
            return skin.normalsBuffer;

        if (skin.delayedNormalsBuffer != null)
            return skin.delayedNormalsBuffer;

        return null;
    }

    ComputeBuffer ResolvePreferredSkinTangentBuffer(DAZSkinV2 skin, out string label)
    {
        label = "none";
        if (skin == null)
            return null;

        if (skin.delayDisplayOneFrame && skin.delayedTangentsBuffer != null)
        {
            label = "delayedTangentsBuffer";
            return skin.delayedTangentsBuffer;
        }

        if (skin.tangentsBuffer != null)
        {
            label = "tangentsBuffer";
            return skin.tangentsBuffer;
        }

        if (skin.delayedTangentsBuffer != null)
        {
            label = "delayedTangentsBuffer";
            return skin.delayedTangentsBuffer;
        }

        return null;
    }

    ComputeBuffer ResolvePreferredSkinTangentBuffer(DAZSkinV2 skin)
    {
        if (skin == null)
            return null;

        if (skin.delayDisplayOneFrame && skin.delayedTangentsBuffer != null)
            return skin.delayedTangentsBuffer;

        if (skin.tangentsBuffer != null)
            return skin.tangentsBuffer;

        if (skin.delayedTangentsBuffer != null)
            return skin.delayedTangentsBuffer;

        return null;
    }

    void LogSkinSubdivisionBufferProbe(string label, ComputeBuffer buffer, int vertexCount)
    {
        SuperController.LogMessage("SkinSSS SubdivisionProbe: " + label + " " + FormatSkinSubdivisionBufferProbe(buffer, vertexCount));
    }

    string FormatSkinSubdivisionBufferProbe(ComputeBuffer buffer, int vertexCount)
    {
        if (buffer == null)
            return "null";

        int usableCount = vertexCount > 0 ? Mathf.Min(buffer.count, vertexCount) : buffer.count;
        return "count=" + buffer.count + " stride=" + buffer.stride + " usable=" + usableCount;
    }

    void LogSkinSubdivisionMeshProbe(DAZSkinV2 skin, int vertexCount)
    {
        if (skin == null || skin.dazMesh == null)
        {
            SuperController.LogMessage("SkinSSS SubdivisionProbe: dazMesh unavailable");
            return;
        }

        int baseVertexCount = skin.dazMesh.baseVertices != null ? skin.dazMesh.baseVertices.Length : 0;
        int baseIndexCount = skin.dazMesh.baseTriangles != null ? skin.dazMesh.baseTriangles.Length : 0;
        int uvIndexCount = skin.dazMesh.UVTriangles != null ? skin.dazMesh.UVTriangles.Length : 0;
        Mesh uvMesh = skin.dazMesh.morphedUVMappedMesh;

        SuperController.LogMessage(
            "SkinSSS SubdivisionProbe: dazMesh baseVerts=" + baseVertexCount +
            " numUVVertices=" + skin.dazMesh.numUVVertices +
            " baseTriangles=" + (baseIndexCount / 3) +
            " uvTriangles=" + (uvIndexCount / 3) +
            " usableVerts=" + vertexCount);

        if (uvMesh == null)
        {
            SuperController.LogMessage("SkinSSS SubdivisionProbe: morphedUVMappedMesh unavailable");
            return;
        }

        int uvCount = 0;
        int normalCount = 0;
        int tangentCount = 0;
        try
        {
            Vector2[] uvs = uvMesh.uv;
            Vector3[] normals = uvMesh.normals;
            Vector4[] tangents = uvMesh.tangents;
            uvCount = uvs != null ? uvs.Length : 0;
            normalCount = normals != null ? normals.Length : 0;
            tangentCount = tangents != null ? tangents.Length : 0;
        }
        catch (Exception e)
        {
            SuperController.LogMessage("SkinSSS SubdivisionProbe: morphedUVMappedMesh channel probe failed - " + e.Message);
        }

        SuperController.LogMessage(
            "SkinSSS SubdivisionProbe: morphedUVMappedMesh vertices=" + uvMesh.vertexCount +
            " subMeshes=" + uvMesh.subMeshCount +
            " uv=" + uvCount +
            " normals=" + normalCount +
            " tangents=" + tangentCount);
    }

    void LogSkinSubdivisionMaterialProbe(DAZSkinV2 skin)
    {
        if (skin == null)
            return;

        int gpuMaterialCount = skin.GPUmaterials != null ? skin.GPUmaterials.Length : 0;
        int enabledCount = 0;
        if (skin.materialsEnabled != null)
        {
            for (int materialIndex = 0; materialIndex < skin.materialsEnabled.Length; materialIndex++)
            {
                if (skin.materialsEnabled[materialIndex])
                    enabledCount++;
            }
        }

        Mesh sourceMesh = skin.dazMesh != null ? skin.dazMesh.morphedUVMappedMesh : null;
        int subMeshCount = sourceMesh != null ? sourceMesh.subMeshCount : 0;
        int drawnSubMeshCount = 0;
        for (int subMeshIndex = 0; subMeshIndex < subMeshCount; subMeshIndex++)
        {
            if (IsSkinSubdivisionMaterialSlotDrawn(skin, subMeshIndex))
                drawnSubMeshCount++;
        }

        SuperController.LogMessage(
            "SkinSSS SubdivisionProbe: GPUmaterials=" + gpuMaterialCount +
            " materialsEnabled=" + (skin.materialsEnabled != null ? skin.materialsEnabled.Length.ToString() : "null") +
            " enabled=" + enabledCount +
            " meshSubMeshes=" + subMeshCount +
            " drawnSubMeshes=" + drawnSubMeshCount);
    }

    bool IsSubdivisionDebugTargetActive(PersonSkinTarget target)
    {
        if (target == null || !target.selected || target.skin == null)
            return false;
        if (target.atom != null && !target.atom.on)
            return false;

        return true;
    }

    DAZSkinV2 GetSkinSubdivisionDebugSkin(int skinIndex)
    {
        if (personTargets == null || skinIndex < 0)
            return null;

        int activeIndex = 0;
        for (int targetIndex = 0; targetIndex < personTargets.Count; targetIndex++)
        {
            PersonSkinTarget target = personTargets[targetIndex];
            if (!IsSubdivisionDebugTargetActive(target))
                continue;

            if (activeIndex == skinIndex)
                return target.skin;

            activeIndex++;
        }

        return null;
    }

    PersonSkinTarget FindSkinSubdivisionTarget(DAZSkinV2 skin)
    {
        if (skin == null || personTargets == null)
            return null;

        for (int targetIndex = 0; targetIndex < personTargets.Count; targetIndex++)
        {
            PersonSkinTarget target = personTargets[targetIndex];
            if (target != null && target.skin == skin)
                return target;
        }

        return null;
    }

    bool IsSkinInSelectedSubdivisionTargets(DAZSkinV2 skin)
    {
        if (skin == null || personTargets == null)
            return false;

        for (int targetIndex = 0; targetIndex < personTargets.Count; targetIndex++)
        {
            PersonSkinTarget target = personTargets[targetIndex];
            if (IsSubdivisionDebugTargetActive(target) && target.skin == skin)
                return true;
        }

        return false;
    }

    SkinSubdivisionTriangleCache GetSkinSubdivisionCache(DAZSkinV2 skin)
    {
        if (skin == null)
            return null;

        if (skinSubdivisionCaches == null)
            skinSubdivisionCaches = new Dictionary<DAZSkinV2, SkinSubdivisionTriangleCache>(4);

        SkinSubdivisionTriangleCache cache;
        if (!skinSubdivisionCaches.TryGetValue(skin, out cache))
        {
            cache = new SkinSubdivisionTriangleCache();
            skinSubdivisionCaches[skin] = cache;
        }

        return cache;
    }

    SkinSubdivisionTriangleCache GetSkinSubdivisionMaterialSlotCache(DAZSkinV2 skin, int materialSlot)
    {
        if (skin == null || skin.dazMesh == null || skin.dazMesh.morphedUVMappedMesh == null || materialSlot < 0)
            return null;

        SkinSubdivisionTriangleCache rootCache = GetSkinSubdivisionCache(skin);
        if (rootCache == null)
            return null;

        int subMeshCount = skin.dazMesh.morphedUVMappedMesh.subMeshCount;
        if (materialSlot >= subMeshCount)
            return null;

        if (rootCache.materialSlotCaches == null || rootCache.materialSlotCaches.Length != subMeshCount)
        {
            rootCache.ReleaseMaterialSlotCaches();
            rootCache.materialSlotCaches = new SkinSubdivisionTriangleCache[subMeshCount];
        }

        SkinSubdivisionTriangleCache slotCache = rootCache.materialSlotCaches[materialSlot];
        if (slotCache == null)
        {
            slotCache = new SkinSubdivisionTriangleCache();
            rootCache.materialSlotCaches[materialSlot] = slotCache;
        }

        return slotCache;
    }

    int ResolveSkinSubdivisionMaterialSlot(DAZSkinV2 skin, int materialSlotOrdinal)
    {
        if (skin == null || skin.dazMesh == null || skin.dazMesh.morphedUVMappedMesh == null || materialSlotOrdinal < 0)
            return -1;

        Mesh sourceMesh = skin.dazMesh.morphedUVMappedMesh;
        int ordinal = 0;
        for (int materialSlot = 0; materialSlot < sourceMesh.subMeshCount; materialSlot++)
        {
            if (!IsSkinSubdivisionMaterialSlotDrawn(skin, materialSlot))
                continue;

            if (ordinal == materialSlotOrdinal)
                return materialSlot;

            ordinal++;
        }

        return -1;
    }

    string GetSkinSubdivisionMaterialName(DAZSkinV2 skin, int materialSlot)
    {
        if (skin != null && skin.GPUmaterials != null && materialSlot >= 0 && materialSlot < skin.GPUmaterials.Length && skin.GPUmaterials[materialSlot] != null)
            return skin.GPUmaterials[materialSlot].name;

        if (skin != null && skin.dazMesh != null && skin.dazMesh.materials != null && materialSlot >= 0 && materialSlot < skin.dazMesh.materials.Length && skin.dazMesh.materials[materialSlot] != null)
            return skin.dazMesh.materials[materialSlot].name;

        return "unnamed";
    }

    Color GetSkinSubdivisionMaterialTint(int materialSlot)
    {
        if (SkinSubdivisionMaterialTints == null || SkinSubdivisionMaterialTints.Length == 0)
            return Color.cyan;

        int tintIndex = Mathf.Abs(materialSlot) % SkinSubdivisionMaterialTints.Length;
        Color tint = SkinSubdivisionMaterialTints[tintIndex];
        float groupScale = 1.0f - Mathf.Min(0.24f, (materialSlot / SkinSubdivisionMaterialTints.Length) * 0.035f);
        return new Color(tint.r * groupScale, tint.g * groupScale, tint.b * groupScale, 1.0f);
    }

    ComputeBuffer EnsureSkinSubdivisionUVBuffer(DAZSkinV2 skin, int vertexCount, SkinSubdivisionTriangleCache cache, out bool hasUVBuffer)
    {
        hasUVBuffer = false;
        if (skin == null || skin.dazMesh == null || skin.dazMesh.morphedUVMappedMesh == null || cache == null || vertexCount <= 0)
            return null;

        Mesh sourceMesh = skin.dazMesh.morphedUVMappedMesh;
        if (cache.sourceUVBuffer != null
            && cache.sourceUVMesh == sourceMesh
            && cache.sourceUVVertexLimit == vertexCount
            && cache.sourceUVCount >= vertexCount)
        {
            hasUVBuffer = true;
            return cache.sourceUVBuffer;
        }

        Vector2[] uvs = null;
        try
        {
            uvs = sourceMesh.uv;
        }
        catch (Exception e)
        {
            if (DebugNormal)
                SuperController.LogMessage("SkinSSS: Subdivision UV probe failed - " + e.Message);
        }

        if (uvs == null || uvs.Length < vertexCount)
        {
            if (cache.sourceUVBuffer != null)
            {
                cache.sourceUVBuffer.Release();
                cache.sourceUVBuffer = null;
            }

            cache.sourceUVMesh = null;
            cache.sourceUVVertexLimit = 0;
            cache.sourceUVCount = 0;
            return null;
        }

        if (cache.sourceUVBuffer != null)
        {
            cache.sourceUVBuffer.Release();
            cache.sourceUVBuffer = null;
        }

        cache.sourceUVBuffer = new ComputeBuffer(vertexCount, sizeof(float) * 2);
        cache.sourceUVBuffer.SetData(uvs, 0, 0, vertexCount);
        cache.sourceUVMesh = sourceMesh;
        cache.sourceUVVertexLimit = vertexCount;
        cache.sourceUVCount = uvs.Length;
        hasUVBuffer = true;
        return cache.sourceUVBuffer;
    }

    void PruneSkinSubdivisionCaches()
    {
        if (skinSubdivisionCaches == null || skinSubdivisionCaches.Count == 0)
            return;

        if (skinSubdivisionStaleSkins == null)
            skinSubdivisionStaleSkins = new List<DAZSkinV2>(4);

        skinSubdivisionStaleSkins.Clear();
        foreach (KeyValuePair<DAZSkinV2, SkinSubdivisionTriangleCache> cacheEntry in skinSubdivisionCaches)
        {
            if (cacheEntry.Key == null || !IsSkinInSelectedSubdivisionTargets(cacheEntry.Key))
                skinSubdivisionStaleSkins.Add(cacheEntry.Key);
        }

        for (int staleIndex = 0; staleIndex < skinSubdivisionStaleSkins.Count; staleIndex++)
        {
            DAZSkinV2 skin = skinSubdivisionStaleSkins[staleIndex];
            SkinSubdivisionTriangleCache cache;
            if (skinSubdivisionCaches.TryGetValue(skin, out cache) && cache != null)
                cache.Release();
            skinSubdivisionCaches.Remove(skin);
        }

        skinSubdivisionStaleSkins.Clear();
    }

    void ReleaseSkinSubdivisionCaches()
    {
        if (subdivisionSkinBufferOverrideWasActive)
            RestoreSubdivisionSkinBufferOverrideBuffers();

        if (skinSubdivisionCaches != null)
        {
            foreach (KeyValuePair<DAZSkinV2, SkinSubdivisionTriangleCache> cacheEntry in skinSubdivisionCaches)
            {
                if (cacheEntry.Value != null)
                    cacheEntry.Value.Release();
            }

            skinSubdivisionCaches.Clear();
        }

        if (skinSubdivisionStaleSkins != null)
            skinSubdivisionStaleSkins.Clear();
    }

    void ReleaseSkinSubdivisionDebugResources()
    {
        ReleaseSkinSubdivisionCaches();

        if (skinSubdivisionWireframeMaterial != null)
        {
            Destroy(skinSubdivisionWireframeMaterial);
            skinSubdivisionWireframeMaterial = null;
        }

        skinSubdivisionComputeShader = null;
        skinSubdivisionMergeKernel = -1;
        skinSubdivisionKernel = -1;
        hasSkinSubdivisionMergeKernel = false;
        hasSkinSubdivisionKernel = false;
    }

    ComputeBuffer ResolvePreferredSkinVertexBuffer(DAZSkinV2 skin, out string label)
    {
        label = "none";
        if (skin == null)
            return null;

        if (skin.delayDisplayOneFrame && skin.delayedVertsBuffer != null)
        {
            label = "delayedVertsBuffer";
            return skin.delayedVertsBuffer;
        }

        if (skin.useSmoothing && skin.smoothedVertsBuffer != null)
        {
            label = "smoothedVertsBuffer";
            return skin.smoothedVertsBuffer;
        }

        if (skin.rawVertsBuffer != null)
        {
            label = "rawVertsBuffer";
            return skin.rawVertsBuffer;
        }

        if (skin.smoothedVertsBuffer != null)
        {
            label = "smoothedVertsBuffer";
            return skin.smoothedVertsBuffer;
        }

        if (skin._verticesBuffer1 != null)
        {
            label = "_verticesBuffer1";
            return skin._verticesBuffer1;
        }

        if (skin._verticesBuffer2 != null)
        {
            label = "_verticesBuffer2";
            return skin._verticesBuffer2;
        }

        return null;
    }

    ComputeBuffer ResolvePreferredSkinVertexBuffer(DAZSkinV2 skin)
    {
        if (skin == null)
            return null;

        if (skin.delayDisplayOneFrame && skin.delayedVertsBuffer != null)
            return skin.delayedVertsBuffer;

        if (skin.useSmoothing && skin.smoothedVertsBuffer != null)
            return skin.smoothedVertsBuffer;

        if (skin.rawVertsBuffer != null)
            return skin.rawVertsBuffer;

        if (skin.smoothedVertsBuffer != null)
            return skin.smoothedVertsBuffer;

        if (skin._verticesBuffer1 != null)
            return skin._verticesBuffer1;

        if (skin._verticesBuffer2 != null)
            return skin._verticesBuffer2;

        return null;
    }

    int ResolveSkinVertexCount(DAZSkinV2 skin, ComputeBuffer buffer)
    {
        if (buffer == null)
            return 0;

        int count = buffer.count;
        if (skin != null && skin.dazMesh != null && skin.dazMesh.numUVVertices > 0)
            count = Mathf.Min(count, skin.dazMesh.numUVVertices);
        else if (skin != null && skin.rawSkinnedVerts != null && skin.rawSkinnedVerts.Length > 0)
            count = Mathf.Min(count, skin.rawSkinnedVerts.Length);

        return Mathf.Max(0, count);
    }

    bool PrepareSkinSubdivisionMergedInput(SkinSubdivisionTriangleCache cache, DAZSkinV2 skin, ComputeBuffer vertexBuffer, int vertexCount, ComputeBuffer normalBuffer, ComputeBuffer tangentBuffer)
    {
        if (!hasSkinSubdivisionMergeKernel || skinSubdivisionComputeShader == null || cache == null || vertexBuffer == null || vertexCount <= 0)
            return false;

        if (!EnsureSkinSubdivisionMergeBuffers(skin, vertexCount, cache))
            return false;

        if (cache.mergedVertexBuffer == null || cache.mergedVertexCount != vertexCount)
        {
            if (cache.mergedVertexBuffer != null)
            {
                cache.mergedVertexBuffer.Release();
                cache.mergedVertexBuffer = null;
            }

            cache.mergedVertexBuffer = new ComputeBuffer(vertexCount, sizeof(float) * 3);
            cache.mergedVertexCount = vertexCount;
        }

        skinSubdivisionComputeShader.SetInt("_SkinVertexCount", vertexCount);
        skinSubdivisionComputeShader.SetFloat("_SkinHasNormalBuffer", 0.0f);
        skinSubdivisionComputeShader.SetFloat("_SkinHasTangentBuffer", 0.0f);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionMergeKernel, "_SkinVertexBuffer", vertexBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionMergeKernel, "_SkinVertexMergeGroupOffset", cache.vertexMergeGroupOffsetBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionMergeKernel, "_SkinVertexMergeGroupCount", cache.vertexMergeGroupCountBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionMergeKernel, "_SkinVertexMergeGroupIndices", cache.vertexMergeGroupIndexBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionMergeKernel, "_SkinMergedVertices", cache.mergedVertexBuffer);

        skinSubdivisionComputeShader.Dispatch(skinSubdivisionMergeKernel, Mathf.CeilToInt(vertexCount / 256f), 1, 1);
        return true;
    }

    bool EnsureSkinSubdivisionMergeBuffers(DAZSkinV2 skin, int vertexCount, SkinSubdivisionTriangleCache cache)
    {
        if (skin == null || skin.dazMesh == null || skin.dazMesh.morphedUVMappedMesh == null || cache == null || vertexCount <= 0)
            return false;

        Mesh sourceMesh = skin.dazMesh.morphedUVMappedMesh;
        if (cache.vertexMergeMesh == sourceMesh
            && cache.vertexMergeLimit == vertexCount
            && cache.vertexMergeIndices != null
            && cache.vertexMergeIndexBuffer != null
            && cache.vertexMergeGroupOffsetBuffer != null
            && cache.vertexMergeGroupCountBuffer != null
            && cache.vertexMergeGroupIndexBuffer != null)
            return true;

        ReleaseSkinSubdivisionMergeBuffers(cache);

        Vector3[] vertices = null;
        try
        {
            vertices = sourceMesh.vertices;
        }
        catch (Exception e)
        {
            if (DebugNormal)
                SuperController.LogMessage("SkinSSS: Subdivision merge probe failed - " + e.Message);
        }

        if (vertices == null || vertices.Length < vertexCount)
            return false;

        Dictionary<SkinSubdivisionVertexKey, List<int>> mergeGroups = new Dictionary<SkinSubdivisionVertexKey, List<int>>(vertexCount);
        for (int vertexIndex = 0; vertexIndex < vertexCount; vertexIndex++)
        {
            SkinSubdivisionVertexKey key = new SkinSubdivisionVertexKey(vertices[vertexIndex]);
            List<int> group;
            if (!mergeGroups.TryGetValue(key, out group))
            {
                group = new List<int>(2);
                mergeGroups.Add(key, group);
            }

            group.Add(vertexIndex);
        }

        int[] mergeIndices = new int[vertexCount];
        int[] mergeGroupOffsets = new int[vertexCount];
        int[] mergeGroupCounts = new int[vertexCount];
        List<int> mergeGroupIndices = new List<int>(vertexCount);

        foreach (KeyValuePair<SkinSubdivisionVertexKey, List<int>> mergeGroup in mergeGroups)
        {
            List<int> group = mergeGroup.Value;
            if (group == null || group.Count == 0)
                continue;

            int canonicalVertexIndex = group[0];
            for (int groupMemberIndex = 1; groupMemberIndex < group.Count; groupMemberIndex++)
            {
                if (group[groupMemberIndex] < canonicalVertexIndex)
                    canonicalVertexIndex = group[groupMemberIndex];
            }

            int groupOffset = mergeGroupIndices.Count;
            for (int groupMemberIndex = 0; groupMemberIndex < group.Count; groupMemberIndex++)
                mergeGroupIndices.Add(group[groupMemberIndex]);

            for (int groupMemberIndex = 0; groupMemberIndex < group.Count; groupMemberIndex++)
            {
                int vertexIndex = group[groupMemberIndex];
                mergeIndices[vertexIndex] = canonicalVertexIndex;
                mergeGroupOffsets[vertexIndex] = groupOffset;
                mergeGroupCounts[vertexIndex] = group.Count;
            }
        }

        cache.vertexMergeIndexBuffer = CreateSubdivisionIntBuffer(mergeIndices);
        cache.vertexMergeGroupOffsetBuffer = CreateSubdivisionIntBuffer(mergeGroupOffsets);
        cache.vertexMergeGroupCountBuffer = CreateSubdivisionIntBuffer(mergeGroupCounts);
        cache.vertexMergeGroupIndexBuffer = CreateSubdivisionIntBuffer(mergeGroupIndices.ToArray());
        cache.vertexMergeIndices = mergeIndices;
        cache.vertexMergeMesh = sourceMesh;
        cache.vertexMergeLimit = vertexCount;
        cache.vertexMergeGroupIndexCount = mergeGroupIndices.Count;
        return true;
    }

    void ReleaseSkinSubdivisionMergeBuffers(SkinSubdivisionTriangleCache cache)
    {
        if (cache == null)
            return;

        if (cache.vertexMergeIndexBuffer != null)
        {
            cache.vertexMergeIndexBuffer.Release();
            cache.vertexMergeIndexBuffer = null;
        }
        if (cache.vertexMergeGroupOffsetBuffer != null)
        {
            cache.vertexMergeGroupOffsetBuffer.Release();
            cache.vertexMergeGroupOffsetBuffer = null;
        }
        if (cache.vertexMergeGroupCountBuffer != null)
        {
            cache.vertexMergeGroupCountBuffer.Release();
            cache.vertexMergeGroupCountBuffer = null;
        }
        if (cache.vertexMergeGroupIndexBuffer != null)
        {
            cache.vertexMergeGroupIndexBuffer.Release();
            cache.vertexMergeGroupIndexBuffer = null;
        }
        if (cache.mergedVertexBuffer != null)
        {
            cache.mergedVertexBuffer.Release();
            cache.mergedVertexBuffer = null;
        }
        if (cache.mergedNormalBuffer != null)
        {
            cache.mergedNormalBuffer.Release();
            cache.mergedNormalBuffer = null;
        }
        if (cache.mergedTangentBuffer != null)
        {
            cache.mergedTangentBuffer.Release();
            cache.mergedTangentBuffer = null;
        }

        cache.vertexMergeIndices = null;
        cache.vertexMergeMesh = null;
        cache.vertexMergeLimit = 0;
        cache.vertexMergeGroupIndexCount = 0;
        cache.mergedVertexCount = 0;
        cache.mergedNormalCount = 0;
        cache.mergedTangentCount = 0;
    }

    int PrepareSkinSubdivisionBuffer(SkinSubdivisionTriangleCache cache, SkinSubdivisionTriangleCache topologyCache, ComputeBuffer triangleIndexBuffer, int triangleIndexCount, int vertexCount, int[] topologyTriangles, int topologyIndexCount, ComputeBuffer uvBuffer, ComputeBuffer normalBuffer, ComputeBuffer tangentBuffer)
    {
        if (!hasSkinSubdivisionKernel || skinSubdivisionComputeShader == null || cache == null || topologyCache == null || topologyCache.mergedVertexBuffer == null || triangleIndexBuffer == null)
            return 0;

        int sourceTriangleCount = triangleIndexCount / 3;
        if (sourceTriangleCount <= 0)
            return 0;

        if (!EnsureSkinSubdivisionTopologyBuffers(topologyCache, vertexCount, topologyTriangles, topologyIndexCount))
            return 0;

        if (!EnsureSkinSubdivisionTriangleTopologyMap(cache, triangleIndexCount, topologyTriangles, topologyIndexCount))
            return 0;

        int subdividedVertexCount = sourceTriangleCount * 18;
        if (cache.subdividedVertexBuffer != null
            && (cache.subdividedVertexCount != subdividedVertexCount || cache.subdividedSourceIndexCount != triangleIndexCount))
        {
            cache.subdividedVertexBuffer.Release();
            cache.subdividedVertexBuffer = null;
            if (cache.subdividedUVBuffer != null)
            {
                cache.subdividedUVBuffer.Release();
                cache.subdividedUVBuffer = null;
            }
            if (cache.subdividedNormalBuffer != null)
            {
                cache.subdividedNormalBuffer.Release();
                cache.subdividedNormalBuffer = null;
            }
            if (cache.subdividedTangentBuffer != null)
            {
                cache.subdividedTangentBuffer.Release();
                cache.subdividedTangentBuffer = null;
            }
            cache.subdividedVertexCount = 0;
            cache.subdividedUVCount = 0;
            cache.subdividedNormalCount = 0;
            cache.subdividedTangentCount = 0;
            cache.subdividedSourceIndexCount = 0;
        }

        if (cache.subdividedVertexBuffer == null)
        {
            cache.subdividedVertexBuffer = new ComputeBuffer(subdividedVertexCount, sizeof(float) * 3);
            cache.subdividedVertexCount = subdividedVertexCount;
            cache.subdividedSourceIndexCount = triangleIndexCount;
        }

        if (uvBuffer != null && (cache.subdividedUVBuffer == null || cache.subdividedUVCount != subdividedVertexCount))
        {
            if (cache.subdividedUVBuffer != null)
            {
                cache.subdividedUVBuffer.Release();
                cache.subdividedUVBuffer = null;
            }

            cache.subdividedUVBuffer = new ComputeBuffer(subdividedVertexCount, sizeof(float) * 2);
            cache.subdividedUVCount = subdividedVertexCount;
        }

        if (normalBuffer != null && (cache.subdividedNormalBuffer == null || cache.subdividedNormalCount != subdividedVertexCount))
        {
            if (cache.subdividedNormalBuffer != null)
            {
                cache.subdividedNormalBuffer.Release();
                cache.subdividedNormalBuffer = null;
            }

            cache.subdividedNormalBuffer = new ComputeBuffer(subdividedVertexCount, sizeof(float) * 3);
            cache.subdividedNormalCount = subdividedVertexCount;
        }

        bool canBuildNormalBuffer = normalBuffer != null;
        bool canBuildTangentBuffer = canBuildNormalBuffer && tangentBuffer != null;
        if (canBuildTangentBuffer && (cache.subdividedTangentBuffer == null || cache.subdividedTangentCount != subdividedVertexCount))
        {
            if (cache.subdividedTangentBuffer != null)
            {
                cache.subdividedTangentBuffer.Release();
                cache.subdividedTangentBuffer = null;
            }

            cache.subdividedTangentBuffer = new ComputeBuffer(subdividedVertexCount, sizeof(float) * 4);
            cache.subdividedTangentCount = subdividedVertexCount;
        }

        skinSubdivisionComputeShader.SetInt("_SkinTriangleCount", sourceTriangleCount);
        skinSubdivisionComputeShader.SetFloat("_SkinHasUVBuffer", uvBuffer != null && cache.subdividedUVBuffer != null ? 1.0f : 0.0f);
        skinSubdivisionComputeShader.SetFloat("_SkinHasNormalBuffer", canBuildNormalBuffer && cache.subdividedNormalBuffer != null ? 1.0f : 0.0f);
        skinSubdivisionComputeShader.SetFloat("_SkinHasTangentBuffer", canBuildTangentBuffer && cache.subdividedTangentBuffer != null ? 1.0f : 0.0f);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinTriangleIndexBuffer", triangleIndexBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinTopologyTriangleIndexBuffer", topologyCache.topologyIndexBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinTriangleTopologyFaceBuffer", cache.triangleTopologyFaceBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinFaceAdjacency", topologyCache.faceAdjacencyBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinVertexFaceOffset", topologyCache.vertexFaceOffsetBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinVertexFaceCount", topologyCache.vertexFaceCountBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinVertexFaceIndices", topologyCache.vertexFaceIndexBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinVertexNeighborOffset", topologyCache.vertexNeighborOffsetBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinVertexNeighborCount", topologyCache.vertexNeighborCountBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinVertexNeighborIndices", topologyCache.vertexNeighborIndexBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinVertexBoundaryNeighborOffset", topologyCache.vertexBoundaryNeighborOffsetBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinVertexBoundaryNeighborCount", topologyCache.vertexBoundaryNeighborCountBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinVertexBoundaryNeighborIndices", topologyCache.vertexBoundaryNeighborIndexBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinVertexMergeIndex", topologyCache.vertexMergeIndexBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinMergedVertices", topologyCache.mergedVertexBuffer);
        skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinSubdividedVertices", cache.subdividedVertexBuffer);
        if (uvBuffer != null && cache.subdividedUVBuffer != null)
        {
            skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinUVBuffer", uvBuffer);
            skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinSubdividedUVs", cache.subdividedUVBuffer);
        }
        if (canBuildNormalBuffer && cache.subdividedNormalBuffer != null)
        {
            skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinNormalBuffer", normalBuffer);
            skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinSubdividedNormals", cache.subdividedNormalBuffer);
        }
        if (canBuildTangentBuffer && cache.subdividedTangentBuffer != null)
        {
            skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinTangentBuffer", tangentBuffer);
            skinSubdivisionComputeShader.SetBuffer(skinSubdivisionKernel, "_SkinSubdividedTangents", cache.subdividedTangentBuffer);
        }
        skinSubdivisionComputeShader.Dispatch(skinSubdivisionKernel, Mathf.CeilToInt(sourceTriangleCount / 256f), 1, 1);

        return subdividedVertexCount;
    }

    void LateUpdate()
    {
        DrawSubdivisionSkinMeshesLateUpdate();
    }

    void DrawSubdivisionSkinMeshesLateUpdate()
    {
        if (!DebugSubdivisionSkinMeshDraw || !IsGPUSubdivisionEnabled())
        {
            if (subdivisionSkinBufferOverrideWasActive)
                RestoreSubdivisionSkinBufferOverrideBuffers();
            return;
        }

        if (!HasSkinSubdivisionDebugResources() || personTargets == null)
        {
            if (subdivisionSkinBufferOverrideWasActive)
                RestoreSubdivisionSkinBufferOverrideBuffers();
            return;
        }

        bool drewAny = false;
        for (int targetIndex = 0; targetIndex < personTargets.Count; targetIndex++)
        {
            if (DrawSubdivisionSkinMeshes(personTargets[targetIndex]))
                drewAny = true;
        }

        if (drewAny)
            subdivisionSkinBufferOverrideWasActive = true;
        else if (subdivisionSkinBufferOverrideWasActive)
            RestoreSubdivisionSkinBufferOverrideBuffers();
    }

    bool IsGPUSubdivisionEnabled()
    {
        return ExperimentalSkinSubdivision && (useGPUSubdivisionJSON == null || useGPUSubdivisionJSON.val);
    }

    bool IsSubdivisionOriginalDazDrawSuppressionEnabled()
    {
        return ExperimentalSkinSubdivision
            && useGPUSubdivisionJSON != null && useGPUSubdivisionJSON.val
            && suppressOriginalDAZSkinDrawJSON != null && suppressOriginalDAZSkinDrawJSON.val;
    }

    bool IsSubdivisionOriginalDazMaterialSuppressed(PersonSkinTarget target, int materialIndex)
    {
        if (target == null || target.skin == null || materialIndex < 0)
            return false;
        if (!target.subdivisionMaterialsSuppressed || target.subdivisionSuppressedSkin != target.skin)
            return false;
        if (target.subdivisionOriginalMaterialsEnabled == null || target.subdivisionSuppressedMaterialSlots == null)
            return false;
        if (materialIndex >= target.subdivisionOriginalMaterialsEnabled.Length || materialIndex >= target.subdivisionSuppressedMaterialSlots.Length)
            return false;

        return target.subdivisionSuppressedMaterialSlots[materialIndex] && target.subdivisionOriginalMaterialsEnabled[materialIndex];
    }

    PersonSkinTarget GetSubdivisionTargetForSkin(DAZSkinV2 skin)
    {
        if (skin == null || personTargets == null)
            return null;

        for (int targetIndex = 0; targetIndex < personTargets.Count; targetIndex++)
        {
            PersonSkinTarget target = personTargets[targetIndex];
            if (target != null && target.skin == skin)
                return target;
        }

        return null;
    }

    bool[] PrepareSubdivisionDrawnMaterialSlots(PersonSkinTarget target, int materialCount)
    {
        if (target == null || materialCount <= 0)
            return null;

        if (target.subdivisionDrawnMaterialSlots == null || target.subdivisionDrawnMaterialSlots.Length != materialCount)
            target.subdivisionDrawnMaterialSlots = new bool[materialCount];

        for (int materialIndex = 0; materialIndex < materialCount; materialIndex++)
            target.subdivisionDrawnMaterialSlots[materialIndex] = false;

        return target.subdivisionDrawnMaterialSlots;
    }

    void UpdateSubdivisionOriginalDazMaterialDrawSuppression(PersonSkinTarget target, DAZSkinV2 skin, bool[] drawnMaterialSlots, int materialCount, bool drewAny)
    {
        if (!IsSubdivisionOriginalDazDrawSuppressionEnabled() || target == null || skin == null || skin.materialsEnabled == null || drawnMaterialSlots == null || materialCount <= 0 || !drewAny)
        {
            RestoreSubdivisionOriginalDazMaterialDraw(target);
            return;
        }

        if (target.subdivisionSuppressedSkin != null && target.subdivisionSuppressedSkin != skin)
            RestoreSubdivisionOriginalDazMaterialDraw(target);

        if (target.subdivisionOriginalMaterialsEnabled == null
            || target.subdivisionOriginalMaterialsEnabled.Length != materialCount
            || target.subdivisionSuppressedMaterialSlots == null
            || target.subdivisionSuppressedMaterialSlots.Length != materialCount
            || target.subdivisionSuppressedSkin != skin)
        {
            target.subdivisionOriginalMaterialsEnabled = new bool[materialCount];
            target.subdivisionSuppressedMaterialSlots = new bool[materialCount];
            target.subdivisionSuppressedSkin = skin;
            for (int materialIndex = 0; materialIndex < materialCount; materialIndex++)
            {
                target.subdivisionOriginalMaterialsEnabled[materialIndex] = materialIndex < skin.materialsEnabled.Length && skin.materialsEnabled[materialIndex];
                target.subdivisionSuppressedMaterialSlots[materialIndex] = false;
            }
        }

        bool anySuppressed = false;
        for (int materialIndex = 0; materialIndex < materialCount; materialIndex++)
        {
            bool originallyEnabled = materialIndex < target.subdivisionOriginalMaterialsEnabled.Length && target.subdivisionOriginalMaterialsEnabled[materialIndex];
            bool shouldSuppress = materialIndex < drawnMaterialSlots.Length && drawnMaterialSlots[materialIndex] && originallyEnabled && IsSkinMaterial(target, materialIndex);
            if (shouldSuppress)
            {
                if (materialIndex < skin.materialsEnabled.Length)
                    skin.materialsEnabled[materialIndex] = false;
                target.subdivisionSuppressedMaterialSlots[materialIndex] = true;
                anySuppressed = true;
            }
            else if (materialIndex < target.subdivisionSuppressedMaterialSlots.Length && target.subdivisionSuppressedMaterialSlots[materialIndex])
            {
                if (materialIndex < skin.materialsEnabled.Length)
                    skin.materialsEnabled[materialIndex] = originallyEnabled;
                target.subdivisionSuppressedMaterialSlots[materialIndex] = false;
            }
        }

        target.subdivisionMaterialsSuppressed = anySuppressed;
        if (!anySuppressed)
        {
            target.subdivisionOriginalMaterialsEnabled = null;
            target.subdivisionSuppressedMaterialSlots = null;
            target.subdivisionSuppressedSkin = null;
        }
    }

    void RestoreSubdivisionOriginalDazMaterialDraw(PersonSkinTarget target)
    {
        if (target == null)
            return;

        DAZSkinV2 suppressedSkin = target.subdivisionSuppressedSkin != null ? target.subdivisionSuppressedSkin : target.skin;
        if (suppressedSkin != null && suppressedSkin.materialsEnabled != null && target.subdivisionOriginalMaterialsEnabled != null && target.subdivisionSuppressedMaterialSlots != null)
        {
            int materialCount = Mathf.Min(suppressedSkin.materialsEnabled.Length, target.subdivisionOriginalMaterialsEnabled.Length);
            materialCount = Mathf.Min(materialCount, target.subdivisionSuppressedMaterialSlots.Length);
            for (int materialIndex = 0; materialIndex < materialCount; materialIndex++)
            {
                if (target.subdivisionSuppressedMaterialSlots[materialIndex])
                    suppressedSkin.materialsEnabled[materialIndex] = target.subdivisionOriginalMaterialsEnabled[materialIndex];
            }
        }

        target.subdivisionOriginalMaterialsEnabled = null;
        target.subdivisionSuppressedMaterialSlots = null;
        target.subdivisionMaterialsSuppressed = false;
        target.subdivisionSuppressedSkin = null;
    }

    bool DrawSubdivisionSkinMeshes(PersonSkinTarget target)
    {
        if (target == null)
            return false;
        if (!target.selected || !target.shadersApplied || target.skin == null || target.skin.GPUmaterials == null)
        {
            RestoreSubdivisionSkinMaterialVisibility(target);
            return false;
        }
        if (target.atom != null && !target.atom.on)
        {
            RestoreSubdivisionSkinMaterialVisibility(target);
            return false;
        }

        DAZSkinV2 targetSkin = target.skin;
        ComputeBuffer vertexBuffer = ResolvePreferredSkinVertexBuffer(targetSkin);
        int vertexCount = ResolveSkinVertexCount(targetSkin, vertexBuffer);
        if (vertexBuffer == null || vertexCount <= 0)
        {
            RestoreSubdivisionSkinMaterialVisibility(target);
            return false;
        }

        SkinSubdivisionTriangleCache rootCache = GetSkinSubdivisionCache(targetSkin);
        bool hasUVBuffer;
        ComputeBuffer uvBuffer = EnsureSkinSubdivisionUVBuffer(targetSkin, vertexCount, rootCache, out hasUVBuffer);
        ComputeBuffer normalBuffer = ResolvePreferredSkinNormalBuffer(targetSkin);
        ComputeBuffer tangentBuffer = ResolvePreferredSkinTangentBuffer(targetSkin);
        if (normalBuffer != null && normalBuffer.count < vertexCount)
        {
            normalBuffer = null;
        }
        if (tangentBuffer != null && tangentBuffer.count < vertexCount)
        {
            tangentBuffer = null;
        }

        string topologyLabel;
        int topologyIndexCount;
        int[] topologyTriangles = ResolveSkinTriangleSource(targetSkin, vertexCount, rootCache, false, out topologyLabel, out topologyIndexCount);
        if (topologyTriangles == null || topologyIndexCount <= 0)
        {
            RestoreSubdivisionSkinMaterialVisibility(target);
            return false;
        }

        if (!PrepareSkinSubdivisionMergedInput(rootCache, targetSkin, vertexBuffer, vertexCount, normalBuffer, tangentBuffer))
        {
            RestoreSubdivisionSkinMaterialVisibility(target);
            return false;
        }

        bool drewAny = false;
        bool[] drawnMaterialSlots = PrepareSubdivisionDrawnMaterialSlots(target, targetSkin.GPUmaterials.Length);
        for (int materialIndex = 0; materialIndex < targetSkin.GPUmaterials.Length; materialIndex++)
        {
            if (!IsSkinMaterial(target, materialIndex))
                continue;

            Material mat = targetSkin.GPUmaterials[materialIndex];
            if (mat == null)
                continue;

            mat.SetFloat(SkinSSSHideOriginalSurfaceID, 0.0f);
            mat.SetFloat(SkinUseSubdividedMeshInputID, 0.0f);

            string triangleLabel;
            int triangleIndexCount;
            SkinSubdivisionTriangleCache slotCache = GetSkinSubdivisionMaterialSlotCache(targetSkin, materialIndex);
            ComputeBuffer triangleIndexBuffer = EnsureSkinMaterialSlotTriangleIndexBuffer(targetSkin, vertexCount, materialIndex, slotCache, false, out triangleLabel, out triangleIndexCount);
            if (slotCache == null || triangleIndexBuffer == null || triangleIndexCount <= 0)
                continue;

            int subdividedVertexCount = PrepareSkinSubdivisionBuffer(slotCache, rootCache, triangleIndexBuffer, triangleIndexCount, vertexCount, topologyTriangles, topologyIndexCount, uvBuffer, normalBuffer, tangentBuffer);
            if (subdividedVertexCount <= 0 || slotCache.subdividedVertexBuffer == null)
                continue;

            Mesh drawMesh = EnsureSkinSubdivisionDrawMesh(slotCache, subdividedVertexCount);
            if (drawMesh == null)
                continue;

            MaterialPropertyBlock properties = GetSkinSubdivisionDrawProperties(slotCache);
            ConfigureSkinSubdivisionDrawProperties(properties, slotCache, uvBuffer != null && hasUVBuffer && slotCache.subdividedUVBuffer != null, normalBuffer != null && slotCache.subdividedNormalBuffer != null, tangentBuffer != null && slotCache.subdividedTangentBuffer != null);

            Matrix4x4 skinDrawMatrix = Matrix4x4.identity;
            skinDrawMatrix.m03 += targetSkin.drawOffset.x;
            skinDrawMatrix.m13 += targetSkin.drawOffset.y;
            skinDrawMatrix.m23 += targetSkin.drawOffset.z;

            bool castShadows = true;
            if (targetSkin.materialsShadowCastEnabled != null && materialIndex < targetSkin.materialsShadowCastEnabled.Length)
                castShadows = targetSkin.materialsShadowCastEnabled[materialIndex];
            bool receiveShadows = targetSkin.dazMesh == null || targetSkin.dazMesh.receiveShadows;
            int layer = targetSkin.gameObject != null ? targetSkin.gameObject.layer : 0;

            mat.SetFloat(SkinSSSHideOriginalSurfaceID, 1.0f);
            Graphics.DrawMesh(drawMesh, skinDrawMatrix, mat, layer, null, 0, properties, castShadows, receiveShadows);
            drewAny = true;
            if (drawnMaterialSlots != null && materialIndex < drawnMaterialSlots.Length)
                drawnMaterialSlots[materialIndex] = true;
        }

        UpdateSubdivisionOriginalDazMaterialDrawSuppression(target, targetSkin, drawnMaterialSlots, targetSkin.GPUmaterials.Length, drewAny);
        return drewAny;
    }

    void RestoreSubdivisionSkinMaterialVisibility(PersonSkinTarget target)
    {
        RestoreSubdivisionOriginalDazMaterialDraw(target);

        if (target == null || target.skin == null || target.skin.GPUmaterials == null)
            return;

        ComputeBuffer vertexBuffer = ResolvePreferredSkinVertexBuffer(target.skin);

        for (int materialIndex = 0; materialIndex < target.skin.GPUmaterials.Length; materialIndex++)
        {
            if (!IsSkinMaterial(target, materialIndex))
                continue;

            Material mat = target.skin.GPUmaterials[materialIndex];
            if (mat == null)
                continue;

            mat.SetFloat(SkinSSSHideOriginalSurfaceID, 0.0f);
            mat.SetFloat(SkinUseSubdividedMeshInputID, 0.0f);
            mat.SetFloat(SkinHasSubdividedUVBufferID, 0.0f);
            mat.SetFloat(SkinHasSubdividedNormalBufferID, 0.0f);
            mat.SetFloat(SkinHasSubdividedTangentBufferID, 0.0f);
            if (vertexBuffer != null)
                mat.SetBuffer(DazVertsBufferID, vertexBuffer);
        }
    }

    Mesh EnsureSkinSubdivisionDrawMesh(SkinSubdivisionTriangleCache cache, int vertexCount)
    {
        if (cache == null || vertexCount <= 0)
            return null;

        if (cache.subdividedDrawMesh != null && cache.subdividedDrawMeshVertexCount == vertexCount)
            return cache.subdividedDrawMesh;

        cache.ReleaseDrawMesh();

        Mesh drawMesh = new Mesh();
        drawMesh.name = "SkinSSS Subdivided Draw Mesh";
        drawMesh.MarkDynamic();
        if (vertexCount > 65535)
            drawMesh.indexFormat = IndexFormat.UInt32;

        Vector3[] vertices = new Vector3[vertexCount];
        int[] indices = new int[vertexCount];
        for (int i = 0; i < vertexCount; i++)
            indices[i] = i;

        drawMesh.vertices = vertices;
        drawMesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
        drawMesh.bounds = new Bounds(Vector3.zero, new Vector3(100f, 100f, 100f));
        drawMesh.UploadMeshData(false);

        cache.subdividedDrawMesh = drawMesh;
        cache.subdividedDrawMeshVertexCount = vertexCount;
        return drawMesh;
    }

    MaterialPropertyBlock GetSkinSubdivisionDrawProperties(SkinSubdivisionTriangleCache cache)
    {
        if (cache.subdividedDrawProperties == null)
            cache.subdividedDrawProperties = new MaterialPropertyBlock();

        return cache.subdividedDrawProperties;
    }

    void ConfigureSkinSubdivisionDrawProperties(MaterialPropertyBlock properties, SkinSubdivisionTriangleCache cache, bool hasUVBuffer, bool hasNormalBuffer, bool hasTangentBuffer)
    {
        properties.Clear();
        properties.SetFloat(SkinSSSHideOriginalSurfaceID, 0.0f);
        properties.SetFloat(SkinUseSubdividedMeshInputID, 1.0f);
        properties.SetFloat(SkinHasSubdividedUVBufferID, hasUVBuffer ? 1.0f : 0.0f);
        properties.SetFloat(SkinHasSubdividedNormalBufferID, hasNormalBuffer ? 1.0f : 0.0f);
        properties.SetFloat(SkinHasSubdividedTangentBufferID, hasTangentBuffer ? 1.0f : 0.0f);
        properties.SetFloat(TessID, 1.0f);
        properties.SetFloat(TessPhongID, 0.0f);
        properties.SetBuffer(SkinSubdividedVertexBufferID, cache.subdividedVertexBuffer);
        if (hasUVBuffer)
            properties.SetBuffer(SkinSubdividedUVBufferID, cache.subdividedUVBuffer);
        if (hasNormalBuffer)
            properties.SetBuffer(SkinSubdividedNormalBufferID, cache.subdividedNormalBuffer);
        if (hasTangentBuffer)
            properties.SetBuffer(SkinSubdividedTangentBufferID, cache.subdividedTangentBuffer);
    }

    void RestoreSubdivisionSkinBufferOverrideBuffers()
    {
        if (personTargets == null)
        {
            subdivisionSkinBufferOverrideWasActive = false;
            return;
        }

        for (int targetIndex = 0; targetIndex < personTargets.Count; targetIndex++)
        {
            PersonSkinTarget target = personTargets[targetIndex];
            RestoreSubdivisionOriginalDazMaterialDraw(target);
            if (target == null || target.skin == null || target.skin.GPUmaterials == null)
                continue;

            ComputeBuffer vertexBuffer = ResolvePreferredSkinVertexBuffer(target.skin);

            for (int materialIndex = 0; materialIndex < target.skin.GPUmaterials.Length; materialIndex++)
            {
                if (!IsSkinMaterial(target, materialIndex))
                    continue;

                Material mat = target.skin.GPUmaterials[materialIndex];
                if (mat != null)
                {
                    mat.SetFloat(SkinSSSHideOriginalSurfaceID, 0.0f);
                    mat.SetFloat(SkinUseSubdividedMeshInputID, 0.0f);
                    mat.SetFloat(SkinHasSubdividedUVBufferID, 0.0f);
                    mat.SetFloat(SkinHasSubdividedNormalBufferID, 0.0f);
                    mat.SetFloat(SkinHasSubdividedTangentBufferID, 0.0f);
                    if (vertexBuffer != null)
                        mat.SetBuffer(DazVertsBufferID, vertexBuffer);
                }
            }
        }

        subdivisionSkinBufferOverrideWasActive = false;
    }

    bool ValidateSkinTriangleSource(int[] triangles, int vertexCount, out int indexCount, out int maxIndex)
    {
        indexCount = 0;
        maxIndex = -1;

        if (triangles == null || vertexCount <= 0)
            return false;

        indexCount = triangles.Length - (triangles.Length % 3);
        if (indexCount <= 0)
            return false;

        for (int triangleIndexOffset = 0; triangleIndexOffset < indexCount; triangleIndexOffset++)
        {
            int triangleIndex = triangles[triangleIndexOffset];
            if (triangleIndex < 0)
                return false;
            if (triangleIndex > maxIndex)
                maxIndex = triangleIndex;
        }

        return maxIndex < vertexCount;
    }

    int ComputeSkinMaterialSlotSignature(DAZSkinV2 skin, Mesh mesh, int materialSlot)
    {
        unchecked
        {
            int signature = 17;
            signature = signature * 31 + (mesh != null ? mesh.GetInstanceID() : 0);
            signature = signature * 31 + (mesh != null ? mesh.subMeshCount : 0);
            signature = signature * 31 + materialSlot;
            signature = signature * 31 + (IsSkinSubdivisionMaterialSlotDrawn(skin, materialSlot) ? 1 : 0);
            if (skin != null && skin.materialsEnabled != null && materialSlot >= 0 && materialSlot < skin.materialsEnabled.Length)
                signature = signature * 31 + (IsSkinSubdivisionMaterialSlotEnabledForSubdivision(skin, materialSlot) ? 1 : 0);
            if (skin != null && skin.GPUmaterials != null && materialSlot >= 0 && materialSlot < skin.GPUmaterials.Length && skin.GPUmaterials[materialSlot] != null)
                signature = signature * 31 + skin.GPUmaterials[materialSlot].GetInstanceID();
            return signature;
        }
    }

    int[] ResolveSkinMaterialSlotTriangles(DAZSkinV2 skin, int vertexCount, int materialSlot, SkinSubdivisionTriangleCache cache, bool buildLabel, out string label, out int indexCount)
    {
        label = buildLabel ? "none" : null;
        indexCount = 0;

        if (skin == null || skin.dazMesh == null || skin.dazMesh.morphedUVMappedMesh == null || vertexCount <= 0 || cache == null || materialSlot < 0)
            return null;

        Mesh sourceMesh = skin.dazMesh.morphedUVMappedMesh;
        if (materialSlot >= sourceMesh.subMeshCount || !IsSkinSubdivisionMaterialSlotDrawn(skin, materialSlot))
            return null;

        int signature = ComputeSkinMaterialSlotSignature(skin, sourceMesh, materialSlot);
        if (cache.filteredIndices != null
            && cache.filteredMesh == sourceMesh
            && cache.filteredSignature == signature
            && cache.filteredVertexLimit == vertexCount)
        {
            indexCount = cache.filteredIndices.Length - (cache.filteredIndices.Length % 3);
            if (buildLabel)
                label = "material slot " + materialSlot + " " + GetSkinSubdivisionMaterialName(skin, materialSlot);
            return cache.filteredIndices;
        }

        int[] triangles = sourceMesh.GetTriangles(materialSlot);
        int maxIndex;
        if (!ValidateSkinTriangleSource(triangles, vertexCount, out indexCount, out maxIndex))
            return null;

        cache.filteredIndices = triangles;
        cache.filteredMesh = sourceMesh;
        cache.filteredSignature = signature;
        cache.filteredVertexLimit = vertexCount;
        if (buildLabel)
            label = "material slot " + materialSlot + " " + GetSkinSubdivisionMaterialName(skin, materialSlot);
        return triangles;
    }

    ComputeBuffer EnsureSkinMaterialSlotTriangleIndexBuffer(DAZSkinV2 skin, int vertexCount, int materialSlot, SkinSubdivisionTriangleCache cache, bool buildLabel, out string triangleLabel, out int indexCount)
    {
        triangleLabel = buildLabel ? "none" : null;
        indexCount = 0;

        int[] triangles = ResolveSkinMaterialSlotTriangles(skin, vertexCount, materialSlot, cache, buildLabel, out triangleLabel, out indexCount);
        if (cache == null || triangles == null || indexCount <= 0)
            return null;

        bool needsRebuild = cache.indexBuffer == null
            || cache.sourceArray != triangles
            || cache.indexCount != indexCount
            || cache.vertexLimit != vertexCount;

        if (!needsRebuild)
            return cache.indexBuffer;

        if (cache.indexBuffer != null)
        {
            cache.indexBuffer.Release();
            cache.indexBuffer = null;
        }

        cache.ReleaseSubdivisionBuffers();
        cache.indexBuffer = new ComputeBuffer(indexCount, sizeof(int));
        if (triangles.Length == indexCount)
            cache.indexBuffer.SetData(triangles);
        else
            cache.indexBuffer.SetData(triangles, 0, 0, indexCount);

        cache.sourceArray = triangles;
        cache.indexCount = indexCount;
        cache.vertexLimit = vertexCount;
        return cache.indexBuffer;
    }

    int[] ResolveSkinTriangleSource(DAZSkinV2 skin, int vertexCount, SkinSubdivisionTriangleCache cache, bool buildLabel, out string label, out int indexCount)
    {
        label = buildLabel ? "none" : null;
        indexCount = 0;

        if (skin == null || skin.dazMesh == null)
            return null;

        int[] filteredTriangles = ResolveEnabledSubmeshTriangles(skin, vertexCount, cache, buildLabel, out label, out indexCount);
        if (filteredTriangles != null && indexCount > 0)
            return filteredTriangles;

        int maxIndex;
        int[] triangles = skin.dazMesh.baseTriangles;
        if (ValidateSkinTriangleSource(triangles, vertexCount, out indexCount, out maxIndex))
        {
            if (buildLabel)
                label = "baseTriangles";
            return triangles;
        }

        triangles = skin.dazMesh.UVTriangles;
        if (ValidateSkinTriangleSource(triangles, vertexCount, out indexCount, out maxIndex))
        {
            if (buildLabel)
                label = "UVTriangles";
            return triangles;
        }

        indexCount = 0;
        return null;
    }

    bool IsSkinSubdivisionMaterialSlotDrawn(DAZSkinV2 skin, int materialIndex)
    {
        if (skin == null || materialIndex < 0)
            return false;

        if (!IsSkinSubdivisionMaterialSlotEnabledForSubdivision(skin, materialIndex))
            return false;

        if (skin.GPUuseSimpleMaterial && skin.GPUsimpleMaterial != null)
            return true;

        if (skin.GPUmaterials != null && materialIndex < skin.GPUmaterials.Length)
            return skin.GPUmaterials[materialIndex] != null;

        if (skin.dazMesh != null && skin.dazMesh.materials != null && materialIndex < skin.dazMesh.materials.Length)
            return skin.dazMesh.materials[materialIndex] != null;

        return true;
    }

    bool IsSkinSubdivisionMaterialSlotEnabledForSubdivision(DAZSkinV2 skin, int materialIndex)
    {
        if (skin == null || materialIndex < 0)
            return false;

        if (skin.materialsEnabled == null || materialIndex >= skin.materialsEnabled.Length)
            return true;

        if (skin.materialsEnabled[materialIndex])
            return true;

        PersonSkinTarget target = GetSubdivisionTargetForSkin(skin);
        return IsSubdivisionOriginalDazMaterialSuppressed(target, materialIndex);
    }

    int ComputeSkinMaterialSignature(DAZSkinV2 skin, Mesh mesh)
    {
        unchecked
        {
            int signature = 17;
            int subMeshCount = mesh != null ? mesh.subMeshCount : 0;
            signature = signature * 31 + subMeshCount;

            for (int subMeshIndex = 0; subMeshIndex < subMeshCount; subMeshIndex++)
            {
                signature = signature * 31 + (IsSkinSubdivisionMaterialSlotDrawn(skin, subMeshIndex) ? 1 : 0);
                if (skin != null && skin.GPUmaterials != null && subMeshIndex < skin.GPUmaterials.Length && skin.GPUmaterials[subMeshIndex] != null)
                    signature = signature * 31 + skin.GPUmaterials[subMeshIndex].GetInstanceID();
            }

            return signature;
        }
    }

    int[] ResolveSkinTriangleSource(DAZSkinV2 skin, int vertexCount, SkinSubdivisionTriangleCache cache, out string label, out int indexCount)
    {
        return ResolveSkinTriangleSource(skin, vertexCount, cache, true, out label, out indexCount);
    }

    int[] ResolveEnabledSubmeshTriangles(DAZSkinV2 skin, int vertexCount, SkinSubdivisionTriangleCache cache, bool buildLabel, out string label, out int indexCount)
    {
        label = buildLabel ? "enabled SkinSSS submeshes" : null;
        indexCount = 0;

        if (skin == null || skin.dazMesh == null || skin.dazMesh.morphedUVMappedMesh == null || vertexCount <= 0 || cache == null)
            return null;

        Mesh sourceMesh = skin.dazMesh.morphedUVMappedMesh;
        int signature = ComputeSkinMaterialSignature(skin, sourceMesh);
        if (cache.filteredIndices != null
            && cache.filteredMesh == sourceMesh
            && cache.filteredSignature == signature
            && cache.filteredVertexLimit == vertexCount)
        {
            indexCount = cache.filteredIndices.Length;
            return cache.filteredIndices;
        }

        int totalIndexCount = 0;
        for (int subMeshIndex = 0; subMeshIndex < sourceMesh.subMeshCount; subMeshIndex++)
        {
            if (!IsSkinSubdivisionMaterialSlotDrawn(skin, subMeshIndex))
                continue;

            int[] submeshTriangles = sourceMesh.GetTriangles(subMeshIndex);
            int submeshIndexCount;
            int maxIndex;
            if (ValidateSkinTriangleSource(submeshTriangles, vertexCount, out submeshIndexCount, out maxIndex))
                totalIndexCount += submeshIndexCount;
        }

        if (totalIndexCount <= 0)
            return null;

        int[] filtered = new int[totalIndexCount];
        int writeIndex = 0;
        for (int subMeshIndex = 0; subMeshIndex < sourceMesh.subMeshCount; subMeshIndex++)
        {
            if (!IsSkinSubdivisionMaterialSlotDrawn(skin, subMeshIndex))
                continue;

            int[] submeshTriangles = sourceMesh.GetTriangles(subMeshIndex);
            int submeshIndexCount;
            int maxIndex;
            if (!ValidateSkinTriangleSource(submeshTriangles, vertexCount, out submeshIndexCount, out maxIndex))
                continue;

            Array.Copy(submeshTriangles, 0, filtered, writeIndex, submeshIndexCount);
            writeIndex += submeshIndexCount;
        }

        cache.filteredIndices = filtered;
        cache.filteredMesh = sourceMesh;
        cache.filteredSignature = signature;
        cache.filteredVertexLimit = vertexCount;
        indexCount = filtered.Length;
        return filtered;
    }

    ComputeBuffer EnsureSkinTriangleIndexBuffer(DAZSkinV2 skin, int vertexCount, out string triangleLabel, out int indexCount)
    {
        SkinSubdivisionTriangleCache cache = GetSkinSubdivisionCache(skin);
        int[] triangles = ResolveSkinTriangleSource(skin, vertexCount, cache, out triangleLabel, out indexCount);
        if (cache == null || triangles == null || indexCount <= 0)
            return null;

        bool needsRebuild = cache.indexBuffer == null
            || cache.sourceArray != triangles
            || cache.indexCount != indexCount
            || cache.vertexLimit != vertexCount;

        if (!needsRebuild)
            return cache.indexBuffer;

        if (cache.indexBuffer != null)
        {
            cache.indexBuffer.Release();
            cache.indexBuffer = null;
        }

        cache.ReleaseSubdivisionBuffers();
        cache.indexBuffer = new ComputeBuffer(indexCount, sizeof(int));
        if (triangles.Length == indexCount)
            cache.indexBuffer.SetData(triangles);
        else
            cache.indexBuffer.SetData(triangles, 0, 0, indexCount);

        cache.sourceArray = triangles;
        cache.indexCount = indexCount;
        cache.vertexLimit = vertexCount;
        return cache.indexBuffer;
    }

    bool EnsureSkinSubdivisionTopologyBuffers(SkinSubdivisionTriangleCache cache, int vertexCount, int[] topologyTriangles, int topologyIndexCount)
    {
        if (cache == null || topologyTriangles == null || cache.vertexMergeIndices == null || vertexCount <= 0 || topologyIndexCount <= 0)
            return false;

        if (cache.subdivisionTopologySourceArray == topologyTriangles
            && cache.subdivisionTopologyIndexCount == topologyIndexCount
            && cache.subdivisionTopologyVertexLimit == vertexCount
            && cache.topologyIndexBuffer != null
            && cache.faceAdjacencyBuffer != null
            && cache.vertexFaceOffsetBuffer != null
            && cache.vertexFaceCountBuffer != null
            && cache.vertexFaceIndexBuffer != null
            && cache.vertexNeighborOffsetBuffer != null
            && cache.vertexNeighborCountBuffer != null
            && cache.vertexNeighborIndexBuffer != null
            && cache.vertexBoundaryNeighborOffsetBuffer != null
            && cache.vertexBoundaryNeighborCountBuffer != null
            && cache.vertexBoundaryNeighborIndexBuffer != null)
            return true;

        ReleaseSkinSubdivisionTopologyBuffers(cache);

        int triangleCount = topologyIndexCount / 3;
        int[] faceAdjacency = new int[triangleCount * 3];
        for (int adjacencyIndex = 0; adjacencyIndex < faceAdjacency.Length; adjacencyIndex++)
            faceAdjacency[adjacencyIndex] = -1;

        List<int>[] vertexFaces = new List<int>[vertexCount];
        List<int>[] vertexNeighbors = new List<int>[vertexCount];
        List<int>[] vertexBoundaryNeighbors = new List<int>[vertexCount];
        Dictionary<long, int> edgeMap = new Dictionary<long, int>(triangleCount * 3);
        int[] mergeIndices = cache.vertexMergeIndices;

        for (int faceIndex = 0; faceIndex < triangleCount; faceIndex++)
        {
            int sourceIndex = faceIndex * 3;
            int vertexIndex0 = topologyTriangles[sourceIndex];
            int vertexIndex1 = topologyTriangles[sourceIndex + 1];
            int vertexIndex2 = topologyTriangles[sourceIndex + 2];
            int canonicalIndex0 = GetSkinSubdivisionCanonicalVertex(mergeIndices, vertexIndex0);
            int canonicalIndex1 = GetSkinSubdivisionCanonicalVertex(mergeIndices, vertexIndex1);
            int canonicalIndex2 = GetSkinSubdivisionCanonicalVertex(mergeIndices, vertexIndex2);

            AddUniqueSubdivisionValue(vertexFaces, canonicalIndex0, faceIndex);
            AddUniqueSubdivisionValue(vertexFaces, canonicalIndex1, faceIndex);
            AddUniqueSubdivisionValue(vertexFaces, canonicalIndex2, faceIndex);

            AddUniqueSubdivisionNeighbor(vertexNeighbors, canonicalIndex0, canonicalIndex1);
            AddUniqueSubdivisionNeighbor(vertexNeighbors, canonicalIndex1, canonicalIndex0);
            AddUniqueSubdivisionNeighbor(vertexNeighbors, canonicalIndex1, canonicalIndex2);
            AddUniqueSubdivisionNeighbor(vertexNeighbors, canonicalIndex2, canonicalIndex1);
            AddUniqueSubdivisionNeighbor(vertexNeighbors, canonicalIndex2, canonicalIndex0);
            AddUniqueSubdivisionNeighbor(vertexNeighbors, canonicalIndex0, canonicalIndex2);

            RegisterSubdivisionEdge(edgeMap, faceAdjacency, faceIndex, 0, canonicalIndex0, canonicalIndex1);
            RegisterSubdivisionEdge(edgeMap, faceAdjacency, faceIndex, 1, canonicalIndex1, canonicalIndex2);
            RegisterSubdivisionEdge(edgeMap, faceAdjacency, faceIndex, 2, canonicalIndex2, canonicalIndex0);
        }

        for (int faceIndex = 0; faceIndex < triangleCount; faceIndex++)
        {
            int sourceIndex = faceIndex * 3;
            int canonicalIndex0 = GetSkinSubdivisionCanonicalVertex(mergeIndices, topologyTriangles[sourceIndex]);
            int canonicalIndex1 = GetSkinSubdivisionCanonicalVertex(mergeIndices, topologyTriangles[sourceIndex + 1]);
            int canonicalIndex2 = GetSkinSubdivisionCanonicalVertex(mergeIndices, topologyTriangles[sourceIndex + 2]);
            RegisterSubdivisionBoundaryEdge(vertexBoundaryNeighbors, canonicalIndex0, canonicalIndex1, faceAdjacency[faceIndex * 3]);
            RegisterSubdivisionBoundaryEdge(vertexBoundaryNeighbors, canonicalIndex1, canonicalIndex2, faceAdjacency[faceIndex * 3 + 1]);
            RegisterSubdivisionBoundaryEdge(vertexBoundaryNeighbors, canonicalIndex2, canonicalIndex0, faceAdjacency[faceIndex * 3 + 2]);
        }

        int[] vertexFaceOffsets;
        int[] vertexFaceCounts;
        int[] vertexFaceIndices;
        FlattenSubdivisionLists(vertexFaces, vertexCount, out vertexFaceOffsets, out vertexFaceCounts, out vertexFaceIndices);

        int[] vertexNeighborOffsets;
        int[] vertexNeighborCounts;
        int[] vertexNeighborIndices;
        FlattenSubdivisionLists(vertexNeighbors, vertexCount, out vertexNeighborOffsets, out vertexNeighborCounts, out vertexNeighborIndices);

        int[] vertexBoundaryNeighborOffsets;
        int[] vertexBoundaryNeighborCounts;
        int[] vertexBoundaryNeighborIndices;
        FlattenSubdivisionLists(vertexBoundaryNeighbors, vertexCount, out vertexBoundaryNeighborOffsets, out vertexBoundaryNeighborCounts, out vertexBoundaryNeighborIndices);

        cache.topologyIndexBuffer = CreateSubdivisionIntBuffer(topologyTriangles);
        cache.faceAdjacencyBuffer = CreateSubdivisionIntBuffer(faceAdjacency);
        cache.vertexFaceOffsetBuffer = CreateSubdivisionIntBuffer(vertexFaceOffsets);
        cache.vertexFaceCountBuffer = CreateSubdivisionIntBuffer(vertexFaceCounts);
        cache.vertexFaceIndexBuffer = CreateSubdivisionIntBuffer(vertexFaceIndices);
        cache.vertexNeighborOffsetBuffer = CreateSubdivisionIntBuffer(vertexNeighborOffsets);
        cache.vertexNeighborCountBuffer = CreateSubdivisionIntBuffer(vertexNeighborCounts);
        cache.vertexNeighborIndexBuffer = CreateSubdivisionIntBuffer(vertexNeighborIndices);
        cache.vertexBoundaryNeighborOffsetBuffer = CreateSubdivisionIntBuffer(vertexBoundaryNeighborOffsets);
        cache.vertexBoundaryNeighborCountBuffer = CreateSubdivisionIntBuffer(vertexBoundaryNeighborCounts);
        cache.vertexBoundaryNeighborIndexBuffer = CreateSubdivisionIntBuffer(vertexBoundaryNeighborIndices);

        cache.subdivisionTopologySourceArray = topologyTriangles;
        cache.subdivisionTopologyIndexCount = topologyIndexCount;
        cache.subdivisionTopologyVertexLimit = vertexCount;
        return true;
    }

    void RegisterSubdivisionBoundaryEdge(List<int>[] boundaryNeighbors, int vertexIndexA, int vertexIndexB, int adjacentFace)
    {
        if (adjacentFace >= 0)
            return;

        AddUniqueSubdivisionNeighbor(boundaryNeighbors, vertexIndexA, vertexIndexB);
        AddUniqueSubdivisionNeighbor(boundaryNeighbors, vertexIndexB, vertexIndexA);
    }

    bool EnsureSkinSubdivisionTriangleTopologyMap(SkinSubdivisionTriangleCache cache, int triangleIndexCount, int[] topologyTriangles, int topologyIndexCount)
    {
        int[] triangles = cache != null ? cache.sourceArray : null;
        if (cache == null || triangles == null || triangleIndexCount <= 0 || topologyTriangles == null || topologyIndexCount <= 0)
            return false;

        if (cache.triangleTopologyFaceBuffer != null
            && cache.triangleTopologyMapSourceArray == triangles
            && cache.triangleTopologyMapTopologyArray == topologyTriangles
            && cache.triangleTopologyMapIndexCount == triangleIndexCount
            && cache.triangleTopologyMapTopologyIndexCount == topologyIndexCount)
            return true;

        if (cache.triangleTopologyFaceBuffer != null)
        {
            cache.triangleTopologyFaceBuffer.Release();
            cache.triangleTopologyFaceBuffer = null;
        }

        int topologyTriangleCount = topologyIndexCount / 3;
        Dictionary<SkinSubdivisionTriangleKey, int> topologyFaceMap = new Dictionary<SkinSubdivisionTriangleKey, int>(topologyTriangleCount);
        for (int topologyFaceIndex = 0; topologyFaceIndex < topologyTriangleCount; topologyFaceIndex++)
        {
            int topologySourceIndex = topologyFaceIndex * 3;
            SkinSubdivisionTriangleKey key = new SkinSubdivisionTriangleKey(topologyTriangles[topologySourceIndex], topologyTriangles[topologySourceIndex + 1], topologyTriangles[topologySourceIndex + 2]);
            if (!topologyFaceMap.ContainsKey(key))
                topologyFaceMap.Add(key, topologyFaceIndex);
        }

        int sourceTriangleCount = triangleIndexCount / 3;
        int[] topologyFaceIndices = new int[sourceTriangleCount];
        for (int sourceFaceIndex = 0; sourceFaceIndex < sourceTriangleCount; sourceFaceIndex++)
        {
            int sourceIndex = sourceFaceIndex * 3;
            SkinSubdivisionTriangleKey key = new SkinSubdivisionTriangleKey(triangles[sourceIndex], triangles[sourceIndex + 1], triangles[sourceIndex + 2]);
            int topologyFaceIndex;
            if (!topologyFaceMap.TryGetValue(key, out topologyFaceIndex))
                return false;

            topologyFaceIndices[sourceFaceIndex] = topologyFaceIndex;
        }

        cache.triangleTopologyFaceBuffer = CreateSubdivisionIntBuffer(topologyFaceIndices);
        cache.triangleTopologyMapSourceArray = triangles;
        cache.triangleTopologyMapTopologyArray = topologyTriangles;
        cache.triangleTopologyMapIndexCount = triangleIndexCount;
        cache.triangleTopologyMapTopologyIndexCount = topologyIndexCount;
        return true;
    }

    void ReleaseSkinSubdivisionTopologyBuffers(SkinSubdivisionTriangleCache cache)
    {
        if (cache == null)
            return;

        if (cache.topologyIndexBuffer != null)
        {
            cache.topologyIndexBuffer.Release();
            cache.topologyIndexBuffer = null;
        }
        if (cache.faceAdjacencyBuffer != null)
        {
            cache.faceAdjacencyBuffer.Release();
            cache.faceAdjacencyBuffer = null;
        }
        if (cache.vertexFaceOffsetBuffer != null)
        {
            cache.vertexFaceOffsetBuffer.Release();
            cache.vertexFaceOffsetBuffer = null;
        }
        if (cache.vertexFaceCountBuffer != null)
        {
            cache.vertexFaceCountBuffer.Release();
            cache.vertexFaceCountBuffer = null;
        }
        if (cache.vertexFaceIndexBuffer != null)
        {
            cache.vertexFaceIndexBuffer.Release();
            cache.vertexFaceIndexBuffer = null;
        }
        if (cache.vertexNeighborOffsetBuffer != null)
        {
            cache.vertexNeighborOffsetBuffer.Release();
            cache.vertexNeighborOffsetBuffer = null;
        }
        if (cache.vertexNeighborCountBuffer != null)
        {
            cache.vertexNeighborCountBuffer.Release();
            cache.vertexNeighborCountBuffer = null;
        }
        if (cache.vertexNeighborIndexBuffer != null)
        {
            cache.vertexNeighborIndexBuffer.Release();
            cache.vertexNeighborIndexBuffer = null;
        }
        if (cache.vertexBoundaryNeighborOffsetBuffer != null)
        {
            cache.vertexBoundaryNeighborOffsetBuffer.Release();
            cache.vertexBoundaryNeighborOffsetBuffer = null;
        }
        if (cache.vertexBoundaryNeighborCountBuffer != null)
        {
            cache.vertexBoundaryNeighborCountBuffer.Release();
            cache.vertexBoundaryNeighborCountBuffer = null;
        }
        if (cache.vertexBoundaryNeighborIndexBuffer != null)
        {
            cache.vertexBoundaryNeighborIndexBuffer.Release();
            cache.vertexBoundaryNeighborIndexBuffer = null;
        }

        cache.subdivisionTopologySourceArray = null;
        cache.subdivisionTopologyIndexCount = 0;
        cache.subdivisionTopologyVertexLimit = 0;
    }

    int GetSkinSubdivisionCanonicalVertex(int[] mergeIndices, int vertexIndex)
    {
        if (mergeIndices == null || vertexIndex < 0 || vertexIndex >= mergeIndices.Length)
            return vertexIndex;

        return mergeIndices[vertexIndex];
    }

    void AddUniqueSubdivisionNeighbor(List<int>[] lists, int listIndex, int value)
    {
        if (listIndex == value)
            return;

        AddUniqueSubdivisionValue(lists, listIndex, value);
    }

    void RegisterSubdivisionEdge(Dictionary<long, int> edgeMap, int[] faceAdjacency, int faceIndex, int edgeSlot, int vertexIndexA, int vertexIndexB)
    {
        long key = MakeSubdivisionEdgeKey(vertexIndexA, vertexIndexB);
        int faceEdge = faceIndex * 3 + edgeSlot;
        int existingFaceEdge;
        if (!edgeMap.TryGetValue(key, out existingFaceEdge))
        {
            edgeMap.Add(key, faceEdge);
            return;
        }

        if (existingFaceEdge < 0)
            return;

        int existingFace = existingFaceEdge / 3;
        faceAdjacency[existingFaceEdge] = faceIndex;
        faceAdjacency[faceEdge] = existingFace;
        edgeMap[key] = -1;
    }

    long MakeSubdivisionEdgeKey(int vertexIndexA, int vertexIndexB)
    {
        long lowIndex = vertexIndexA < vertexIndexB ? vertexIndexA : vertexIndexB;
        long highIndex = vertexIndexA < vertexIndexB ? vertexIndexB : vertexIndexA;
        return (lowIndex << 32) | (highIndex & 0xffffffffL);
    }

    private struct SkinSubdivisionVertexKey : IEquatable<SkinSubdivisionVertexKey>
    {
        private const float QuantizeScale = 10000000.0f;
        private readonly int quantizedX;
        private readonly int quantizedY;
        private readonly int quantizedZ;

        public SkinSubdivisionVertexKey(Vector3 position)
        {
            quantizedX = Mathf.RoundToInt(position.x * QuantizeScale);
            quantizedY = Mathf.RoundToInt(position.y * QuantizeScale);
            quantizedZ = Mathf.RoundToInt(position.z * QuantizeScale);
        }

        public bool Equals(SkinSubdivisionVertexKey other)
        {
            return quantizedX == other.quantizedX
                && quantizedY == other.quantizedY
                && quantizedZ == other.quantizedZ;
        }

        public override bool Equals(object obj)
        {
            if (!(obj is SkinSubdivisionVertexKey))
                return false;

            return Equals((SkinSubdivisionVertexKey)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + quantizedX;
                hash = hash * 31 + quantizedY;
                hash = hash * 31 + quantizedZ;
                return hash;
            }
        }
    }

    private struct SkinSubdivisionTriangleKey : IEquatable<SkinSubdivisionTriangleKey>
    {
        private readonly int vertexIndex0;
        private readonly int vertexIndex1;
        private readonly int vertexIndex2;

        public SkinSubdivisionTriangleKey(int vertexIndex0, int vertexIndex1, int vertexIndex2)
        {
            this.vertexIndex0 = vertexIndex0;
            this.vertexIndex1 = vertexIndex1;
            this.vertexIndex2 = vertexIndex2;
        }

        public bool Equals(SkinSubdivisionTriangleKey other)
        {
            return vertexIndex0 == other.vertexIndex0
                && vertexIndex1 == other.vertexIndex1
                && vertexIndex2 == other.vertexIndex2;
        }

        public override bool Equals(object obj)
        {
            if (!(obj is SkinSubdivisionTriangleKey))
                return false;

            return Equals((SkinSubdivisionTriangleKey)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + vertexIndex0;
                hash = hash * 31 + vertexIndex1;
                hash = hash * 31 + vertexIndex2;
                return hash;
            }
        }
    }

    void AddUniqueSubdivisionValue(List<int>[] lists, int listIndex, int value)
    {
        if (listIndex < 0 || listIndex >= lists.Length)
            return;

        List<int> list = lists[listIndex];
        if (list == null)
        {
            list = new List<int>(8);
            lists[listIndex] = list;
        }

        for (int valueIndex = 0; valueIndex < list.Count; valueIndex++)
        {
            if (list[valueIndex] == value)
                return;
        }

        list.Add(value);
    }

    void FlattenSubdivisionLists(List<int>[] lists, int vertexCount, out int[] offsets, out int[] counts, out int[] indices)
    {
        offsets = new int[vertexCount];
        counts = new int[vertexCount];

        int totalCount = 0;
        for (int vertexIndex = 0; vertexIndex < vertexCount; vertexIndex++)
        {
            List<int> list = lists[vertexIndex];
            if (list != null)
                totalCount += list.Count;
        }

        indices = new int[Mathf.Max(1, totalCount)];
        int writeIndex = 0;
        for (int vertexIndex = 0; vertexIndex < vertexCount; vertexIndex++)
        {
            offsets[vertexIndex] = writeIndex;
            List<int> list = lists[vertexIndex];
            if (list == null)
                continue;

            counts[vertexIndex] = list.Count;
            for (int listValueIndex = 0; listValueIndex < list.Count; listValueIndex++)
                indices[writeIndex++] = list[listValueIndex];
        }
    }

    ComputeBuffer CreateSubdivisionIntBuffer(int[] values)
    {
        int count = values != null ? Mathf.Max(1, values.Length) : 1;
        ComputeBuffer buffer = new ComputeBuffer(count, sizeof(int));
        if (values != null && values.Length > 0)
            buffer.SetData(values);
        else
            buffer.SetData(new int[1]);
        return buffer;
    }
}