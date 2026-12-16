// Discreet outlines: each object darkens along its own silhouette, so players and pieces stand out without a comic
// book line. Drawn on screen from the depth texture. Works on every opaque object, runtime meshes included. Drawn on the nearer side of each edge,
// thinner and lighter far away so distant islands stay clean. Used by a Full Screen Pass renderer feature.
Shader "BustWars/Outline"
{
    Properties
    {
        _OutlineColor("Tint (alpha: strength)", Color) = (0.35, 0.3, 0.4, 0.6)
        _Thickness("Thickness (pixels)", Range(0.5, 3)) = 1
        _DepthThreshold("Depth threshold (relative)", Range(0.01, 1)) = 0.12
        _NormalThreshold("Normal threshold", Range(0.05, 1)) = 0.45
        _FadeStart("Fade start (m)", Float) = 60
        _FadeEnd("Fade end (m)", Float) = 220
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "Outline"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            half4 _OutlineColor;
            float _Thickness;
            float _DepthThreshold;
            float _NormalThreshold;
            float _FadeStart;
            float _FadeEnd;

            float EyeDepth(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    if (raw <= 0.0) return color; // sky
                #else
                    if (raw >= 1.0) return color;
                #endif

                float d = LinearEyeDepth(raw, _ZBufferParams);
                float3 n = SampleSceneNormals(uv);
                float2 px = _Thickness / _ScreenParams.xy;
                float2 offsets[4] = { float2(px.x, 0), float2(-px.x, 0), float2(0, px.y), float2(0, -px.y) };

                float depthEdge = 0;
                float normalEdge = 0;
                [unroll]
                for (int k = 0; k < 4; k++)
                {
                    float2 o = uv + offsets[k];
                    // Only the nearer surface gets the line: a neighbor further away means a silhouette here.
                    depthEdge = max(depthEdge, (EyeDepth(o) - d) / d);
                    normalEdge = max(normalEdge, 1.0 - dot(n, SampleSceneNormals(o)));
                }

                float edge = max(step(_DepthThreshold, depthEdge), step(_NormalThreshold, normalEdge));
                edge *= 1.0 - saturate((d - _FadeStart) / max(1.0, _FadeEnd - _FadeStart));
                return half4(color.rgb * lerp(1, _OutlineColor.rgb, edge * _OutlineColor.a), color.a);
            }
            ENDHLSL
        }
    }
}
