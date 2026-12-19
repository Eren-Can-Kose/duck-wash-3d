// Photorealistic URP Bathwater:
// - True screen-space refraction (_CameraOpaqueTexture) with neighborhood depth-guard (zero outline bleed!)
// - Physical Beer-Lambert depth absorption (_CameraDepthTexture) revealing the submerged porcelain tub, drain & ribs
// - Smooth chromatic optical wave-convergence caustics projected onto the submerged tub floor
// - 6-octave gravity + capillary micro-ripples, floating duck rings & dynamic splash impacts
// - Physical Schlick Fresnel (IOR 1.333) blending real ReflectionProbe + skylight/window reflections & GGX glints
Shader "DuckWash/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Tint", Color) = (0.86, 0.96, 0.98, 0.20)
        _DeepColor ("Deep Tint", Color) = (0.36, 0.72, 0.82, 0.58)
        _RippleScale ("Ripple Scale", Float) = 16
        _RippleSpeed ("Ripple Speed", Float) = 1.35
        _Highlight ("Specular Strength", Range(0, 1)) = 0.90
        _RippleCenter ("Ripple Center (world XZ)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "RealisticWater"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _RippleScale;
                float _RippleSpeed;
                half _Highlight;
                float4 _RippleCenter;
            CBUFFER_END

            float _WaterSplashTime;
            float _WaterSplashStrength;
            float4 _WaterSplashPos;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float eyeDepth : TEXCOORD2;
            };

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = frac(sin(dot(i, float2(127.1, 311.7))) * 43758.5453);
                float b = frac(sin(dot(i + float2(1, 0), float2(127.1, 311.7))) * 43758.5453);
                float c = frac(sin(dot(i + float2(0, 1), float2(127.1, 311.7))) * 43758.5453);
                float d = frac(sin(dot(i + float2(1, 1), float2(127.1, 311.7))) * 43758.5453);
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float WaveHeight(float2 p, float t)
            {
                float w1 = sin(dot(p, float2(3.1, 1.8)) + t * 0.95) * 0.28;
                float w2 = sin(dot(p, float2(-2.4, 3.6)) - t * 0.80 + 1.4) * 0.24;
                float w3 = sin(dot(p, float2(6.8, -5.1)) + t * 1.48 + 2.3) * 0.16;
                float w4 = sin(dot(p, float2(-7.4, -4.2)) - t * 1.70 + 0.7) * 0.13;
                float w5 = sin(dot(p, float2(14.8, 10.6)) + t * 2.45 + 1.1) * 0.060;
                float w6 = sin(dot(p, float2(-12.5, 16.2)) - t * 2.75 + 3.4) * 0.050;

                float2 dDuck = p - _RippleCenter.xy;
                float rDuck = length(dDuck);
                float duckRing = sin(rDuck * _RippleScale - t * 2.4) * exp(-rDuck * 2.0) * 0.28;

                float splash = 0.0;
                float age = _Time.y - _WaterSplashTime;
                if (age > 0.0 && age < 2.4 && _WaterSplashStrength > 0.001)
                {
                    float rSplash = length(p - _WaterSplashPos.xy);
                    float front = age * 1.55;
                    float band = exp(-pow((rSplash - front) * 4.2, 2.0));
                    float fade = exp(-age * 1.65) * _WaterSplashStrength;
                    splash = sin((rSplash - front) * 28.0) * band * fade * 0.78;
                }

                return (w1 + w2 + w3 + w4 + w5 + w6 + duckRing + splash) * 0.025;
            }

            float OpticalCausticSample(float2 uv, float t)
            {
                float2 p = uv * 4.8;
                float2 warp = float2(
                    sin(p.y * 1.4 + t * 0.75) + 0.45 * cos(p.x * 0.95 - t * 0.58),
                    cos(p.x * 1.3 - t * 0.66) + 0.45 * sin(p.y * 1.15 + t * 0.52));
                float2 q1 = p + warp * 0.58;
                float band1 = abs(sin(q1.x + sin(q1.y + t * 0.48)) * cos(q1.y - cos(q1.x - t * 0.40)));
                float c1 = pow(saturate(1.0 - band1 * 2.5), 5.5);

                float2 q2 = p * 1.42 - warp.yx * 0.50 + float2(t * 0.24, -t * 0.19);
                float band2 = abs(sin(q2.x * 1.15 - cos(q2.y)) * sin(q2.y * 1.15 + sin(q2.x)));
                float c2 = pow(saturate(1.0 - band2 * 2.6), 6.0);

                return saturate(c1 * 0.72 + c2 * 0.62);
            }

            float GGXSpecular(float3 N, float3 V, float3 L, float roughness)
            {
                float3 H = normalize(L + V);
                float NdotH = saturate(dot(N, H));
                float NdotL = saturate(dot(N, L));
                float a = roughness * roughness;
                float a2 = a * a;
                float denom = (NdotH * NdotH) * (a2 - 1.0) + 1.0;
                float D = a2 / (3.14159265 * denom * denom + 1e-5);
                return D * NdotL * 0.25;
            }

            half3 ArchitecturalReflectionBoost(float3 R)
            {
                float skyUp = smoothstep(0.18, 0.72, R.y);
                float windowForward = smoothstep(0.30, 0.86, R.z) * smoothstep(0.02, 0.45, R.y);
                float mullion = smoothstep(0.04, 0.10, abs(frac(R.x * 1.6 + 0.5) - 0.5));
                half3 warmWall = half3(0.42, 0.46, 0.48);
                half3 daylightSky = half3(0.96, 0.99, 1.04) * lerp(0.76, 1.0, mullion);
                half3 sunlitWindow = half3(1.18, 1.14, 1.06) * windowForward * mullion;
                return lerp(warmWall, daylightSky, skyUp) + sunlitWindow * 0.42;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _RippleSpeed;
                float edgePin = smoothstep(0.0, 0.07, min(min(input.uv.x, 1.0 - input.uv.x), min(input.uv.y, 1.0 - input.uv.y)));
                worldPos.y += WaveHeight(worldPos.xz, t) * 0.45 * edgePin;

                output.worldPos = worldPos;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.uv = input.uv;
                output.eyeDepth = -TransformWorldToView(worldPos).z;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _RippleSpeed;
                float2 p = input.worldPos.xz;

                const float eps = 0.008;
                float hC = WaveHeight(p, t);
                float hX = WaveHeight(p + float2(eps, 0.0), t);
                float hZ = WaveHeight(p + float2(0.0, eps), t);
                float3 normalWS = normalize(float3(-(hX - hC) / eps * 2.15, 1.0, -(hZ - hC) / eps * 2.15));

                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.worldPos));
                float NdotV = saturate(dot(normalWS, viewDirWS));

                // ── 1. True Metric Depth & Neighborhood-Guarded Screen-Space Refraction ──
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float rawSceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float rawWaterDepth = max(0.0, rawSceneDepth - input.eyeDepth);

                float refractStrength = smoothstep(0.08, 0.30, rawWaterDepth) * 0.030;
                float2 refractOffset = normalWS.xz * refractStrength;
                float2 refractUV = clamp(screenUV + refractOffset, float2(0.002, 0.002), float2(0.998, 0.998));

                // Sample neighbor depths around refractUV so duck hull edges NEVER leak dark pixels into water!
                float d0 = LinearEyeDepth(SampleSceneDepth(refractUV), _ZBufferParams) - input.eyeDepth;
                float dL = LinearEyeDepth(SampleSceneDepth(clamp(refractUV + float2(-0.006, 0.0), 0.002, 0.998)), _ZBufferParams) - input.eyeDepth;
                float dR = LinearEyeDepth(SampleSceneDepth(clamp(refractUV + float2(0.006, 0.0), 0.002, 0.998)), _ZBufferParams) - input.eyeDepth;
                float dU = LinearEyeDepth(SampleSceneDepth(clamp(refractUV + float2(0.0, 0.006), 0.002, 0.998)), _ZBufferParams) - input.eyeDepth;
                float dD = LinearEyeDepth(SampleSceneDepth(clamp(refractUV + float2(0.0, -0.006), 0.002, 0.998)), _ZBufferParams) - input.eyeDepth;
                float minNbrDepth = min(d0, min(min(dL, dR), min(dU, dD)));
                float waterDepth = d0;
                if (minNbrDepth < 0.035)
                {
                    refractUV = screenUV;
                    refractOffset = float2(0.0, 0.0);
                    waterDepth = rawWaterDepth;
                }
                waterDepth = max(0.0, waterDepth);

                // Clean opaque refraction without dispersion edge halos near shallow objects
                float dispScale = smoothstep(0.20, 0.44, waterDepth) * 0.030;
                half sceneR = SampleSceneColor(clamp(refractUV + refractOffset * dispScale, float2(0.002, 0.002), float2(0.998, 0.998))).r;
                half sceneG = SampleSceneColor(refractUV).g;
                half sceneB = SampleSceneColor(clamp(refractUV - refractOffset * dispScale, float2(0.002, 0.002), float2(0.998, 0.998))).b;
                half3 underwaterColor = half3(sceneR, sceneG, sceneB);
                float hullGuard = smoothstep(0.008, 0.055, rawWaterDepth);
                underwaterColor = lerp(lerp(half3(0.78, 0.88, 0.92), _ShallowColor.rgb, 0.42), underwaterColor, hullGuard);

                // ── 2. Physical Beer-Lambert Depth Absorption + Cosmetic Water Tint ──
                float depthClamped = min(waterDepth, 1.8);
                half3 customTint = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(depthClamped * 0.95));
                half3 absorption = lerp(half3(1.18, 0.36, 0.22), (1.0 - customTint) * 1.9 + half3(0.14, 0.08, 0.06), 0.50);
                half3 transmittance = exp(-depthClamped * absorption * 0.98);

                half3 deepScatter = customTint * 0.56;
                half3 refractedWater = underwaterColor * transmittance + deepScatter * (1.0 - transmittance) * 0.28;

                float rDuck = length(p - _RippleCenter.xy);
                float duckShadow = 1.0 - exp(-rDuck * rDuck * 4.6) * 0.30;
                refractedWater *= duckShadow;

                // ── 3. Crisp Chromatic Optical Caustics on Submerged Porcelain Bottom ──
                float causticFade = smoothstep(0.04, 0.24, waterDepth) * exp(-waterDepth * 0.38) * duckShadow;
                float2 cBase = p + normalWS.xz * (0.18 + depthClamped * 0.28);
                half cR = OpticalCausticSample(cBase + float2(0.015, 0.007), t * 0.84);
                half cG = OpticalCausticSample(cBase, t * 0.84);
                half cB = OpticalCausticSample(cBase - float2(0.015, 0.007), t * 0.84);
                half3 caustics = half3(cR, cG, cB) * causticFade * 0.36;
                refractedWater += caustics * lerp(half3(1.0, 0.98, 0.94), _ShallowColor.rgb, 0.20);

                // ── 4. Physical Schlick Fresnel + Probe & Skylight Liquid Reflection ──
                float fresnel = 0.03 + 0.97 * pow(1.0 - NdotV, 4.4);
                float3 reflectDir = reflect(-viewDirWS, normalWS);
                half3 probeReflect = GlossyEnvironmentReflection(reflectDir, 0.02, 1.0);
                half3 archReflect = ArchitecturalReflectionBoost(reflectDir);
                half3 envReflect = lerp(probeReflect, archReflect, 0.52);

                // ── 5. Pin-Sharp GGX Liquid Highlights ──
                Light mainLight = GetMainLight();
                float3 sunDir = normalize(mainLight.direction);
                float3 windowLightDir = normalize(float3(0.08, 0.72, 0.69));
                float3 sconceL = normalize(float3(-4.1, 1.35, 3.2) - input.worldPos);
                float3 sconceR = normalize(float3(4.1, 1.35, 3.2) - input.worldPos);

                float crispGlint = GGXSpecular(normalWS, viewDirWS, windowLightDir, 0.038) * 0.48
                                 + GGXSpecular(normalWS, viewDirWS, sunDir, 0.055) * 0.45;
                float broadWetSheen = GGXSpecular(normalWS, viewDirWS, windowLightDir, 0.16) * 0.14;
                float sconceGlint = (GGXSpecular(normalWS, viewDirWS, sconceL, 0.09)
                                   + GGXSpecular(normalWS, viewDirWS, sconceR, 0.09)) * 0.22;

                half3 specular = (mainLight.color * (crispGlint + broadWetSheen) + half3(1.0, 0.90, 0.74) * sconceGlint) * _Highlight;

                // ── 6. Delicate Porcelain Contact Meniscus + Splash Micro-Foam ──
                float meniscus = smoothstep(0.045, 0.004, rawWaterDepth) * (0.28 + 0.45 * fresnel);

                float foamNoise = ValueNoise(p * 18.0 + float2(t * 0.28, -t * 0.22)) * 0.65
                                + ValueNoise(p * 38.0 - float2(t * 0.35, t * 0.25)) * 0.35;
                float splashFoam = 0.0;
                float splashAge = _Time.y - _WaterSplashTime;
                if (splashAge > 0.0 && splashAge < 1.5 && _WaterSplashStrength > 0.001)
                {
                    float rS = length(p - _WaterSplashPos.xy);
                    float ring = exp(-pow((rS - splashAge * 1.25) * 5.0, 2.0));
                    splashFoam = ring * exp(-splashAge * 2.2) * _WaterSplashStrength * smoothstep(0.28, 0.78, foamNoise);
                }

                half3 finalRGB = lerp(refractedWater, envReflect, saturate(fresnel * 0.86));
                finalRGB += specular + half3(0.97, 0.99, 1.0) * meniscus * 0.34;
                finalRGB = lerp(finalRGB, half3(0.98, 0.99, 1.0), saturate(splashFoam * 0.82));

                float edgeAlpha = smoothstep(0.0, 0.022, rawWaterDepth);
                float finalAlpha = saturate(max(edgeAlpha, saturate(splashFoam + meniscus)));
                return half4(finalRGB, finalAlpha);
            }
            ENDHLSL
        }
    }
}
