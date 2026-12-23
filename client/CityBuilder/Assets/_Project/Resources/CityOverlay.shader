// Fixed URP pass for the tile markers and cloud floor, including their translucent fringe in players.
Shader "CityBuilder/CityOverlay"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _ZWrite ("Write depth", Float) = 1
        [HideInInspector] _SrcBlend ("Source", Float) = 1
        [HideInInspector] _DstBlend ("Destination", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite [_ZWrite]
            Blend [_SrcBlend] [_DstBlend], One [_DstBlend]

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            // Flat faces can interpolate the day/night lighting from their corners.
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 lighting : TEXCOORD0;
            };

            // Keep the tint in the same daylight as the neighbouring cloud models.
            Varyings Vertex(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                half3 normalWS = TransformObjectToWorldNormal(normalOS);
                Light sun = GetMainLight();
                output.lighting = SampleSH(normalWS) + LightingLambert(sun.color, sun.direction, normalWS);
                return output;
            }

            // Only the colour is lit. Mist depth controls opacity independently.
            half4 Fragment(Varyings input) : SV_Target
            {
                return half4(_BaseColor.rgb * input.lighting, _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
