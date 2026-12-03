Shader "RestaurantChaos/TutorialPath"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.88, 0.3, 1)
        _Spacing ("Arrow Spacing", Float) = 0.9
        _Speed ("Flow Speed", Float) = 1.6
        _Sharpness ("Arrow Angle", Float) = 0.35
        _PulseSpeed ("Pulse Speed", Float) = 5
        _HiddenAlpha ("Alpha Behind Walls", Range(0, 1)) = 0.4
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Spacing;
            float _Speed;
            float _Sharpness;
            float _PulseSpeed;
            float _HiddenAlpha;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.uv = input.uv;
            return output;
        }

        half4 Draw(float2 uv)
        {
            float side = abs(uv.y - 0.5) * 2.0;
            float phase = frac((uv.x + side * _Sharpness - _Time.y * _Speed) / _Spacing);
            float arrow = smoothstep(0.0, 0.02, phase) * (1.0 - smoothstep(0.45, 0.47, phase));
            float edge = 1.0 - smoothstep(0.92, 0.96, side);
            float pulse = 0.75 + 0.25 * sin(_Time.y * _PulseSpeed);
            float alpha = arrow * edge * pulse * _Color.a;

            return half4(_Color.rgb, alpha);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            half4 Fragment(Varyings input) : SV_Target
            {
                return Draw(input.uv);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZTest Greater

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 color = Draw(input.uv);
                color.a *= _HiddenAlpha;
                return color;
            }
            ENDHLSL
        }
    }
}
