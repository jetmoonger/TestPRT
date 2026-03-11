using System;
using UnityEngine;

[CreateAssetMenu(fileName = "GI_Sector", menuName = "GI/GI Sector Asset")]
public class GISectorAsset : ScriptableObject
{
	public Vector2Int sectorCoord;
	public Bounds bounds;

	public GIProbeRecord[] probes = Array.Empty<GIProbeRecord>();
	public GIBrickFactorRecord[] brickFactors = Array.Empty<GIBrickFactorRecord>();
	public GIBrickRecord[] bricks = Array.Empty<GIBrickRecord>();
	public GISurfelRecord[] surfels = Array.Empty<GISurfelRecord>();
}