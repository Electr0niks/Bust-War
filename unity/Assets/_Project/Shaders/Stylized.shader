// The look of the game (GDD section 11, "Rendu"): clean shapes under a soft, warm sun. Light fades gradually, shadows
// are cool, surfaces have a fine grain and reflections of their own (stone, metal, cloth), plants and cloth move in
// the wind. No textures: the grain is computed from the position. Same property names as URP Lit for the colors.
Shader "BustWars/Stylized"
{
    Properties
    {
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 0)
        _Smoothness("Smoothness", Range(0, 1)) = 0.3
        _Metallic("Metallic", Range(0, 1)) = 0
        _GrainScale("Grain per meter", Float) = 3
        _GrainAmount("Grain: color", Range(0, 1)) = 0.08
        _GrainBump("Grain: relief (m)", Range(0, 0.05)) = 0.002
        _Sway("Wind (m, weight in the mesh's uv.y)", Float) = 0
        _Ripple("Water: height of the rings (m)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half _Smoothness;
            half _Metallic;
            float _GrainScale;
            half _GrainAmount;
            half _GrainBump;
            half _Sway;
            half _Ripple;
        CBUFFER_END

        float _WindStorm; // 0 fair weather .. 1 storm, set by the game

        // Position in the world, moved by the wind. uv: x = phase, y = how freely this point moves (0 at the root).
        float3 WindPosition(float3 positionOS, float2 uv)
        {
            float3 p = TransformObjectToWorld(positionOS);
            if (_Sway > 0)
            {
                float t = _Time.y * 1.6 + uv.x * 6.28 + dot(p.xz, float2(0.35, 0.27));
                float gust = 0.65 + 0.35 * sin(_Time.y * 0.45 + dot(p.xz, float2(0.05, 0.08)));
                float2 wave = float2(sin(t) + 0.35 * sin(t * 2.7), 0.6 * cos(t * 0.83) + 0.25 * sin(t * 3.1));
                // The storm bends everything one way and shakes it.
                wave += _WindStorm * (float2(1.5, 0.6) * gust + float2(sin(t * 4.3), cos(t * 3.7)) * 0.7);
                p.xz += wave * (_Sway * gust * uv.y * uv.y);
            }
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                float3 grain : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionWS = WindPosition(v.positionOS.xyz, v.uv);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = _Sway > 0 ? v.uv : TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                // In the object's own space, in meters: the grain is stuck to things that move.
                float3 size = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
                o.grain = v.positionOS.xyz * size;
                return o;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + 1), f.x), f.y), f.z);
            }

            // Tilts the normal along the slope of a height, without any texture coordinates.
            float3 Bump(float3 n, float3 positionWS, float height)
            {
                float3 dx = ddx(positionWS), dy = ddy(positionWS);
                float3 r1 = cross(dy, n), r2 = cross(n, dx);
                float det = dot(dx, r1);
                float3 slope = sign(det) * (ddx(height) * r1 + ddy(height) * r2);
                float3 tilted = abs(det) * n - slope;
                float size = dot(tilted, tilted);
                return size > 1e-20 ? tilted / sqrt(size) : n; // seen edge-on, or too small on screen to tell
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 albedo = _BaseColor.rgb;
                float3 n = SafeNormalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float away = distance(_WorldSpaceCameraPos, i.positionWS);

                if (_Sway > 0) albedo *= lerp(0.72, 1.18, i.uv.y); // darker at the root, sunlit at the tip
                else
                {
                    albedo *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                    // Broad patches, then fine grain that fades before it can shimmer.
                    float3 g = i.grain * _GrainScale + 17.0;
                    float nearby = saturate(1.0 - away / 35.0);
                    float broad = Noise(g * 0.23);
                    float fine = 0.5;
                    UNITY_BRANCH
                    if (nearby > 0.0)
                    {
                        fine = lerp(0.5, Noise(g * 3.0) * 0.6 + Noise(g * 9.0) * 0.4, nearby);
                        if (_GrainBump > 0) n = Bump(n, i.positionWS, fine * _GrainBump * nearby);
                    }
                    albedo *= 1.0 + ((broad - 0.5) * 1.2 + (fine - 0.5)) * _GrainAmount;
                }

                if (_Ripple > 0)
                {
                    // Rings from the middle of the basin, broken by the falling water.
                    float2 w = i.grain.xz;
                    float h = sin(length(w) * 24.0 - _Time.y * 5.0) + 0.7 * sin(w.x * 17.0 + _Time.y * 3.1) * sin(w.y * 15.0 - _Time.y * 2.6);
                    n = Bump(n, i.positionWS, h * _Ripple);
                    albedo = lerp(albedo, half3(1, 1, 1), smoothstep(0.75, 1.5, h) * 0.6);
                }

                BRDFData brdf;
                half alpha = 1;
                InitializeBRDFData(albedo, _Metallic, half3(0, 0, 0), _Smoothness, alpha, brdf);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1, 1, 1, 1));
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                half lit = saturate((dot(n, sun.direction) + 0.12) / 1.12) * sun.shadowAttenuation * ao.directAmbientOcclusion;
                half3 color = (brdf.diffuse + brdf.specular * DirectBRDFSpecular(brdf, n, sun.direction, v)) * sun.color * lit;

                // Light of the sky, and its reflection, stronger at grazing angles.
                half fresnel = Pow4(1.0 - saturate(dot(n, v)));
                color += brdf.diffuse * SampleSH(n) * ao.indirectAmbientOcclusion;
                color += SampleSH(reflect(-v, n)) * EnvironmentBRDFSpecular(brdf, fresnel) * ao.indirectAmbientOcclusion;

                color += _EmissionColor.rgb;
                color = clamp(color, 0.0, 16.0); // one bad pixel would glow across the screen through the bloom
                return half4(MixFog(color, i.fogFactor), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = WindPosition(v.positionOS.xyz, v.uv);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 dir = normalize(_LightPosition - p);
                #else
                    float3 dir = _LightDirection;
                #endif
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, n, dir));
                #if UNITY_REVERSED_Z
                    c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return c;
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return TransformWorldToHClip(WindPosition(v.positionOS.xyz, v.uv));
            }

            half Frag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.positionCS = TransformWorldToHClip(WindPosition(v.positionOS.xyz, v.uv));
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n) * 0.5 + 0.5;
                    return half4(PackFloat2To888(oct), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
