Shader "DuckWash/MuddyDuckInstanced"
{
    Properties
    {
        _BaseColor ("Duck Color", Color) = (0.95, 0.78, 0.18, 1)
        _MudColor ("Mud Color", Color) = (0.28, 0.19, 0.11, 1)
        _DarkMudColor ("Wet Mud Color", Color) = (0.16, 0.11, 0.06, 1)
        _MudAmount ("Mud Coverage", Range(0, 1)) = 0.68
        _Smoothness ("Wet Sheen", Range(0, 1)) = 0.42
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _MudColor;
                half4 _DarkMudColor;
                half _MudAmount;
                half _Smoothness;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
            UNITY_INSTANCING_BUFFER_END(Props)

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0,0,0));
                float n100 = Hash31(i + float3(1,0,0));
                float n010 = Hash31(i + float3(0,1,0));
                float n110 = Hash31(i + float3(1,1,0));
                float n001 = Hash31(i + float3(0,0,1));
                float n101 = Hash31(i + float3(1,0,1));
                float n011 = Hash31(i + float3(0,1,1));
                float n111 = Hash31(i + float3(1,1,1));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);
                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs norm = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = norm.normalWS;
                OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 instCol = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Object + world-seeded 3D mud splatter so every duck shows realistic rubber-yellow peeking through wet mud!
                float3 p = IN.positionOS * 5.2 + IN.positionWS * 0.45;
                float n1 = Noise3D(p);
                float n2 = Noise3D(p * 2.4 + 7.1);
                float blotch = n1 * 0.65 + n2 * 0.35;

                // More mud settled on lower belly/crevices, letting yellow duck head/back peek through naturally
                half mudBias = saturate(_MudAmount + instCol.a * 0.22 - N.y * 0.14);
                half mudMask = smoothstep(1.0 - mudBias - 0.18, 1.0 - mudBias + 0.14, blotch);
                half wetPatch = smoothstep(0.52, 0.78, n2);
                half3 mudTone = lerp(_MudColor.rgb, _DarkMudColor.rgb, wetPatch);
                half3 albedo = lerp(instCol.rgb, mudTone, mudMask);

                // Subtle pile depth AO (deeper lower-back ducks look darker & grounded)
                half heightAO = saturate((IN.positionWS.y + 1.9) * 0.38 + 0.48);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half3 L = normalize(mainLight.direction);
                half NdotL = saturate(dot(N, L));
                half shadow = lerp(0.55, 1.0, mainLight.shadowAttenuation);

                // Blinn-Phong glossy rubber + wet mud specular highlight
                half3 H = normalize(L + V);
                half specPow = lerp(42.0, 14.0, mudMask);
                half specStrength = lerp(0.32, _Smoothness * (0.35 + wetPatch * 0.5), mudMask);
                half spec = pow(saturate(dot(N, H)), specPow) * specStrength * NdotL * shadow;

                half3 ambient = SampleSH(N) * 0.85 * heightAO;
                half3 diffuse = mainLight.color * (NdotL * shadow * 0.92 + 0.08 * heightAO);
                half3 color = albedo * (ambient + diffuse) + mainLight.color * spec;
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
