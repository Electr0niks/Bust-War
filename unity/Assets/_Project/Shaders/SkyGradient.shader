// M6: flat gradient sky (GDD section 11): zenith, horizon and the void below the islands. PhaseAmbience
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

            half4 Frag(Varyings i) : SV_Target
            {
                float y = normalize(i.direction).y;
                half3 c = y >= 0
                    ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(y), _TopExponent))
                    : lerp(_HorizonColor.rgb, _BottomColor.rgb, pow(saturate(-y), _BottomExponent));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
