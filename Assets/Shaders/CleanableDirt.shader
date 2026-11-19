// Two-layer "dirty over clean plastic" surface.
// _MaskTex (R channel, written by CleanableSurface.cs): 0 = dirty, 1 = clean. Sampled with uv2 (unique unwrap);
// _BaseMap uses uv (may be mirrored/overlapping).
Shader "DuckWash/CleanableDirt"
{
    Properties
    {
        _CleanColor ("Clean Color (tint)", Color) = (1, 0.82, 0.1, 1)
        _BaseMap ("Clean Texture", 2D) = "white" {}
        _Recolor ("Recolor (0 = tint texture, 1 = repaint in Clean Color)", Range(0, 1)) = 0
        _CleanSpecular ("Clean Specular", Range(0, 2)) = 0.9
        _CleanGloss ("Clean Gloss", Range(4, 256)) = 80
        _DirtColor ("Dirt Color", Color) = (0.36, 0.25, 0.13, 1)
        _DirtColorDark ("Dirt Color Dark", Color) = (0.16, 0.11, 0.05, 1)
        _DirtNoiseScale ("Dirt Noise Scale", Float) = 7
        _FoamEdge ("Wet Edge Brightness", Range(0, 1)) = 0.35
        _Glow ("Glow (animated)", Range(0, 1)) = 0
        _GlowColor ("Glow Color", Color) = (1, 0.95, 0.6, 1)
        [NoScaleOffset] _MaskTex ("Clean Mask (set at runtime)", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CleanColor;
                float4 _BaseMap_ST;
                half _Recolor;
                half _CleanSpecular;
                half _CleanGloss;
                half4 _DirtColor;
                half4 _DirtColorDark;
                float _DirtNoiseScale;
                half _FoamEdge;
                half _Glow;
                half4 _GlowColor;
            CBUFFER_END

            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 maskUV : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
                float2 maskUV : TEXCOORD4;
            };

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float ValueNoise(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(Hash(i + float3(0, 0, 0)), Hash(i + float3(1, 0, 0)), f.x),
                         lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                         lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float Fbm(float3 p)
            {
                return ValueNoise(p) * 0.55 + ValueNoise(p * 2.03) * 0.3 + ValueNoise(p * 4.01) * 0.15;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionOS = input.positionOS.xyz;
                output.uv = input.uv;
                output.maskUV = input.maskUV;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(input.positionWS);

                half mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.maskUV).r;
                float noise = Fbm(input.positionOS * _DirtNoiseScale);

                // Dirt erodes through the noise so edges look organic instead of a soft blur.
                half clean = smoothstep(noise * 0.6, noise * 0.6 + 0.4, mask);
                half3 dirt = lerp(_DirtColorDark.rgb, _DirtColor.rgb, noise);
                half3 texel = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(input.uv, _BaseMap)).rgb;
                // Repainting uses the texture's brightness (×1.25 so mid-yellow maps near full colour) instead of its hue.
                half luminance = saturate(dot(texel, half3(0.299, 0.587, 0.114)) * 1.25);
                half3 cleanAlbedo = lerp(texel, luminance.xxx, _Recolor) * _CleanColor.rgb;
                half3 albedo = lerp(dirt, cleanAlbedo, clean);

                Light light = GetMainLight();
                half ndotl = saturate(dot(n, light.direction));
                half3 diffuse = albedo * (light.color * ndotl + SampleSH(n));

                float3 h = normalize(light.direction + v);
                half spec = pow(saturate(dot(n, h)), _CleanGloss) * _CleanSpecular * clean;

                // Thin bright "wet" band where dirt is partially removed.
                half edge = saturate(clean * (1 - clean) * 4) * _FoamEdge;

                half3 color = diffuse + spec * light.color + edge + _GlowColor.rgb * _Glow * 0.6;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }

    // Supplies ShadowCaster / DepthOnly passes.
    FallBack "Universal Render Pipeline/Lit"
}
