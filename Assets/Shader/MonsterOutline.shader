// 윤곽선: 화면에 보이는 바깥 테두리만 그림 (몸 안쪽의 팔·다리 경계선은 안 그림).
// 1패스(마스크): 원래 몸 모양을 스텐실에 표시만 함(색 없음).
// 2패스(테두리): 몸을 법선 방향으로 부풀린 뒤, 스텐실 표시가 없는 곳(= 몸 바깥 띠)에만 색을 칠함.
// URP는 한 오브젝트에서 SRPDefaultUnlit 패스를 UniversalForward 패스보다 먼저 그려서 1→2 순서가 보장됨.
// _FillHeight(월드 Y)보다 높은 테두리는 잘라서 아래→위로 차오르게 함. 값은 MonsterOutline.cs가 렌더러마다 넣음.
// _StencilRef는 캐릭터 종류마다 다른 비트(늑대 64, 플레이어 128)를 써서 서로의 테두리를 가리지 않게 함
Shader "MetroEscape/MonsterOutline"
{
    Properties
    {
        _OutlineColor ("Color", Color) = (1, 1, 1, 0.6)
        _Width ("Width (world)", Float) = 0.3
        _FillHeight ("Fill Height (world Y)", Float) = -10000
        _StencilRef ("Stencil Bit", Int) = 64
    }
    SubShader
    {
        // 몸보다 한 칸 먼저(Transparent-1). 늑대 몸은 Transparent라 깊이를 안 남겨서, 나중에 그리면 몸 위를 덮음
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-1" "RenderType" = "Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _OutlineColor;
            float _Width;
            float _FillHeight;
            int   _StencilRef;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings   { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
        ENDHLSL

        // 1패스: 몸 모양을 스텐실에 찍음
        Pass
        {
            Name "OutlineMask"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Back
            ZWrite Off
            ZTest LEqual
            Offset -1, -1            // 불투명 몸과 같은 깊이라 깜빡이지 않게 살짝 앞으로
            ColorMask 0
            Stencil { Ref [_StencilRef] WriteMask [_StencilRef] Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }
            half4 frag (Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        // 2패스: 부풀린 몸 중 스텐실 표시가 없는 곳 = 바깥 테두리
        Pass
        {
            Name "OutlineRim"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil { Ref [_StencilRef] ReadMask [_StencilRef] Comp NotEqual Pass Keep }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                ws += TransformObjectToWorldNormal(v.normalOS) * _Width;   // 바깥으로 _Width(월드 단위)만큼
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                clip(_FillHeight - i.positionWS.y);   // 차오른 높이보다 위는 안 그림
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
