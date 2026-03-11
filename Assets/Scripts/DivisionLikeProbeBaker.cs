# DivisionLikeProbeBaker.cs

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[ExecuteAlways]
public partial class DivisionLikeProbeBaker : MonoBehaviour
{
    [Header("Bake Area")]
    [Tooltip("Volume collider that defines the bake area.")]
    public Collider areaCollider;

    [Header("Grid / Sectors")]
    [Min(0.5f)] public float probeSpacing = 3.0f;
    [Min(1.0f)] public float sectorSize = 64.0f;
    [Min(1.0f)] public float rayStartHeight = 80.0f;
    [Min(1.0f)] public float rayDistance = 200.0f;

    [Header("Ground Probes")]
    [Range(-1f, 1f)] public float minGroundUpDot = 0.35f;
    [Min(0.01f)] public float groundLift = 0.40f;
    [Min(0.01f)] public float minVerticalHitSpacing = 1.0f;

    [Header("Ground Support Filter")]
    public bool useFloorSupportCheck = true;
    [Min(0.01f)] public float floorSupportRadius = 0.60f;
    [Min(0.01f)] public float floorSupportRayStartHeight = 0.50f;
    [Min(0.01f)] public float floorSupportRayDistance = 1.50f;
    [Min(0.0f)] public float floorSupportMaxHeightDelta = 0.25f;
    [Range(1, 8)] public int minFloorSupportHits = 6;

    [Header("Ground Wall Avoidance")]
    public bool nudgeGroundProbesAwayFromWalls = true;
    [Min(0.01f)] public float groundWallAvoidanceDistance = 1.20f;
    [Min(0.0f)] public float groundWallAvoidanceStrength = 0.35f;
    [Min(0.0f)] public float maxGroundHorizontalNudge = 0.60f;
    [Min(0.01f)] public float groundResnapRayStartHeight = 0.75f;
    [Min(0.01f)] public float groundResnapRayDistance = 2.00f;

    [Header("Feature Wall Probes")]
    public bool placeFeatureWallProbes = true;
    public bool useDiagonalWallChecks = false;
    [Min(0.1f)] public float wallSearchDistance = 4.0f;
    [Range(-1f, 1f)] public float maxWallUpAbsDot = 0.30f;
    [Range(0f, 1f)] public float minWallFacingDot = 0.50f;
    [Min(0.01f)] public float featureWallPush = 0.70f;
    [Min(0.0f)] public float featureWallSurfaceEpsilon = 0.08f;
    public List<float> wallProbeHeights = new List<float> { 1.2f };

    [Header("Feature Wall Scoring")]
    [Min(0.01f)] public float wallSupportSampleSpacing = 0.45f;
    [Min(0.01f)] public float wallSupportFrontOffset = 0.15f;
    [Min(0.01f)] public float wallSupportBackDistance = 0.90f;
    [Range(0f, 1f)] public float wallSupportNormalDot = 0.75f;
    [Min(0.0f)] public float wallSupportPlaneTolerance = 0.20f;
    [Range(0, 9)] public int minFeatureWallSupportHits = 3;
    [Min(0.0f)] public float featureWallLowSupportPenalty = 1.25f;
    [Range(0f, 1f)] public float wallDistanceBias = 0.10f;

    [Header("Major Wall Fill Pass")]
    public bool enableMajorWallFillPass = true;
    [Min(0.1f)] public float wallFillSpacing = 3.0f;
    [Min(0.05f)] public float wallFillRowTolerance = 0.55f;
    [Min(1)] public int minClusterCandidateCount = 4;
    [Range(1f, 45f)] public float wallClusterNormalToleranceDeg = 12f;
    [Min(0.01f)] public float wallClusterDistanceTolerance = 0.40f;
    [Min(0)] public int minClusterSupportForRegistration = 1;
    [Min(0.1f)] public float minMajorWallClusterSpan = 5.0f;
    [Min(1)] public int minMajorWallRowCandidates = 3;
    [Min(0.01f)] public float majorWallPush = 0.35f;
    [Min(0.0f)] public float majorWallSurfaceEpsilon = 0.04f;

    [Header("Volume Wall Scan")]
    public bool enableVolumeWallScan = true;
    public bool useDiagonalVolumeWallScan = false;
    [Min(0.1f)] public float volumeWallScanGridSpacing = 3.0f;
    [Min(0.1f)] public float volumeWallScanSliceSpacing = 2.0f;
    [Min(0.01f)] public float volumeWallScanRadius = 0.15f;
    [Min(0.1f)] public float volumeWallScanDistance = 4.5f;
    [Min(0.0f)] public float volumeWallScanBottomMargin = 0.8f;
    [Min(0.0f)] public float volumeWallScanTopMargin = 0.8f;
    public bool skipEmbeddedVolumeScanOrigins = true;

    [Header("Major Wall Validation")]
    [Min(0.01f)] public float majorWallValidationRadius = 0.15f;
    [Min(0.01f)] public float majorWallValidationFrontOffset = 0.20f;
    [Min(0.01f)] public float majorWallValidationBackDistance = 1.20f;
    [Min(0.0f)] public float majorWallValidationPlaneTolerance = 0.20f;
    [Range(0f, 1f)] public float majorWallValidationNormalDot = 0.75f;
    [Min(0.01f)] public float majorWallNeighborAlongDistance = 0.60f;
    [Min(0.0f)] public float majorWallNeighborVerticalDistance = 0.50f;
    [Range(0, 4)] public int minMajorWallNeighborHits = 2;

    [Header("Probe Postprocess (APV-inspired)")]
    public bool enableProbePostprocess = true;
    public bool enableDeduplication = true;
    [Min(0.01f)] public float dedupCellSize = 0.20f;
    public bool enableValidityEvaluation = true;
    [Min(0.0f)] public float validityRayOriginBias = 0.03f;
    [Min(0.01f)] public float validityCheckRadius = 0.12f;
    [Min(0.01f)] public float validityOpenDistance = 0.60f;
    [Range(1, 14)] public int minFreeDirections = 4;
    [Range(0f, 1f)] public float discardValidityThreshold = 0.20f;
    [Range(0f, 1f)] public float virtualOffsetTriggerThreshold = 0.45f;
    public bool enableVirtualOffset = true;
    [Min(1)] public int virtualOffsetMaxSteps = 3;
    [Min(0.01f)] public float virtualOffsetStep = 0.20f;
    [Min(0.01f)] public float virtualOffsetNormalPush = 0.15f;
    [Min(0.0f)] public float virtualOffsetMinImprovement = 0.05f;
    public bool discardInvalidProbesAfterPostprocess = true;

    [Header("Probe Distance Filtering")]
    [Min(0.0f)] public float minAnyProbeDistance = 0.25f;
    [Min(0.0f)] public float minGroundProbeDistance = 1.5f;
    [Min(0.0f)] public float minWallProbeDistance = 2.5f;
    [Min(1)] public int maxProbesPerSector = 1000;

    [Header("Embedded Probe Fix")]
    public bool resolveEmbeddedGroundProbes = true;
    public bool resolveEmbeddedWallProbes = true;
    [Min(0.01f)] public float embeddedCheckRadius = 0.08f;
    [Min(1)] public int maxResolveSteps = 8;
    [Min(0.001f)] public float resolveStepSize = 0.10f;

    [Header("Physics")]
    public LayerMask placementMask = ~0;
    public QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

    [Header("Sector Asset Output")]
    public string outputFolder = "Assets/GI/Sectors";
    public bool overwriteExistingSectorAssets = true;

    [Header("URP Sky Visibility Bake")]
    public Camera probeCamera;
    public ComputeShader skyVisibilityCompute;
    public int cubemapSize = 128;
    public float nearClip = 0.05f;
    public float farClip = 200.0f;
    public int skyVisibilitySamples = 4096;
    public float fixedScale = 100000.0f;
    public LayerMask captureCullingMask = ~0;

    [Header("GPU Preview")]
    public Shader previewShader;
    public Mesh previewMesh;
    public float previewSphereDiameter = 0.35f;
    public float previewExposure = 1.0f;
    public Color previewVisibleColor = Color.white;
    public Color previewOccludedColor = new Color(0.05f, 0.05f, 0.10f, 1f);
    public Color previewGroundTint = new Color(0.75f, 1.00f, 1.00f, 1f);
    public Color previewWallTint = new Color(1.00f, 0.70f, 1.00f, 1f);
    public bool previewAllSectors = true;
    public Vector2Int previewSingleSectorCoord;
    public bool rebuildPreviewBufferAfterSkyBake = true;

    [Header("Bake Flow")]
    public bool buildSectorAssetsAfterPlacement = true;
    public bool bakeSkyVisibilityAfterBuildingAssets = false;

    [Header("Debug Gizmos")]
    public bool drawAreaBounds = true;
    public bool drawSectorBounds = true;
    public bool drawGroundProbes = true;
    public bool drawWallProbes = true;
    public bool drawWallClusters = false;
    [Min(0.01f)] public float gizmoProbeRadius = 0.20f;

    [SerializeField] private List<ProbeData> probes = new List<ProbeData>();
    [SerializeField] private List<SectorData> sectors = new List<SectorData>();

    private const int SHCount = 9;

    private RenderTexture worldPosDepthCubemap;
    private ComputeBuffer skyVisibilityBuffer;
    private GraphicsBuffer previewProbeBuffer;
    private GraphicsBuffer previewArgsBuffer;
    private Material previewMaterial;

    [NonSerialized] private Collider[] overlapBuffer = new Collider[64];
    [NonSerialized] private List<WallPlaneCluster> wallClusters = new List<WallPlaneCluster>();

    public static Camera ActiveCaptureCamera { get; private set; }
    public static bool PreviewEnabled { get; private set; }
    public static GraphicsBuffer PreviewProbeBuffer { get; private set; }
    public static GraphicsBuffer PreviewArgsBuffer { get; private set; }
    public static Material PreviewMaterialForRendering { get; private set; }
    public static Mesh PreviewMeshForRendering { get; private set; }
    public static Bounds PreviewWorldBounds { get; private set; }

    private static readonly CubemapFace[] CaptureFaces =
    {
        CubemapFace.PositiveX,
        CubemapFace.NegativeX,
        CubemapFace.PositiveY,
        CubemapFace.NegativeY,
        CubemapFace.PositiveZ,
        CubemapFace.NegativeZ
    };

    private static readonly Quaternion[] CaptureRotations =
    {
        Quaternion.LookRotation(Vector3.right,   Vector3.up),
        Quaternion.LookRotation(Vector3.left,    Vector3.up),
        Quaternion.LookRotation(Vector3.up,      Vector3.back),
        Quaternion.LookRotation(Vector3.down,    Vector3.forward),
        Quaternion.LookRotation(Vector3.forward, Vector3.up),
        Quaternion.LookRotation(Vector3.back,    Vector3.up)
    };

    private static readonly Vector3[] ValidityDirections =
    {
        Vector3.right,
        Vector3.left,
        Vector3.forward,
        Vector3.back,
        Vector3.up,
        Vector3.down,
        (Vector3.right + Vector3.forward).normalized,
        (Vector3.right + Vector3.back).normalized,
        (Vector3.left + Vector3.forward).normalized,
        (Vector3.left + Vector3.back).normalized,
        (Vector3.right + Vector3.up).normalized,
        (Vector3.left + Vector3.up).normalized,
        (Vector3.forward + Vector3.up).normalized,
        (Vector3.back + Vector3.up).normalized,
    };

    [StructLayout(LayoutKind.Sequential)]
    private struct ProbePreviewGPU
    {
        public Vector4 posScale;
        public Vector4 sh0123;
        public Vector4 sh4567;
        public Vector4 sh8kind;
    }

    private struct ProbeValidityMetrics
    {
        public bool embedded;
        public bool hasFreeNeighbourhood;
        public int freeDirectionCount;
        public float minHitDistance;
        public float openSpaceScore;
        public float score;
    }

    [Serializable]
    public class ProbeData
    {
        public Vector3 position;
        public Vector3 normalHint;
        public Vector2Int sector;
        public ProbeKind kind;

        [NonSerialized] public float validityScore;
        [NonSerialized] public int freeDirectionCount;
        [NonSerialized] public bool embedded;
        [NonSerialized] public bool hasFreeNeighbourhood;
    }

    public enum ProbeKind
    {
        Ground,
        Wall
    }

    [Serializable]
    public class SectorData
    {
        public Vector2Int coord;
        public Bounds bounds;
        public List<int> probeIndices = new List<int>();
    }

    private struct WallCandidate
    {
        public RaycastHit hit;
        public int supportHits;
        public float score;
    }

    private struct WallCandidateRecord
    {
        public Vector3 point;
        public Vector3 normal;
        public float planeDistance;
        public int supportHits;
        public float score;
    }

    private class WallPlaneCluster
    {
        public Vector3 avgNormal;
        public float avgPlaneDistance;
        public readonly List<WallCandidateRecord> candidates = new List<WallCandidateRecord>();
    }

    private class RowGroup
    {
        public float avgY;
        public Vector3 avgPoint;
        public readonly List<int> indices = new List<int>();
    }

    public IReadOnlyList<ProbeData> Probes => probes;
    public IReadOnlyList<SectorData> Sectors => sectors;

    [ContextMenu("Bake Placement Only")]
    public void BakePlacementOnly() => BakeProbePlacement();

    [ContextMenu("Bake Placement + Build Sector Assets")]
    public void BakePlacementAndBuildAssets()
    {
        BakeProbePlacement();
        BuildOrUpdateSectorAssets();
    }

    [ContextMenu("Bake Placement + Build Assets + Sky Visibility")]
    public void BakePlacementBuildAssetsAndSky()
    {
        BakeProbePlacement();
        BuildOrUpdateSectorAssets();
        BakeSkyVisibilityForAllSectorAssets();
    }

    [ContextMenu("Rebuild Preview Buffer From Sector Assets")]
    public void RebuildPreviewBufferFromSectorAssets()
    {
#if UNITY_EDITOR
        EnsurePreviewResources();
        if (previewMesh == null || previewMaterial == null)
            return;

        List<ProbePreviewGPU> data = new List<ProbePreviewGPU>(1024);
        bool hasBounds = false;
        Bounds bounds = default;

        foreach (var sector in EnumerateSectorAssets())
        {
            if (!previewAllSectors && sector.sectorCoord != previewSingleSectorCoord)
                continue;

            if (sector.probes == null)
                continue;

            for (int i = 0; i < sector.probes.Length; i++)
            {
                GIProbeRecord p = sector.probes[i];
                float[] sh = p.skyVisibilitySH;

                ProbePreviewGPU gpu = new ProbePreviewGPU
                {
                    posScale = new Vector4(p.position.x, p.position.y, p.position.z, previewSphereDiameter),
                    sh0123 = new Vector4(
                        sh != null && sh.Length > 0 ? sh[0] : 0f,
                        sh != null && sh.Length > 1 ? sh[1] : 0f,
                        sh != null && sh.Length > 2 ? sh[2] : 0f,
                        sh != null && sh.Length > 3 ? sh[3] : 0f),
                    sh4567 = new Vector4(
                        sh != null && sh.Length > 4 ? sh[4] : 0f,
                        sh != null && sh.Length > 5 ? sh[5] : 0f,
                        sh != null && sh.Length > 6 ? sh[6] : 0f,
                        sh != null && sh.Length > 7 ? sh[7] : 0f),
                    sh8kind = new Vector4(
                        sh != null && sh.Length > 8 ? sh[8] : 0f,
                        p.kind == GIProbeKind.Wall ? 1f : 0f,
                        0f,
                        0f)
                };

                data.Add(gpu);

                if (!hasBounds)
                {
                    bounds = new Bounds(p.position, Vector3.one * previewSphereDiameter * 2f);
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(new Bounds(p.position, Vector3.one * previewSphereDiameter * 2f));
                }
            }
        }

        ReleasePreviewBuffersOnly();

        if (data.Count == 0)
        {
            PreviewEnabled = false;
            PreviewProbeBuffer = null;
            PreviewArgsBuffer = null;
            PreviewMaterialForRendering = previewMaterial;
            PreviewMeshForRendering = previewMesh;
            PreviewWorldBounds = hasBounds ? bounds : new Bounds(Vector3.zero, Vector3.one);
            Debug.Log("DivisionLikeProbeBaker: no probe preview data found.");
            return;
        }

        previewProbeBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, data.Count, Marshal.SizeOf<ProbePreviewGPU>());
        previewProbeBuffer.SetData(data);

        previewArgsBuffer = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 1, GraphicsBuffer.IndirectDrawIndexedArgs.size);
        GraphicsBuffer.IndirectDrawIndexedArgs[] args = new GraphicsBuffer.IndirectDrawIndexedArgs[1];
        args[0].indexCountPerInstance = previewMesh.GetIndexCount(0);
        args[0].instanceCount = (uint)data.Count;
        args[0].startIndex = previewMesh.GetIndexStart(0);
        args[0].baseVertexIndex = previewMesh.GetBaseVertex(0);
        args[0].startInstance = 0;
        previewArgsBuffer.SetData(args);

        previewMaterial.SetColor("_VisibleColor", previewVisibleColor);
        previewMaterial.SetColor("_OccludedColor", previewOccludedColor);
        previewMaterial.SetColor("_GroundTint", previewGroundTint);
        previewMaterial.SetColor("_WallTint", previewWallTint);
        previewMaterial.SetFloat("_Exposure", previewExposure);

        PreviewProbeBuffer = previewProbeBuffer;
        PreviewArgsBuffer = previewArgsBuffer;
        PreviewMaterialForRendering = previewMaterial;
        PreviewMeshForRendering = previewMesh;
        PreviewWorldBounds = bounds;
        PreviewEnabled = true;

        Debug.Log($"DivisionLikeProbeBaker: preview buffer rebuilt for {data.Count} probes.");
#endif
    }

    [ContextMenu("Release Preview Buffer")]
    public void ReleasePreviewBuffer()
    {
        ReleasePreviewBuffersOnly();
        PreviewEnabled = false;
        PreviewProbeBuffer = null;
        PreviewArgsBuffer = null;
        PreviewMaterialForRendering = previewMaterial;
        PreviewMeshForRendering = previewMesh;
    }

    [ContextMenu("Bake Probe Placement")]
    public void BakeProbePlacement()
    {
        if (areaCollider == null)
        {
            Debug.LogError("DivisionLikeProbeBaker: areaCollider is not assigned.", this);
            return;
        }

        if (wallProbeHeights == null || wallProbeHeights.Count == 0)
            wallProbeHeights = new List<float> { 1.2f };

        probes.Clear();
        sectors.Clear();
        wallClusters.Clear();

        PlacementStats placementStats = RunConfiguredPlacementStrategy();

        if (enableProbePostprocess)
        {
            if (enableDeduplication)
                Postprocess_DeduplicatePlacedProbes(false);

            if (enableValidityEvaluation)
                Postprocess_EvaluateProbeValidity();

            if (enableVirtualOffset)
                Postprocess_ApplyVirtualOffsets();

            if (enableValidityEvaluation)
                Postprocess_EvaluateProbeValidity();

            if (discardInvalidProbesAfterPostprocess)
                Postprocess_RemoveInvalidProbes();

            if (enableDeduplication)
                Postprocess_DeduplicatePlacedProbes(true);

            if (enableValidityEvaluation)
                Postprocess_EvaluateProbeValidity();
        }

        RebuildSectorAssignmentsFromProbePositions();
        Dictionary<Vector2Int, List<int>> rebuiltSectorMap = BuildSectorIndexMapFromCurrentProbes();
        BuildSectorData(rebuiltSectorMap);

        Debug.Log($"DivisionLikeProbeBaker: Bake complete. Probes={probes.Count}, Sectors={sectors.Count}, Mode={placementMode}, SurfaceGround={placementStats.surfaceGround}, SurfaceWall={placementStats.surfaceWall}, MajorWallFill={placementStats.majorWallFill}, APV={placementStats.apvAdded}, WallClusters={wallClusters.Count}", this);

        MarkDirty();

        if (buildSectorAssetsAfterPlacement)
        {
            BuildOrUpdateSectorAssets();

            if (bakeSkyVisibilityAfterBuildingAssets)
                BakeSkyVisibilityForAllSectorAssets();
        }
    }

    [ContextMenu("Clear Probes")]
    public void ClearProbes()
    {
        probes.Clear();
        sectors.Clear();
        wallClusters.Clear();
        MarkDirty();
    }

    private void ProcessVerticalColumn(Vector3 rayOrigin, Dictionary<Vector2Int, List<int>> sectorToProbeIndices, ref int acceptedGroundHits, ref int acceptedFeatureWallHits)
    {
        RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, rayDistance, placementMask, triggerInteraction);
        if (hits == null || hits.Length == 0)
            return;

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        float lastAcceptedY = float.PositiveInfinity;

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];
            if (ShouldIgnoreCollider(hit.collider)) continue;
            if (!IsPointInsideBakeArea(hit.point)) continue;
            if (!IsValidGround(hit)) continue;
            if (lastAcceptedY != float.PositiveInfinity && Mathf.Abs(lastAcceptedY - hit.point.y) < minVerticalHitSpacing) continue;
            if (useFloorSupportCheck && !HasFloorSupport8(hit)) continue;

            Vector3 groundProbePos = BuildGroundProbePosition(hit);

            if (resolveEmbeddedGroundProbes)
            {
                if (!TryResolveOutOfGeometry(ref groundProbePos, Vector3.up))
                    continue;
            }
            else if (IsEmbedded(groundProbePos))
            {
                continue;
            }

            bool addedGround = TryAddProbe(groundProbePos, Vector3.up, ProbeKind.Ground, sectorToProbeIndices);
            if (!addedGround)
                continue;

            acceptedGroundHits++;
            lastAcceptedY = hit.point.y;

            if (placeFeatureWallProbes)
            {
                acceptedFeatureWallHits += TryPlaceFeatureWallProbesFromGroundHit(hit, sectorToProbeIndices);
                RegisterMajorWallCandidatesFromGroundHit(hit);
            }
        }
    }

    private Vector3 BuildGroundProbePosition(RaycastHit baseHit)
    {
        Vector3 pos = baseHit.point + Vector3.up * groundLift;
        if (!nudgeGroundProbesAwayFromWalls)
            return pos;

        Vector3 nudge = ComputeGroundWallAvoidance(pos);
        if (nudge.sqrMagnitude < 0.000001f)
            return pos;

        Vector3 nudgedPos = pos + nudge;
        if (TryRaycastSkippingIgnoredColliders(nudgedPos + Vector3.up * groundResnapRayStartHeight, Vector3.down, groundResnapRayDistance, out RaycastHit resnapHit))
        {
            if (IsPointInsideBakeArea(resnapHit.point) && IsValidGround(resnapHit) && (!useFloorSupportCheck || HasFloorSupport8(resnapHit)))
                return resnapHit.point + Vector3.up * groundLift;
        }

        return pos;
    }

    private Vector3 ComputeGroundWallAvoidance(Vector3 probePos)
    {
        Vector3[] dirs =
        {
            Vector3.right,
            Vector3.left,
            Vector3.forward,
            Vector3.back,
            (Vector3.right + Vector3.forward).normalized,
            (Vector3.right + Vector3.back).normalized,
            (Vector3.left + Vector3.forward).normalized,
            (Vector3.left + Vector3.back).normalized
        };

        Vector3 push = Vector3.zero;
        for (int i = 0; i < dirs.Length; i++)
        {
            Vector3 dir = dirs[i];
            if (!TryRaycastSkippingIgnoredColliders(probePos, dir, groundWallAvoidanceDistance, out RaycastHit hit))
                continue;
            if (!IsValidWall(hit))
                continue;

            Vector3 away = Vector3.ProjectOnPlane(hit.normal, Vector3.up);
            if (away.sqrMagnitude < 0.000001f)
                away = -Vector3.ProjectOnPlane(dir, Vector3.up);

            away.Normalize();
            float weight = 1.0f - Mathf.Clamp01(hit.distance / groundWallAvoidanceDistance);
            push += away * weight;
        }

        if (push.sqrMagnitude < 0.000001f)
            return Vector3.zero;

        Vector3 nudge = push * groundWallAvoidanceStrength;
        nudge.y = 0f;
        if (nudge.magnitude > maxGroundHorizontalNudge)
            nudge = nudge.normalized * maxGroundHorizontalNudge;
        return nudge;
    }

    private int TryPlaceFeatureWallProbesFromGroundHit(RaycastHit groundHit, Dictionary<Vector2Int, List<int>> sectorToProbeIndices)
    {
        int placed = 0;
        Vector3[] directions = GetWallSearchDirections(useDiagonalWallChecks);

    ...
```

# DivisionLikeProbeBaker.PlacementStrategies.cs

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

public partial class DivisionLikeProbeBaker
{
    public enum ProbePlacementMode
    {
        SurfaceAware,
        APVInspired,
        Hybrid
    }

    [Header("Placement Strategy")]
    public ProbePlacementMode placementMode = ProbePlacementMode.SurfaceAware;

    [Header("APV-Inspired Placement")]
    public bool apvUseAdaptiveSubdivision = true;
    [Min(0)] public int apvMaxSubdivisionLevel = 2;
    [Min(0.1f)] public float apvBaseCellSize = 0.0f;
    [Min(0.1f)] public float apvMinCellSize = 1.0f;
    [Min(0.1f)] public float apvSurfaceSearchDistance = 4.0f;
    [Min(0.01f)] public float apvSurfaceProbeBias = 0.20f;
    public bool apvFillEmptySpaces = true;
    [Range(0f, 1f)] public float apvMinOpenSpaceScore = 0.35f;
    [Range(0f, 1f)] public float apvComplexityMin = 0.20f;
    [Range(0f, 1f)] public float apvComplexityMax = 0.80f;
    [Min(0.01f)] public float apvSnapToGroundDistance = 2.0f;
    public bool apvUseDiagonalSampling = true;
    public bool apvPreferSurfaceProbes = true;
    [Min(1)] public int apvMaxCandidates = 40000;
    [Min(0.01f)] public float apvRawCandidateMinDistance = 0.45f;
    [Min(0.01f)] public float apvVolumeProbeVerticalBias = 0.15f;

    private struct PlacementStats
    {
        public int surfaceGround;
        public int surfaceWall;
        public int majorWallFill;
        public int apvAdded;
    }

    private interface IPlacementStrategy
    {
        PlacementStats Execute();
    }

    private PlacementStats RunConfiguredPlacementStrategy()
    {
        IPlacementStrategy strategy = placementMode switch
        {
            ProbePlacementMode.APVInspired => new APVInspiredPlacementStrategy(this),
            ProbePlacementMode.Hybrid => new HybridPlacementStrategy(this),
            _ => new SurfaceAwarePlacementStrategy(this),
        };

        return strategy.Execute();
    }

    private bool TryAddProbe(Vector3 position, Vector3 normalHint, ProbeKind kind, Dictionary<Vector2Int, List<int>> sectorToProbeIndices)
    {
        if (!IsPointInsideBakeArea(position))
            return false;

        Vector2Int sector = GetSectorCoord(position);
        if (!sectorToProbeIndices.TryGetValue(sector, out List<int> probeIndices))
        {
            probeIndices = new List<int>();
            sectorToProbeIndices.Add(sector, probeIndices);
        }

        if (probeIndices.Count >= maxProbesPerSector)
            return false;

        if (minAnyProbeDistance > 0.0f && HasNearbyAnyProbe(position, minAnyProbeDistance))
            return false;

        float kindMinDistance = kind == ProbeKind.Ground ? minGroundProbeDistance : minWallProbeDistance;
        if (kindMinDistance > 0.0f && HasNearbyProbeOfSameKind(position, kind, kindMinDistance))
            return false;

        ProbeData probe = new ProbeData
        {
            position = position,
            normalHint = normalHint.normalized,
            sector = sector,
            kind = kind
        };

        int index = probes.Count;
        probes.Add(probe);
        probeIndices.Add(index);
        return true;
    }

    private bool HasNearbyAnyProbe(Vector3 position, float minDistance)
    {
        float minDistSqr = minDistance * minDistance;
        for (int i = 0; i < probes.Count; i++)
        {
            if ((probes[i].position - position).sqrMagnitude < minDistSqr)
                return true;
        }
        return false;
    }

    private bool HasNearbyProbeOfSameKind(Vector3 position, ProbeKind kind, float minDistance)
    {
        float minDistSqr = minDistance * minDistance;
        for (int i = 0; i < probes.Count; i++)
        {
            if (probes[i].kind != kind)
                continue;
            if ((probes[i].position - position).sqrMagnitude < minDistSqr)
                return true;
        }
        return false;
    }
    private bool TryAddRawProbeCandidate(Vector3 position, Vector3 normalHint, ProbeKind kind, float minDistanceOverride = -1f)
    {
        if (!IsPointInsideBakeArea(position))
            return false;

        if (minAnyProbeDistance > 0.0f && HasNearbyAnyProbe(position, minDistanceOverride > 0f ? minDistanceOverride : minAnyProbeDistance))
            return false;

        float kindMinDistance = minDistanceOverride > 0f
            ? minDistanceOverride
            : (kind == ProbeKind.Ground ? minGroundProbeDistance : minWallProbeDistance);

        if (kindMinDistance > 0.0f && HasNearbyProbeOfSameKind(position, kind, kindMinDistance))
            return false;

        probes.Add(new ProbeData
        {
            position = position,
            normalHint = normalHint.normalized,
            sector = GetSectorCoord(position),
            kind = kind
        });

        return true;
    }

    private float EvaluateOpenSpaceScore(Vector3 position, float searchDistance, out int freeDirections, out float nearestHitDistance)
    {
        freeDirections = 0;
        nearestHitDistance = searchDistance;
        int total = 0;

        for (int i = 0; i < ValidityDirections.Length; i++)
        {
            Vector3 dir = ValidityDirections[i];
            Vector3 origin = position + dir * validityRayOriginBias;
            total++;

            if (!TryRaycastSkippingIgnoredColliders(origin, dir, searchDistance, out RaycastHit hit))
            {
                freeDirections++;
                continue;
            }

            nearestHitDistance = Mathf.Min(nearestHitDistance, hit.distance);
            if (hit.distance >= searchDistance * 0.85f)
                freeDirections++;
        }

        float freeRatio = total > 0 ? (float)freeDirections / total : 0f;
        float distanceScore = Mathf.Clamp01(nearestHitDistance / searchDistance);
        return Mathf.Clamp01(freeRatio * 0.65f + distanceScore * 0.35f);
    }

    private bool TryFindNearestAPVSurface(Vector3 origin, bool diagonals, out RaycastHit bestHit, out ProbeKind bestKind)
    {
        Vector3[] dirs = GetWallSearchDirections(diagonals);
        bool found = false;
        bestHit = default;
        bestKind = ProbeKind.Ground;
        float bestDistance = float.PositiveInfinity;

        for (int i = 0; i < dirs.Length; i++)
        {
            Vector3 dir = dirs[i];
            if (!TrySphereCastSkippingIgnoredColliders(origin, volumeWallScanRadius, dir, apvSurfaceSearchDistance, out RaycastHit hit))
                continue;

            if (!IsPointInsideBakeArea(hit.point))
                continue;

            bool isGround = IsValidGround(hit);
            bool isWall = IsValidWall(hit);
            if (!isGround && !isWall)
                continue;

            if (hit.distance >= bestDistance)
                continue;

            found = true;
            bestDistance = hit.distance;
            bestHit = hit;
            bestKind = isWall && (!isGround || apvPreferSurfaceProbes) ? ProbeKind.Wall : ProbeKind.Ground;
        }

        return found;
    }

    private void TryPlaceAPVSurfaceProbe(RaycastHit hit, ProbeKind kind, ref int addedCount)
    {
        Vector3 pos;
        Vector3 normalHint;

        if (kind == ProbeKind.Ground)
        {
            Vector3 lifted = hit.point + Vector3.up * Mathf.Max(groundLift, apvVolumeProbeVerticalBias);
            Vector3 snapOrigin = lifted + Vector3.up * 0.25f;
            if (TryRaycastSkippingIgnoredColliders(snapOrigin, Vector3.down, apvSnapToGroundDistance, out RaycastHit snapped) && IsValidGround(snapped))
                lifted = snapped.point + Vector3.up * groundLift;

            pos = lifted;
            normalHint = Vector3.up;

            if (resolveEmbeddedGroundProbes)
            {
                if (!TryResolveOutOfGeometry(ref pos, Vector3.up))
                    return;
            }
            else if (IsEmbedded(pos))
            {
                return;
            }
        }
        else
        {
            pos = hit.point + hit.normal * (featureWallPush + featureWallSurfaceEpsilon + apvSurfaceProbeBias);
            normalHint = hit.normal;

            if (resolveEmbeddedWallProbes)
            {
                if (!TryResolveOutOfGeometry(ref pos, hit.normal))
                    return;
            }
            else if (IsEmbedded(pos))
            {
                return;
            }
        }

        if (TryAddRawProbeCandidate(pos, normalHint, kind, apvRawCandidateMinDistance))
            addedCount++;
    }

    private void TryPlaceAPVVolumeProbe(Vector3 center, ref int addedCount)
    {
        Vector3 pos = center + Vector3.up * apvVolumeProbeVerticalBias;

        if (TryRaycastSkippingIgnoredColliders(center + Vector3.up * 0.5f, Vector3.down, apvSnapToGroundDistance, out RaycastHit groundHit) && IsValidGround(groundHit))
        {
            pos = groundHit.point + Vector3.up * groundLift;
        }

        if (resolveEmbeddedGroundProbes)
        {
            if (!TryResolveOutOfGeometry(ref pos, Vector3.up))
                return;
        }
        else if (IsEmbedded(pos))
        {
            return;
        }

        if (TryAddRawProbeCandidate(pos, Vector3.up, ProbeKind.Ground, apvRawCandidateMinDistance))
            addedCount++;
    }

    private sealed class SurfaceAwarePlacementStrategy : IPlacementStrategy
    {
        private readonly DivisionLikeProbeBaker baker;

        public SurfaceAwarePlacementStrategy(DivisionLikeProbeBaker baker)
        {
            this.baker = baker;
        }

        public PlacementStats Execute()
        {
            PlacementStats stats = default;
            Dictionary<Vector2Int, List<int>> tempSectorMap = new Dictionary<Vector2Int, List<int>>();

            Bounds area = baker.areaCollider.bounds;
            for (float x = area.min.x; x <= area.max.x; x += baker.probeSpacing)
            {
                for (float z = area.min.z; z <= area.max.z; z += baker.probeSpacing)
                {
                    Vector3 rayOrigin = new Vector3(x, area.max.y + baker.rayStartHeight, z);
                    baker.ProcessVerticalColumn(rayOrigin, tempSectorMap, ref stats.surfaceGround, ref stats.surfaceWall);
                }
            }

            if (baker.enableMajorWallFillPass)
            {
                if (baker.enableVolumeWallScan)
                    baker.RegisterMajorWallCandidatesFromVolume();

                stats.majorWallFill = baker.ExecuteMajorWallFillPass(tempSectorMap);
            }

            return stats;
        }
    }

    private sealed class APVInspiredPlacementStrategy : IPlacementStrategy
    {
        private readonly DivisionLikeProbeBaker baker;
        private PlacementStats stats;

        public APVInspiredPlacementStrategy(DivisionLikeProbeBaker baker)
        {
            this.baker = baker;
        }

        public PlacementStats Execute()
        {
            Bounds area = baker.areaCollider.bounds;
            float baseCell = baker.apvBaseCellSize > 0.0f ? baker.apvBaseCellSize : Mathf.Max(baker.probeSpacing * 4.0f, baker.apvMinCellSize);
            Subdivide(area, 0, baseCell);
            return stats;
        }

        private void Subdivide(Bounds cell, int level, float cellSize)
        {
            if (stats.apvAdded >= baker.apvMaxCandidates)
                return;

            Vector3 center = cell.center;
            if (!baker.IsPointInsideBakeArea(center))
                return;

            bool embedded = baker.IsEmbedded(center);
            float searchDistance = Mathf.Max(baker.apvSurfaceSearchDistance, cell.extents.magnitude);
            float openScore = baker.EvaluateOpenSpaceScore(center, searchDistance, out int freeDirs, out float nearestHit);
            bool hasSurface = baker.TryFindNearestAPVSurface(center, baker.apvUseDiagonalSampling, out RaycastHit nearestSurface, out ProbeKind surfaceKind);

            float occupiedRatio = 1.0f - (freeDirs / (float)ValidityDirections.Length);
            bool complexRegion = occupiedRatio >= baker.apvComplexityMin && occupiedRatio <= baker.apvComplexityMax;
            bool shouldSubdivide = baker.apvUseAdaptiveSubdivision &&
                                   level < baker.apvMaxSubdivisionLevel &&
                                   cellSize * 0.5f >= baker.apvMinCellSize &&
                                   (complexRegion || (hasSurface && nearestSurface.distance < searchDistance * 0.6f));

            if (shouldSubdivide)
            {
                float childSize = cellSize * 0.5f;
                Vector3 ext = Vector3.one * (childSize * 0.5f);
                Vector3 c = cell.center;
                for (int xi = -1; xi <= 1; xi += 2)
                {
                    for (int yi = -1; yi <= 1; yi += 2)
                    {
                        for (int zi = -1; zi <= 1; zi += 2)
                        {
                            Bounds child = new Bounds(c + Vector3.Scale(ext, new Vector3(xi, yi, zi)), Vector3.one * childSize);
                            Subdivide(child, level + 1, childSize);
                        }
                    }
                }
                return;
            }

            if (hasSurface && baker.apvPreferSurfaceProbes)
            {
                baker.TryPlaceAPVSurfaceProbe(nearestSurface, surfaceKind, ref stats.apvAdded);
                return;
            }

            if (!embedded && baker.apvFillEmptySpaces && openScore >= baker.apvMinOpenSpaceScore)
            {
                baker.TryPlaceAPVVolumeProbe(center, ref stats.apvAdded);
            }
        }
    }

    private sealed class HybridPlacementStrategy : IPlacementStrategy
    {
        private readonly DivisionLikeProbeBaker baker;

        public HybridPlacementStrategy(DivisionLikeProbeBaker baker)
        {
            this.baker = baker;
        }
        

        public PlacementStats Execute()
        {
            PlacementStats a = new SurfaceAwarePlacementStrategy(baker).Execute();
            PlacementStats b = new APVInspiredPlacementStrategy(baker).Execute();
            return new PlacementStats
            {
                surfaceGround = a.surfaceGround,
                surfaceWall = a.surfaceWall,
                majorWallFill = a.majorWallFill,
                apvAdded = b.apvAdded
            };
        }
    }
}