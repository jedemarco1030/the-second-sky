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

                float sea = smoothstep(0.38, 0.54, p.y);
                float band = floor(p.y * 430.0);
                float wave = sin(band * 2.3 + t * 1.7 + p.x * 24.0);
                p.x += sea * (wave * 0.004 + sin(band * 0.25 + t) * 0.004);
                p.y += sea * sin(t + p.x * 40.0 + band * 0.15) * 0.002;

                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(p.x, 1.0 - p.y));
                color.rgb += sea * smoothstep(0.94, 1.0, wave) * 0.035;
                return color;
            }
            ENDHLSL
        }
    }
}
