// Ondas que se abren en el agua (aro blanco que crece y se desvanece): gotas que caen, aterrizajes. Se usa con partículas de malla plana. Va en Resources (Shader.Find).
Shader "JetSkiRivals/Onda"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Onda"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/JSRCommon.hlsl"

            struct Attr { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Vary { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            Vary vert(Attr IN) { Vary o; o.positionCS = TransformObjectToHClip(IN.positionOS.xyz); o.color = IN.color; o.uv = IN.uv; return o; }

            half4 frag(Vary IN) : SV_Target
            {
                float d = length(IN.uv * 2.0 - 1.0);
                float ring = smoothstep(0.50, 0.82, d) * smoothstep(1.0, 0.86, d);          // aro fino
                float ring2 = smoothstep(0.22, 0.38, d) * smoothstep(0.55, 0.40, d) * 0.45; // segundo aro, más suave, por dentro
                float day = saturate(max(_JSRLightColor.r, max(_JSRLightColor.g, _JSRLightColor.b)) * 0.8);
                float3 col = (0.62 + 0.38 * day) * lerp(float3(1, 1, 1), max(_JSRLightColor.rgb, 0.3) * 1.15, 0.3);
                return half4(col, saturate(ring + ring2) * IN.color.a);
            }
            ENDHLSL
        }
    }
}
