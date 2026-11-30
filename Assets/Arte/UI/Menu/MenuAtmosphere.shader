Shader "UI/MenuAtmosphere"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _MotionTime ("Motion Time", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct Interpolators
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float _MotionTime;

            Interpolators vert(Vertex input)
            {
                Interpolators output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float Beam(float2 offset, float angle, float reach, float spread)
            {
                float2 direction = float2(cos(angle), sin(angle));
                float distanceAlong = dot(offset, direction);
                float distanceAcross = abs(dot(offset, float2(-direction.y, direction.x)));
                float width = 3.0 + max(distanceAlong, 0.0) * spread;
                return (1.0 - smoothstep(width * 0.53, width, distanceAcross))
                    * smoothstep(3.0, 19.0, distanceAlong)
                    * (1.0 - smoothstep(reach * 0.55, reach, distanceAlong));
            }

            float Sweep(float2 pixel, float2 origin, float angle, float reach, float spread, float swing, float phase)
            {
                float2 offset = pixel - origin;
                float shift = sin(_MotionTime * 0.82 + phase) * swing;
                return Beam(offset, angle + shift, reach, spread) - Beam(offset, angle, reach, spread);
            }

            float PreserveSilhouette(float2 pixel, float2 center, float2 radius)
            {
                return smoothstep(0.68, 1.18, length((pixel - center) / radius));
            }

            fixed4 frag(Interpolators input) : SV_Target
            {
                // Coordinates refer to the original 1920 x 1080 illustration, from its top left.
                float2 pixel = float2(input.uv.x, 1.0 - input.uv.y) * float2(1920, 1080);
                float smokeHeight = 89.0 - pixel.y;
                float smokeCenter = 1528.0 + smokeHeight * 0.51;
                float smokeMask = (1.0 - smoothstep(14.0, 43.0, abs(pixel.x - smokeCenter)))
                    * smoothstep(0.0, 21.0, smokeHeight)
                    * (1.0 - smoothstep(70.0, 90.0, smokeHeight));
                // Bend only the painted plume, keeping the chimney itself anchored.
                float phase = smokeHeight * 0.088 - _MotionTime * 1.45;
                float2 drift = float2(sin(phase) * 6.0, cos(phase) * 2.0) * smokeMask;
                fixed4 source = tex2D(_MainTex, input.uv + drift / float2(1920, 1080));

                float leftSweep = Sweep(pixel, float2(531, 226), 2.48, 286.0, 0.13, 0.25, 1.8)
                    * PreserveSilhouette(pixel, float2(383, 387), float2(37, 47));
                float lowerLeftSweep = Sweep(pixel, float2(406, 375), 0.37, 142.0, 0.10, 0.19, 3.1)
                    * (1.0 - smoothstep(510.0, 536.0, pixel.x));
                float courtyardSweep = Sweep(pixel, float2(984, 503), 2.66, 213.0, 0.10, 0.23, 4.7)
                    * PreserveSilhouette(pixel, float2(897, 601), float2(36, 47));

                // Modulate the existing texture so the texture and shadows show through the sweep.
                float luminance = dot(source.rgb, float3(0.2126, 0.7152, 0.0722));
                float sweep = leftSweep * 0.16
                    + lowerLeftSweep * 0.08 + courtyardSweep * 0.10;
                source.rgb = saturate(source.rgb + float3(0.46, 0.55, 0.72) * sweep
                    * smoothstep(0.008, 0.29, luminance));
                return source * input.color;
            }
            ENDCG
        }
    }
}
