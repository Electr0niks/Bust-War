// Drawn hit effects: solid chips and puffs of smoke (lit), or flat stars, rings and sparks (unlit, can fade).
// The color comes from each particle.
Shader "BustWars/Fx"
{
    Properties
    {
        _Lit("Lit by the sun", Range(0, 1)) = 1
        [Enum(Off, 0, On, 1)] _ZWrite("Solid (writes depth)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite [_ZWrite]
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Lit;
                half _ZWrite;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half3 normalWS : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                Light sun = GetMainLight();
                // Soft wrapped light: small things stay readable on their dark side.
                half3 light = SampleSH(n) + sun.color * saturate(dot(n, sun.direction) * 0.6 + 0.4) * 0.8;
                half3 c = i.color.rgb * lerp(half3(1, 1, 1), light, _Lit);
                return half4(MixFog(c, i.fog), i.color.a);
            }
            ENDHLSL
        }
    }
}
