Shader "JetSkiRivals/Cielo"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            Name "Cielo"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "JSRCommon.hlsl"

            struct Attr { float4 positionOS : POSITION; };
            struct Vary { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Vary vert(Attr IN) { Vary o; o.positionCS = TransformObjectToHClip(IN.positionOS.xyz); o.dir = IN.positionOS.xyz; return o; }

            half4 frag(Vary IN) : SV_Target
            {
                float3 d = normalize(IN.dir);
                float3 c = JSRSkyGradient(d);
                float up = saturate(d.y);
                // disco solar
                float sd = dot(d, _JSRSunDir.xyz);
                float disc = smoothstep(0.99950, 0.99975, sd);
                c += _JSRSunColor.rgb * disc * 6.0 * saturate(_JSRSunDir.y * 6.0 + 0.5);
                // luna y estrellas (solo de noche)
                float md = dot(d, _JSRMoonDir.xyz);
                c += float3(0.85, 0.9, 1.0) * smoothstep(0.9993, 0.9997, md) * 2.5 * _JSRMoonDir.w;
                c += float3(0.6, 0.7, 1.0) * pow(saturate(md), 60.0) * 0.12 * _JSRMoonDir.w;
                float2 sp = d.xz / (d.y + 0.35) * 55.0; float2 cell = floor(sp);
                float star = step(0.9965, JSRHash(cell)) * smoothstep(0.35, 0.0, length(frac(sp) - 0.5) - 0.12);
                float tw = 0.6 + 0.4 * sin(_JSRWaveTime * 3.0 + JSRHash(cell + 7.0) * 40.0);
                c += star * tw * _JSRStars * saturate(up * 3.0);
                // nubes: plano alto proyectado, con 3 capas de ruido y luz del sol por el borde
                if (d.y > 0.01)
                {
                    float2 uv = d.xz / (d.y + 0.18) * 0.9 + _JSRWaveTime * float2(0.012, 0.004);
                    float n = JSRFbm(uv * 1.6); float cov = _JSRCloudCover;
                    float m = smoothstep(1.0 - cov - 0.12, 1.0 - cov + 0.18, n);
                    float lightEdge = saturate((JSRFbm(uv * 1.6 + _JSRSunDir.xz * 0.12) - n) * 5.0 + 0.5);
                    float3 cc = lerp(_JSRCloudDark.rgb, _JSRCloudLight.rgb, lightEdge);
                    float horizonFade = smoothstep(0.01, 0.22, d.y);
                    c = lerp(c, cc, m * horizonFade * 0.92);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
