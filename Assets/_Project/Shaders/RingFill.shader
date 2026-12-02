// A progress ring drawn on a quad: filled clockwise from the top up to _Fill, the rest as a faint track.
// _Fill is set per renderer (MaterialPropertyBlock), so one material serves every ring.
Shader "SushiPanic/Ring Fill"
{
    Properties
    {
        _Color("Fill", Color) = (0.36, 0.72, 0.36, 1)
        _Track("Track", Color) = (0.2, 0.16, 0.16, 0.35)
        _Fill("Fill", Range(0, 1)) = 0
        _Inner("Inner Radius", Range(0, 0.5)) = 0.38
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Track;
                half _Fill;
                half _Inner;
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

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.uv - 0.5;
                float radius = length(p);
                float edge = fwidth(radius);
                half ring = smoothstep(_Inner - edge, _Inner, radius) * (1.0 - smoothstep(0.5 - edge, 0.5, radius));

                // 0 at the top, growing clockwise to 1.
                float angle = frac(atan2(p.x, p.y) / (2.0 * PI) + 1.0);
                half4 colour = angle <= _Fill ? _Color : _Track;
                colour.a *= ring;
                return colour;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
