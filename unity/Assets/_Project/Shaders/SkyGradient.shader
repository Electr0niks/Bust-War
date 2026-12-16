// M6: gradient sky (GDD section 11): zenith, horizon and the void below the islands, the sun and high thin clouds. PhaseAmbience
// blends the three colors with the match phases (clear day, sunset, storm).
Shader "BustWars/SkyGradient"
{
    Properties
    {
        _TopColor("Zenith", Color) = (0.33, 0.58, 0.92, 1)
        _HorizonColor("Horizon", Color) = (0.78, 0.89, 0.98, 1)
        _BottomColor("Void below", Color) = (0.5, 0.68, 0.9, 1)
        _TopExponent("Zenith falloff", Range(0.1, 4)) = 0.8
        _BottomExponent("Void falloff", Range(0.1, 4)) = 0.6
        _Glow("Glow around the sun", Range(0, 2)) = 0.5
        _Clouds("High clouds", Range(0, 1)) = 0.55
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _TopColor;
            half4 _HorizonColor;
            half4 _BottomColor;
            half _TopExponent;
            half _BottomExponent;
            half _Glow;
            half _Clouds;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.direction = positionOS.xyz;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(c), Hash(c + float2(1, 0)), f.x), lerp(Hash(c + float2(0, 1)), Hash(c + 1), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.direction);
                float y = d.y;
                half3 c = y >= 0
                    ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(y), _TopExponent))
                    : lerp(_HorizonColor.rgb, _BottomColor.rgb, pow(saturate(-y), _BottomExponent));

                if (y > 0.02)
                {
                    float2 p = d.xz / (y + 0.12) * 1.1 + _Time.y * 0.004;
                    p.x *= 0.55; // stretched by the wind
                    float n = Noise(p) * 0.5 + Noise(p * 2.1 + 5.0) * 0.27 + Noise(p * 4.3 + 9.0) * 0.15 + Noise(p * 8.9) * 0.08;
                    float cover = smoothstep(0.5, 0.82, n) * saturate((y - 0.02) * 5.0) * _Clouds;
                    c = lerp(c, lerp(_HorizonColor.rgb, half3(1, 1, 1), 0.65 * pow(saturate(dot(_HorizonColor.rgb, half3(0.21, 0.72, 0.07))), 1.5)), cover);
                }

                float toSun = saturate(dot(d, _MainLightPosition.xyz));
                half3 light = min(_MainLightColor.rgb, 1.6);
                c += light * _Glow * (pow(toSun, 8.0) * 0.12 + pow(toSun, 90.0) * 0.35);
                c += light * smoothstep(0.9988, 0.9993, toSun) * 4.0;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
