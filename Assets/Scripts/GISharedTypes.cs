using System;
using UnityEngine;

public enum GIProbeKind
{
	Ground,
	Wall
}

[Serializable]
public struct GIProbeRecord
{
	public Vector3 position;
	public Vector3 normalHint;
	public GIProbeKind kind;

	// SH9 sky visibility
	public float[] skyVisibilitySH; // len = 9

	// reserved for later stages
	public int factorStart;
	public int factorCount;
}

[Serializable]
public struct GIBrickFactorRecord
{
	public int brickIndex;
	public Vector4 weightsA;
	public Vector4 weightsB;
}

[Serializable]
public struct GIBrickRecord
{
	public Vector3Int coord;
	public Vector3 center;
	public int surfelStart;
	public int surfelCount;
}

[Serializable]
public struct GISurfelRecord
{
	public Vector3 position;
	public Vector3 normal;
	public Color albedo;
}