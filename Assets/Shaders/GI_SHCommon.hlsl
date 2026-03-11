#ifndef GI_SH_COMMON_INCLUDED
#define GI_SH_COMMON_INCLUDED

float GI_SHBasis(int l, int m, float3 s)
{
    const float k01 = 0.2820947918;
    const float k02 = 0.4886025119;
    const float k03 = 1.0925484306;
    const float k04 = 0.3153915652;
    const float k05 = 0.5462742153;

    // Unity Y-up -> SH Z-up
    float x = s.x;
    float y = s.z;
    float z = s.y;

    if (l == 0)          return k01;
    if (l == 1 && m==-1) return k02 * y;
    if (l == 1 && m== 0) return k02 * z;
    if (l == 1 && m== 1) return k02 * x;
    if (l == 2 && m==-2) return k03 * x * y;
    if (l == 2 && m==-1) return k03 * y * z;
    if (l == 2 && m== 0) return k04 * (2.0 * z * z - x * x - y * y);
    if (l == 2 && m== 1) return k03 * x * z;
    if (l == 2 && m== 2) return k05 * (x * x - y * y);

    return 0.0;
}

float GI_DecodeSkyVisibilitySH9(float sh[9], float3 dir)
{
    const float A0 = 3.1415;
    const float A1 = 2.0943;
    const float A2 = 0.7853;

    float v = 0.0;
    v += GI_SHBasis(0,  0, dir) * sh[0] * A0;
    v += GI_SHBasis(1, -1, dir) * sh[1] * A1;
    v += GI_SHBasis(1,  0, dir) * sh[2] * A1;
    v += GI_SHBasis(1,  1, dir) * sh[3] * A1;
    v += GI_SHBasis(2, -2, dir) * sh[4] * A2;
    v += GI_SHBasis(2, -1, dir) * sh[5] * A2;
    v += GI_SHBasis(2,  0, dir) * sh[6] * A2;
    v += GI_SHBasis(2,  1, dir) * sh[7] * A2;
    v += GI_SHBasis(2,  2, dir) * sh[8] * A2;
    return max(0.0, v);
}

float2 GI_Hammersley(uint i, uint N)
{
    uint bits = (i << 16u) | (i >> 16u);
    bits = ((bits & 0x55555555u) << 1u) | ((bits & 0xAAAAAAAAu) >> 1u);
    bits = ((bits & 0x33333333u) << 2u) | ((bits & 0xCCCCCCCCu) >> 2u);
    bits = ((bits & 0x0F0F0F0Fu) << 4u) | ((bits & 0xF0F0F0F0u) >> 4u);
    bits = ((bits & 0x00FF00FFu) << 8u) | ((bits & 0xFF00FF00u) >> 8u);
    float r = float(bits) * 2.3283064365386963e-10;
    return float2(float(i) / float(N), r);
}

float3 GI_UniformSphereSampleUnity(float u, float v)
{
    const float GI_PI_VALUE = 3.14159265359;
    float phi = 2.0 * GI_PI_VALUE * u;
    float cosTheta = 1.0 - 2.0 * v;
    float sinTheta = sqrt(max(0.0, 1.0 - cosTheta * cosTheta));

    return float3(
        sinTheta * cos(phi),
        cosTheta,
        sinTheta * sin(phi)
    );
}

#endif