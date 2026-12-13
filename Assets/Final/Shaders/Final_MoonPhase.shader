// 달 위상 셰이더: 태양이 달을 비추는 방향 S와 달 표면의 normal을 내적(N · S)해서 밝은 면과 그림자 면을 나눔
//   S는 보는 사람(카메라) 기준으로 만듦: 달에서 카메라로 향하는 방향 T와 그 옆(오른쪽) 방향 R을 위상 각도로 섞음
//       S = cos(위상) · T + sin(위상) · R   (위상 0° = 보름달, 90° = 반달)
//   그래서 어느 자리에서 올려다봐도 같은 위상으로 보임
//   S19 Phong:  확산광 = max(0, N · L), L은 장면의 Directional Light
//   이 셰이더:  L 대신 스크립트(Final_MoonPhase)가 넘겨 주는 태양 방향 S를 쓰고,
//               N · S가 0 근처인 경계(terminator)를 smoothstep으로 부드럽게 나누며,
//               그림자 면에도 지구빛(earthshine)을 조금 남기고, 가장자리를 어둡게 함 (limb darkening)
// 장면의 안개를 받지 않아서 먼 하늘에서도 또렷하게 보임 (중간 셰이더 CG/Mid_Moon에서 이어짐)
Shader "CG/Final_MoonPhase"
{
    Properties
    {
        _MainTex ("Surface", 2D) = "white" {}
        _Color ("Color", Color) = (1, 0.97, 0.88, 1)
        _Brightness ("Brightness", Float) = 1.4
        _PhaseAngle ("Phase Angle (deg)", Range(0, 180)) = 40
        _Terminator ("Terminator Softness", Range(0.01, 0.6)) = 0.12
        _Earthshine ("Earthshine", Range(0, 0.4)) = 0.07
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _Brightness;
                float _PhaseAngle;
                float _Terminator;
                float _Earthshine;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                output.uv         = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);
                float3 moonCenter = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                float3 T = normalize(GetCameraPositionWS() - moonCenter);  // 달에서 카메라를 보는 방향
                float3 R = normalize(cross(T, float3(0, 1, 0)));           // 카메라 화면의 오른쪽
                float phase = radians(_PhaseAngle);
                float3 S = cos(phase) * T + sin(phase) * R;                // 달에서 태양이 있는 쪽

                float ndotS = dot(N, S);                                  // 태양을 향하면 1, 옆이면 0, 등지면 −1

                // 밝은 면과 그림자 면의 경계: N·S가 −Terminator ~ +Terminator일 때 0 → 1로 이어짐
                float lit = smoothstep(-_Terminator, _Terminator, ndotS);
                float sunlight = lit * (0.55 + 0.45 * saturate(ndotS));   // 태양 정면에 가까울수록 조금 더 밝음
                float light = max(_Earthshine, sunlight);                 // 그림자 면은 지구빛만큼은 남김

                float limb = 0.65 + 0.35 * saturate(dot(N, V));           // 가장자리일수록 어둡게

                float3 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb * _Color.rgb;
                float3 earthTint = float3(0.75, 0.85, 1.0);               // 지구빛은 살짝 푸르게
                float3 color = albedo * light * lerp(earthTint, float3(1, 1, 1), lit) * _Brightness * limb;
                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
