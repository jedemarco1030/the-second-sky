// Harbor sea: a gentle swell, colour that deepens with water depth, a sun glint on rippled
// normals, and soft foam where the water meets walls, rocks and pilings (scene depth).
Shader "SecondSky/Water"
{
    Properties
    {
        _Shallow ("Shallow colour", Color) = (0.32, 0.72, 0.72, 0.55)
        _Deep ("Deep colour", Color) = (0.07, 0.24, 0.38, 0.92)
        _Foam ("Foam colour", Color) = (0.98, 0.93, 0.88, 1)
        _DepthRange ("Depth to deep (m)", Float) = 2.2
        _FoamWidth ("Foam width (m)", Float) = 0.35
        _Swell ("Swell height (m)", Float) = 0.05
        _Glint ("Sun glint", Float) = 2.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow;
                half4 _Deep;
                half4 _Foam;
                float _DepthRange;
                float _FoamWidth;
                float _Swell;
                half _Glint;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screen : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            float Height(float2 p, float t)
            {
                return sin(p.x * 0.9 + t * 1.1) * 0.5 + sin(p.y * 1.3 - t * 0.8 + p.x * 0.4) * 0.35 +
                       sin((p.x + p.y) * 2.4 + t * 1.9) * 0.15;
            }

            float3 Ripple(float2 p, float t)
            {
                const float e = 0.05;
                float h = Height(p * 3.1, t * 1.7) * 0.6 + Height(p * 7.3 + 4.1, t * 2.6) * 0.4;
                float hx = Height((p + float2(e, 0)) * 3.1, t * 1.7) * 0.6 + Height((p + float2(e, 0)) * 7.3 + 4.1, t * 2.6) * 0.4;
                float hz = Height((p + float2(0, e)) * 3.1, t * 1.7) * 0.6 + Height((p + float2(0, e)) * 7.3 + 4.1, t * 2.6) * 0.4;
                return normalize(float3(-(hx - h) / e * 0.06, 1, -(hz - h) / e * 0.06));
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                ws.y += Height(ws.xz, _Time.y) * _Swell;
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.screen = ComputeScreenPos(o.positionCS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float EyeDepth(float raw)
            {
                if (unity_OrthoParams.w > 0.5)
                {
                    #if UNITY_REVERSED_Z
                        raw = 1.0 - raw;
                    #endif
                    return lerp(_ProjectionParams.y, _ProjectionParams.z, raw);
                }
                return LinearEyeDepth(raw, _ZBufferParams);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float scene = EyeDepth(SampleSceneDepth(uv));
                float surface = -TransformWorldToView(i.positionWS).z;
                float depth = max(scene - surface, 0);

                float3 n = Ripple(i.positionWS.xz, _Time.y);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));

                half deep = saturate(depth / _DepthRange);
                half4 water = lerp(_Shallow, _Deep, deep);
                half fresnel = pow(1 - saturate(dot(n, view)), 4);
                half3 sky = SampleSH(n);
                half3 color = water.rgb * (0.55 + 0.45 * sun.shadowAttenuation) * (sky * 0.6 + sun.color * 0.4);
                color = lerp(color, sky * 1.1, fresnel * 0.5);

                float3 h = normalize(sun.direction + view);
                color += sun.color * pow(saturate(dot(n, h)), 220) * _Glint * sun.shadowAttenuation;

                float band = depth / _FoamWidth;
                float lace = sin(band * 9 - _Time.y * 2.2 + n.x * 40) * 0.5 + 0.5;
                half foam = saturate(1 - band) * smoothstep(0.25, 0.75, lace + (1 - band) * 0.6);
                color = lerp(color, _Foam.rgb * (sky * 0.5 + sun.color * 0.6), foam);
                half alpha = saturate(max(water.a, foam) + fresnel * 0.2);

                color = MixFog(color, i.fog);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
