// Bakes two layers of procedural cloud shade into the sun's world-anchored URP cookie (CR-0027).
Shader "Hidden/CityBuilder/CloudShadowMask"
{
    Properties
    {
        _GroundOrigin ("Ground origin", Vector) = (0, 0, 0, 0)
        _GroundAcross ("Ground span along light right", Vector) = (1, 0, 0, 0)
        _GroundUp ("Ground span along light up", Vector) = (0, 1, 0, 0)
        _Drift ("Layer offsets in noise cells", Vector) = (0, 0, 0, 0)
        _Strength ("Maximum direct light attenuation", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Mask
            #include "UnityCG.cginc"

            // Ground coordinates represented by (0, 0) in the directional cookie.
            float2 _GroundOrigin;
            // Difference in ground coordinates across the cookie's U axis.
            float2 _GroundAcross;
            // Difference in ground coordinates across the cookie's V axis.
            float2 _GroundUp;
            // Slow (XY) and fast (ZW) offsets in noise cells.
            float4 _Drift;
            // Fraction of direct sunlight that dense shade removes.
            float _Strength;

            // Hash integer noise cells, wrapping at the same 16-cell period as CloudShadowModel.
            float CellValue(float2 cell, float seed)
            {
                float2 wrapped = cell - floor(cell / 16.0) * 16.0;
                float3 hash = frac(float3(wrapped.xyx) * 0.1031 + seed);
                hash += dot(hash, hash.yzx + 33.33);
                return frac((hash.x + hash.y) * hash.z);
            }

            // Smooth interpolation joins neighboring noise cells and wraps their edges.
            float Noise(float2 noisePosition, float seed)
            {
                float2 cell = floor(noisePosition);
                float2 weight = frac(noisePosition);
                weight = weight * weight * (3.0 - 2.0 * weight);
                float low = lerp(CellValue(cell, seed), CellValue(cell + float2(1.0, 0.0), seed), weight.x);
                float high = lerp(CellValue(cell + float2(0.0, 1.0), seed), CellValue(cell + 1.0, seed), weight.x);
                return lerp(low, high, weight.y);
            }

            // Combines large shapes with a finer octave for irregular silhouettes and soft edges.
            float Patches(float2 noisePosition, float seed)
            {
                return lerp(Noise(noisePosition, seed), Noise(noisePosition * 2.0, seed + 0.31), 0.22);
            }

            // Return a linear, grayscale multiplier for direct sunlight.
            float4 Mask(v2f_img input) : SV_Target
            {
                float2 ground = _GroundOrigin + _GroundAcross * input.uv.x + _GroundUp * input.uv.y;
                float broad = smoothstep(0.48, 0.75, Patches(ground / 8.0 - _Drift.xy, 0.07));
                float scattered = smoothstep(0.53, 0.80, Patches(ground / 7.0 - _Drift.zw, 0.57));
                float sunlight = 1.0 - _Strength * max(broad, scattered * 0.8);
                return float4(sunlight, sunlight, sunlight, 1.0);
            }
            ENDHLSL
        }
    }
}
