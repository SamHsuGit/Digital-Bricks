Shader "Minecraft/Blocks" {
    Properties {
        _MainTex ("Block Texture Atlas", 2D) = "white" {}
        _Smoothness ("Reflectivity / Smoothness", Range(0.0, 1.0)) = 0.5
        _ReflectionStrength ("SSR Reflection Strength", Range(0.0, 1.0)) = 0.5
        _SpecularStrength ("Direct Light Specular Strength", Range(0.0, 2.0)) = 1.0
    }

    SubShader {
        Tags {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }
        LOD 100

        // ------------------------------------------------------------------
        // Pass 1: Main Forward Pass (Voxel Shade + Direct Specular + SSR)
        // ------------------------------------------------------------------
        Pass {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vertFunction
            #pragma fragment fragFunction
            #pragma target 3.0

            // Keywords for SSR, Shadows, and Additional Lights (Point/Spot)
            #pragma multi_compile_fragment _ _SCREEN_SPACE_REFLECTION
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _FORWARD_PLUS


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Smoothness;
                half _ReflectionStrength;
                half _SpecularStrength;
            CBUFFER_END

            float GlobalLightLevel;
            float minGlobalLightLevel;
            float maxGlobalLightLevel;

            Varyings vertFunction(Attributes v) {
                Varyings o;
                VertexPositionInputs posInputs = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(v.normalOS);

                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS   = normInputs.normalWS;
                o.uv         = TRANSFORM_TEX(v.uv, _MainTex);
                o.color      = v.color;
                return o;
            }

            half4 fragFunction(Varyings i) : SV_Target {
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(col.a - 0.99);

                // 1. Original voxel lighting math
                float shade = (maxGlobalLightLevel - minGlobalLightLevel) * GlobalLightLevel + minGlobalLightLevel;
                shade *= i.color.a;
                shade = clamp(1.0 - shade, minGlobalLightLevel, maxGlobalLightLevel);
                col.rgb = lerp(col.rgb, half3(0, 0, 0), shade);

                half3 normalWS = normalize(i.normalWS);
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half perceptualRoughness = 1.0 - _Smoothness;

                // Setup minimal BRDF data for URP's direct specular helper
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);

                BRDFData brdfData;
                half alpha = 1.0;
                // Dielectric specular (~0.04 reflectance) + smoothness
                InitializeBRDFData(col.rgb, 0.0, half3(0.04, 0.04, 0.04), _Smoothness, alpha, brdfData);

                // 2. Direct Specular from Main Directional Light (Sun/Moon)
                Light mainLight = GetMainLight(inputData.shadowCoord);
                half3 directSpecular = DirectBRDFSpecular(brdfData, normalWS, mainLight.direction, viewDirWS)
                                     * mainLight.color * mainLight.distanceAttenuation * mainLight.shadowAttenuation;

                // 3. Direct Specular from Additional Lights (Torches / Point / Spot Lights)
                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light light = GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1));
                        directSpecular += DirectBRDFSpecular(brdfData, normalWS, light.direction, viewDirWS)
                                        * light.color * light.distanceAttenuation * light.shadowAttenuation;
                    LIGHT_LOOP_END
                #endif

                col.rgb += directSpecular * _SpecularStrength;

                // 4. Environment Reflections (Probes + Skybox + SSR if active)
                half3 reflDirWS = reflect(-viewDirWS, normalWS);
                float2 screenUV = GetNormalizedScreenSpaceUV(i.positionCS);

                half3 reflection = GlossyEnvironmentReflection(
                    reflDirWS, i.positionWS, perceptualRoughness, 1.0, screenUV
                );

                half fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), 4.0);
                col.rgb += reflection * _Smoothness * _ReflectionStrength * (0.25 + 0.75 * fresnel);


                return col;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Pass 2: DepthNormals Pass (Required for URP SSR)
        // ------------------------------------------------------------------
        Pass {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma target 3.0

            #pragma multi_compile _ _WRITE_SMOOTHNESS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Smoothness;
                half _ReflectionStrength;
                half _SpecularStrength;
            CBUFFER_END

            Varyings DepthNormalsVert(Attributes v) {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS   = TransformObjectToWorldNormal(v.normalOS);
                o.uv         = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 DepthNormalsFrag(Varyings i) : SV_Target {
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(col.a - 0.99);

                half4 outNormalWS = half4(PackNormalWSToTexture(NormalizeNormalPerPixel(i.normalWS)), 0.0);
                #if defined(_WRITE_SMOOTHNESS)
                    outNormalWS.a = _Smoothness;
                #endif
                return outNormalWS;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Pass 3: ShadowCaster Pass (Prevents sunlight/specular leaking underground)
        // ------------------------------------------------------------------
        Pass {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Smoothness;
                half _ReflectionStrength;
                half _SpecularStrength;
            CBUFFER_END

            float3 _LightDirection;

            Varyings ShadowPassVertex(Attributes input) {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                // Apply standard URP shadow bias to prevent shadow acne
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target {
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                clip(col.a - 0.99);
                return 0;
            }
            ENDHLSL
        }
    }
}
