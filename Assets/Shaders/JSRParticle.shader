Shader "JetSkiRivals/Particula"
{
    Properties
    {
        [Enum(Aditivo,1,Normal,10)] _Dst ("Mezcla", Float) = 1
        _Soft ("Suavidad del borde", Range(0.3, 6)) = 1.6
        _Core ("Brillo del núcleo", Range(0, 4)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Particula"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha [_Dst]
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Dst, _Soft, _Core;
            CBUFFER_END
            struct Attr { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Vary { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            Vary vert(Attr IN) { Vary o; o.positionCS = TransformObjectToHClip(IN.positionOS.xyz); o.color = IN.color; o.uv = IN.uv; return o; }
            half4 frag(Vary IN) : SV_Target
            {
                float d = length(IN.uv * 2.0 - 1.0); float a = pow(saturate(1.0 - d), _Soft);
                float3 col = IN.color.rgb * (1.0 + _Core * pow(saturate(1.0 - d), 3.0));   // núcleo más claro en el centro
                return half4(col, IN.color.a * a);
            }
            ENDHLSL
        }
    }
}
