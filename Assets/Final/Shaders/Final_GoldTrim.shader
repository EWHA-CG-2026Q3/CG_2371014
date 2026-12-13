// 금빛 장식 셰이더 (Blinn-Phong): S19 Phong의 반사광 pow(max(0, R·V), n)을 반 벡터 H를 쓰는 Blinn-Phong으로 바꾸고,
// 장면의 점·스포트 조명(액자 위 스포트라이트, 불꽃 불빛 등)에서도 하이라이트가 생기도록 모든 조명을 더함
//   조명마다:  색 += (Base × max(0, N·L) + 반사광색 × 세기 × pow(max(0, N·H), 광택)) × 빛의 색 × 거리 감쇠
//   H = normalize(L + V): 빛 쪽과 눈 쪽의 가운데 방향
// 액자 틀과 청사초롱의 테처럼 반짝이는 금속 장식에 씀
Shader "CG/Final_GoldTrim"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.85, 0.62, 0.25, 1)
        _Ambient ("Ambient", Range(0, 1)) = 0.25
        [HDR] _SpecularColor ("Specular Color", Color) = (1, 0.92, 0.75, 1)
        _SpecularStrength ("Specular Strength", Range(0, 4)) = 1.6
        _Shininess ("Shininess", Range(1, 256)) = 48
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
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Ambient;
                float4 _SpecularColor;
                float _SpecularStrength;
                float _Shininess;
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

            // 조명 하나가 만드는 색: 확산광 + Blinn-Phong 반사광
            float3 Shade(Light light, float3 N, float3 V)
            {
                float3 L = light.direction;
                float diffuse = max(0, dot(N, L));
                float3 H = normalize(L + V);                                      // 반 벡터
                float specular = pow(max(0, dot(N, H)), _Shininess) * _SpecularStrength;
                specular *= step(0.0001, diffuse);                                // 빛을 등진 면에는 하이라이트가 없음
                float3 lightColor = light.color * light.distanceAttenuation;
                return (_BaseColor.rgb * diffuse + _SpecularColor.rgb * specular) * lightColor;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);

                float3 color = _BaseColor.rgb * _Ambient;
                color += Shade(GetMainLight(), N, V);

                // 점·스포트 조명: Forward+ 에서는 화면 칸(cluster)마다 영향을 주는 조명만 돌아봄
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = V;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, inputData.positionWS);
                    color += Shade(light, N, V);
                LIGHT_LOOP_END

                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
