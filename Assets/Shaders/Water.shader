// Simple animated transparent water surface. Ripples are computed in world XZ so any mesh size/scale works;
// _RippleCenter is the world XZ point the rings spread from (the duck).
Shader "DuckWash/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.55, 0.85, 1, 0.55)
        _DeepColor ("Deep Color", Color) = (0.2, 0.55, 0.9, 0.7)
        _RippleScale ("Ripple Scale", Float) = 28
        _RippleSpeed ("Ripple Speed", Float) = 2.5
        _Highlight ("Highlight", Range(0, 1)) = 0.5
        _RippleCenter ("Ripple Center (world XZ)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _RippleScale;
                float _RippleSpeed;
                half _Highlight;
                float4 _RippleCenter;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 xz : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.xz = TransformObjectToWorld(input.positionOS.xyz).xz - _RippleCenter.xy;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _RippleSpeed;
                float r = length(input.xz);
                float rings = sin(r * _RippleScale - t) * 0.5 + 0.5;
                float waves = sin(input.xz.x * 14 + t * 0.7) * sin(input.xz.y * 11 - t * 0.6) * 0.5 + 0.5;
                float h = saturate(rings * 0.35 + waves * 0.65);

                half4 color = lerp(_DeepColor, _ShallowColor, h);
                color.rgb += pow(h, 6) * _Highlight;
                return color;
            }
            ENDHLSL
        }
    }
}
