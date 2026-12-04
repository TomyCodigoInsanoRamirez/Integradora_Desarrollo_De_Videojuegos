Shader "Juego/Encuentro del bosque y barranco"
{
    Properties
    {
        [PerRendererData] _MainTex ("Terreno", 2D) = "white" {}
        _MaskTex ("Mascara", 2D) = "white" {}
        [HideInInspector] _Color ("Tinte", Color) = (1,1,1,1)
        [Toggle(BARRANCO_ROCA)] _Roca ("Prolongar estratos", Float) = 0
        _Bordes ("Bordes interiores del sendero en el nivel", Vector) = (44,56,0,0)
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
            #pragma shader_feature_local _ BARRANCO_ROCA
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_LIT_OUTPUTS half4 color : COLOR; float2 terreno : TEXCOORD4; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Bordes;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings o = CommonLitVertex(input);
                o.color = input.color * unity_SpriteColor * _Color;
                #ifdef BARRANCO_ROCA
                    o.terreno = input.positionOS.xy;
                #else
                    o.terreno = TransformObjectToWorld(input.positionOS).xy;
                #endif
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                #ifdef BARRANCO_ROCA
                    // Centro original de 1536 x 1024 a 100 px/unidad, pivote inferior.
                    float2 uv = i.terreno / float2(15.36,10.24) + float2(0.5,0);
                    float margen = min(uv.x, 1-uv.x);
                    if (uv.x > 0.94)
                    {
                        // El extremo del macizo se pierde en la orilla que desciende al río.
                        i.color.a *= 1-smoothstep(0.94,1.0,uv.x);
                        uv.x = saturate(uv.x);
                    }
                    else if (margen < 0.09)
                    {
                        float distancia = (0.09-margen)*15.36;
                        float estrato = 0.09 + 0.085*(1-abs(2*frac(distancia/2.7)-1));
                        uv.x = uv.x < 0.5 ? estrato : 1-estrato;
                        float relieve = sin(distancia*2.1)*0.035*saturate(distancia);
                        uv.y = saturate(uv.y + relieve);
                        float sombra = smoothstep(0,6,distancia);
                        i.color.rgb *= lerp(1,0.22,sombra);
                        i.color.a *= 1-smoothstep(4.4,7.7,distancia);
                    }
                    i.uv = uv;
                #else
                    // El sendero se estrecha y baja hasta la cornisa.
                    float retiro = max(_Bordes.x-i.terreno.x, i.terreno.x-_Bordes.y);
                    float grano = 0.08*sin(i.terreno.y*9) + 0.06*sin(i.terreno.x*15);
                    float borde = retiro + grano - max(i.terreno.y,0)*0.8;
                    i.color.a *= smoothstep(0.04,1.45,borde);
                #endif
                return CommonLitFragment(i,i.color);
            }
            ENDHLSL
        }
    }
}