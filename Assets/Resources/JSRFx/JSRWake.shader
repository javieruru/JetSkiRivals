// Estela de espuma de la moto: una cinta sobre el agua (la arma WakeRibbon.cs). uv.x = -1..1 a lo ancho, uv.y = edad 0 (la moto) .. 1 (se disipó), color.a = fuerza.
// Se carga con Shader.Find: está en Resources para que entre en las compilaciones sin necesitar un material.
Shader "JetSkiRivals/Estela"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Estela"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/JSRCommon.hlsl"

            struct Attr { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Vary { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; };

            Vary vert(Attr IN)
            {
                Vary o; o.wp = TransformObjectToWorld(IN.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.wp); o.color = IN.color; o.uv = IN.uv; return o;
            }

            half4 frag(Vary IN) : SV_Target
            {
                float ax = abs(IN.uv.x), age = saturate(IN.uv.y);
                // textura de espuma: manchas grandes + burbujas chicas, fijas en el agua (no se mueven con la moto)
                float tex = saturate(JSRFbm(IN.wp.xz * 2.1) * 0.95 + JSRNoise(IN.wp.xz * 7.0 + 3.1) * 0.45);
                // núcleo blanco, redondeado hacia los costados + dos líneas que se abren en V (las olas que deja el casco)
                float prof = exp(-ax * ax * 3.6);
                float vlines = smoothstep(0.30, 0.0, abs(ax - (0.45 + 0.4 * age))) * 0.75;
                float dens = prof * (1.0 - age * 0.88) * 1.05 + vlines * (1.0 - age * 0.5);
                // espuma rota: con la edad quedan solo manchas sueltas, que se van apagando
                float breakup = smoothstep(0.22 + age * 0.5, 0.58 + age * 0.4, tex);
                float a = saturate(dens * breakup * IN.color.a * 1.25) * smoothstep(1.0, 0.7, age) * smoothstep(1.0, 0.55, ax);
                float day = saturate(max(_JSRLightColor.r, max(_JSRLightColor.g, _JSRLightColor.b)) * 0.8);
                float3 tint = lerp(float3(1, 1, 1), max(_JSRLightColor.rgb, 0.3) * 1.15, 0.35);   // blanca, apenas teñida por la luz (el atardecer no la vuelve naranja)
                return half4(tint * (0.62 + 0.38 * day) * IN.color.rgb, a * 0.92);   // color.rgb = color de estela elegido en la tienda (blanco por defecto)
            }
            ENDHLSL
        }
    }
}
