// Things that give light: flames, fireflies, lightning; also rain. Added over the picture, untouched by the fog.
Shader "BustWars/Glow"
{
    Properties
    {
        [MainColor] [HDR] _BaseColor("Color", Color) = (1, 1, 1, 1)
        _Soft("Soft round dot", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Soft;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 c = _BaseColor * i.color;
                half middle = saturate(1.0 - length(i.uv * 2.0 - 1.0));
                c.a = saturate(c.a * lerp(1.0, middle * middle, _Soft));
                return c;
            }
            ENDHLSL
        }
    }
}
