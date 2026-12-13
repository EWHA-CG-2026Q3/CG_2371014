// 한지 풍등 셰이더: S19 Phong의 확산광 max(0, N · L)을 Half-Lambert로 바꾸고, 한지를 뚫고 나오는 빛(투과광)과 속 불꽃이 비치는 빛을 더함
//   S19/S20 Phong:  색 = Base × (주변광 + max(0, N·L) × 빛의 색) + 반사광
//   이 셰이더:      색 = Base × (주변광 + HalfLambert × 빛의 색)        ← 확산광을 부드럽게 (어두운 면도 한지처럼 은은히 밝음)
//                      + Base × 빛의 색 × 투과광                       ← 달빛이 한지 뒤에서 비칠 때 얇은 종이가 빛남
//                      + 불꽃색 × Base × 속 불빛                       ← 풍등 속 불꽃이 비쳐 보이는 빛
// 한지는 반짝이지 않으므로 반사광(specular)은 뺌
Shader "CG/Final_PaperLantern"
{
    Properties
    {
        _BaseColor ("Paper Color", Color) = (1, 0.86, 0.62, 1)
        _Ambient ("Ambient", Range(0, 1)) = 0.15
        [HDR] _GlowColor ("Flame Glow Color", Color) = (1, 0.55, 0.2, 1)
        _GlowIntensity ("Flame Glow Intensity", Range(0, 4)) = 1.4
        _GlowPower ("Glow Power", Range(0.2, 4)) = 1.2
        _Translucency ("Translucency", Range(0, 2)) = 0.8
        _TransDistortion ("Translucency Distortion", Range(0, 1)) = 0.3
        _TransPower ("Translucency Power", Range(1, 8)) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Ambient;
                float4 _GlowColor;
                float _GlowIntensity;
                float _GlowPower;
                float _Translucency;
                float _TransDistortion;
                float _TransPower;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                float3 L = mainLight.direction;                                       // 빛이 있는 쪽
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);       // 카메라가 있는 쪽

                // 1) Half-Lambert: N·L(−1 ~ 1)을 0.5배 하고 0.5를 더해 0 ~ 1로 펴고 제곱함
                //    빛을 등진 면도 0이 되지 않고 부드럽게 이어짐 (Phong의 max(0, N·L)은 등진 면이 딱 0)
                float halfLambert = dot(N, L) * 0.5 + 0.5;
                halfLambert *= halfLambert;

                // 2) 투과광: 빛이 종이를 뚫고 눈 쪽으로 나오는 양
                //    빛 방향 L을 법선 N 쪽으로 조금 비틀고(Distortion), 눈의 반대 방향(−V)과 얼마나 마주 보는지 봄
                float3 H = normalize(L + N * _TransDistortion);
                float transmission = pow(saturate(dot(V, -H)), _TransPower) * _Translucency;

                // 3) 속 불꽃 빛: 눈을 정면으로 보는 면일수록 불꽃이 비쳐 밝고, 가장자리로 갈수록 어두워짐
                float facing = pow(saturate(dot(N, V)), _GlowPower);
                float3 glow = _GlowColor.rgb * _GlowIntensity * (0.35 + 0.65 * facing);

                float3 paper = _BaseColor.rgb;
                float3 color = paper * (_Ambient + halfLambert * mainLight.color)
                             + paper * mainLight.color * transmission
                             + paper * glow;
                return float4(color, 1);
            }
            ENDHLSL
        }

        // 깊이만 기록하는 Pass: 이게 없으면 풍등이 Depth 텍스처에 나타나지 않아서,
        // 풍등 뒤쪽 바닥에 놓인 데칼이나 피사계 심도 같은 깊이를 읽는 효과가 풍등을 무시함
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct DepthAttributes { float3 positionOS : POSITION; };
            struct DepthVaryings { float4 positionCS : SV_POSITION; };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                return output;
            }

            half DepthFrag(DepthVaryings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
