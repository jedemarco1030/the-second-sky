// Port Calloway's painted bay (fractured moon, lighthouse, coastal town, clouds) drawn behind
// the 3D harbor. A port of the Godot prototype's tide.gdshader: the sea below the horizon ripples
// in horizontal bands with sparse glints while the sky stays still.
Shader "SecondSky/Backdrop"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Painting", 2D) = "white" {}
        _Scroll ("Horizontal scroll (screens)", Float) = 0
        _Scale ("Painting size (screens)", Float) = 1.2
        _Horizon ("Horizon row (painting V, top-down)", Float) = 0.330
        _HazeColor ("Horizon haze", Color) = (0.80, 0.56, 0.47, 1)
        _HazeBelow ("Haze depth into sea", Float) = 0.045
        _HazeAbove ("Haze height into sky", Float) = 0.012
        _HazeStrength ("Haze strength", Range(0, 1)) = 0.75
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Backdrop"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _Scroll;
                float _Scale;
                float _Horizon;
                half4 _HazeColor;
                float _HazeBelow;
                float _HazeAbove;
                half _HazeStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // The painting is _Scale screens tall and wide, pinned to the top of the screen
                // and scrolled sideways for parallax. Godot's UV.y runs top-down, so work in that space.
                float2 p = float2((input.uv.x - _Scroll) / _Scale, (1.0 - input.uv.y) / _Scale);
                float t = _Time.y;
                float horizonY = p.y;

                float sea = smoothstep(0.38, 0.54, p.y);
                float band = floor(p.y * 430.0);
                float wave = sin(band * 2.3 + t * 1.7 + p.x * 24.0);
                p.x += sea * (wave * 0.004 + sin(band * 0.25 + t) * 0.004);
                p.y += sea * sin(t + p.x * 40.0 + band * 0.15) * 0.002;

                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(p.x, 1.0 - p.y));
                color.rgb += sea * smoothstep(0.94, 1.0, wave) * 0.035;

                // The painting jumps from sunset sky to teal sea in a single texel, which reads as a
                // seam against the 3D harbor. Lay a band of sunset haze over the horizon so the far sea
                // dissolves into the glow, deepest at the horizon and fading into the sea below.
                float h = horizonY - _Horizon;
                float haze = h >= 0.0
                    ? 1.0 - smoothstep(0.0, _HazeBelow, h)
                    : 1.0 - smoothstep(0.0, _HazeAbove, -h);
                color.rgb = lerp(color.rgb, _HazeColor.rgb, haze * haze * _HazeStrength);
                return color;
            }
            ENDHLSL
        }
    }
}
