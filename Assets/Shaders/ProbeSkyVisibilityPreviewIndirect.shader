Shader "Hidden/GI/ProbeSkyVisibilityPreviewIndirect"
{
    Properties
    {
        _VisibleColor ("Visible Color", Color) = (1,1,1,1)
        _OccludedColor ("Occluded Color", Color) = (0.05,0.05,0.10,1)
        _GroundTint ("Ground Tint", Color) = (0.75,1.00,1.00,1)
        _WallTint ("Wall Tint", Color) = (1.00,0.70,1.00,1)
        _Exposure ("Exposure", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Geometry"
            "RenderType"="Opaque"
        }

        Pass
        {
            Name "ProbePreviewIndirect"
            ZWrite On
            ZTest LEqual
            Cull Back
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "GI_SHCommon.hlsl"

            struct ProbePreviewData
            {
                float4 posScale;   // xyz = position, w = diameter
                float4 sh0123;
                float4 sh4567;
                float4 sh8kind;    // x = sh8, y = kind
            };

            StructuredBuffer<ProbePreviewData> _ProbePreviewBuffer;

            CBUFFER_START(UnityPerMaterial)
                float4 _VisibleColor;
                float4 _OccludedColor;
                float4 _GroundTint;
                float4 _WallTint;
                float _Exposure;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                uint instanceID   : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                nointerpolation uint instanceID : TEXCOORD1;
            };

            Varyings Vert(Attributes IN)
            {
                ProbePreviewData data = _ProbePreviewBuffer[IN.instanceID];

                float3 worldPos = data.posScale.xyz + IN.positionOS.xyz * data.posScale.w;
                float3 normalWS = normalize(IN.normalOS);

                Varyings OUT;
                OUT.positionCS = TransformWorldToHClip(worldPos);
                OUT.normalWS = normalWS;
                OUT.instanceID = IN.instanceID;
                return OUT;
            }

            float4 Frag(Varyings IN) : SV_Target
            {
                ProbePreviewData data = _ProbePreviewBuffer[IN.instanceID];

                float sh[9];
                sh[0] = data.sh0123.x;
                sh[1] = data.sh0123.y;
                sh[2] = data.sh0123.z;
                sh[3] = data.sh0123.w;
                sh[4] = data.sh4567.x;
                sh[5] = data.sh4567.y;
                sh[6] = data.sh4567.z;
                sh[7] = data.sh4567.w;
                sh[8] = data.sh8kind.x;

                float kind = data.sh8kind.y;
                float visibility = GI_DecodeSkyVisibilitySH9(sh, normalize(IN.normalWS));
                visibility = saturate(visibility * _Exposure);

                float3 kindTint = lerp(_GroundTint.rgb, _WallTint.rgb, saturate(kind));
                float3 baseCol = lerp(_OccludedColor.rgb, _VisibleColor.rgb, visibility);

                return float4(baseCol * kindTint, 1.0);
            }
            ENDHLSL
        }
    }
}