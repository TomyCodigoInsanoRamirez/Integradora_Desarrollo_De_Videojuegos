Shader "Juego/Rio con orillas"
{
    Properties
    {
        [PerRendererData] _MainTex ("Agua", 2D) = "white" {}
        _MaskTex ("Mascara", 2D) = "white" {}
        [HideInInspector] _Color ("Tinte", Color) = (1,1,1,1)
        _Altura ("Altura de la superficie desde la base", Float) = 7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_LIT_OUTPUTS half4 color : COLOR; float2 cauce : TEXCOORD4; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Altura;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings o = CommonLitVertex(input);
                o.color = input.color * unity_SpriteColor * _Color;
                o.cauce = input.positionOS.xy;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float depth = _Altura - i.cauce.y;
                float wave = 0.08 * sin(i.cauce.x * 3.1 + _Time.y * 1.4)
                           + 0.04 * sin(i.cauce.x * 6.7 - _Time.y);
                // El agua se estrecha hacia el lecho y se pierde entre las dos pendientes.
                float halfWidth = lerp(9.6, 6.7, saturate(depth / 4));
                float shore = smoothstep(0, 1.25, halfWidth - abs(i.cauce.x) + wave);
                float surface = smoothstep(0, 0.08, depth - 0.14 + wave);
                i.color.a *= shore * surface;
                return CommonLitFragment(i, i.color);
            }
            ENDHLSL
        }
    }
}