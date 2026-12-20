Shader "JetSkiRivals/Agua"
{
    Properties
    {
        _Deep ("Color profundo", Color) = (0.0, 0.27, 0.42, 1)
        _Shallow ("Color someras", Color) = (0.08, 0.62, 0.7, 1)
        _Detail ("Detalle de olas pequeñas", Range(0, 2)) = 1
        _FoamAmount ("Espuma", Range(0, 1.5)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Agua"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "JSRCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Shallow; float _Detail, _FoamAmount;
            CBUFFER_END

            struct Attr { float4 positionOS : POSITION; };
            struct Vary { float4 positionCS : SV_POSITION; float3 wp : TEXCOORD0; float h : TEXCOORD1; float2 g : TEXCOORD2; };

            Vary vert(Attr IN)
            {
                Vary o; float3 wp = TransformObjectToWorld(IN.positionOS.xyz);
                float dist = distance(wp.xz, _WorldSpaceCameraPos.xz);
                float fade = saturate(1.0 - (dist - 70.0) / 140.0);     // las olas finas se apagan a lo lejos (evita parpadeo)
                float h; float2 g; JSRWaves(wp.xz, _JSRWaveTime, fade, h, g);
                wp.y += h; o.wp = wp; o.h = h; o.g = g; o.positionCS = TransformWorldToHClip(wp); return o;
            }

            float2 SmallWave(float2 p, float2 dir, float lam, float spd, float amp, float t)
            {
                float k = 6.2831853 / lam; float th = k * dot(normalize(dir), p) - spd * t;
                return amp * exp(sin(th) - 1.0) * cos(th) * k * normalize(dir);
            }

            half4 frag(Vary IN) : SV_Target
            {
                float3 wp = IN.wp; float t = _JSRWaveTime;
                float3 V = _WorldSpaceCameraPos - wp; float dist = length(V); V /= dist;
                float dfade = saturate(1.0 - dist / 160.0) * _Detail;
                float2 gd = SmallWave(wp.xz, float2(0.7, 0.7), 3.3, 2.1, 0.05, t) + SmallWave(wp.xz, float2(-0.5, 0.8), 1.9, 2.6, 0.035, t)
                          + SmallWave(wp.xz, float2(0.9, -0.3), 1.15, 3.1, 0.022, t) + (JSRNoise(wp.xz * 0.9 + t * float2(0.3, 0.2)) - 0.5) * 0.12;
                float3 N = normalize(float3(-(IN.g.x + gd.x * dfade), 1.0, -(IN.g.y + gd.y * dfade)));
                float NdV = saturate(dot(N, V));
                float fres = saturate(0.03 + 0.97 * pow(1.0 - NdV, 4.0));
                float3 L = _JSRLightDir.xyz; float3 lc = _JSRLightColor.rgb;
                // reflejo del cielo (sin mirar bajo el horizonte) y brillo del sol/luna
                float3 R = reflect(-V, N); R.y = abs(R.y);
                float3 refl = JSRSkyGradient(R);
                float3 H = normalize(L + V); float nh = saturate(dot(N, H));
                refl += lc * (1.0 + _JSRNight * 7.0) * (pow(nh, 700.0) * 6.0 + pow(nh, 70.0) * 0.35);
                // destellos puntuales (como purpurina) en las olas que miran al sol/luna
                float gl = JSRNoise(wp.xz * 4.2 + float2(t * 1.1, -t * 0.7)) * JSRNoise(wp.xz * 9.0 - t * 0.9);
                refl += lc * (1.0 + _JSRNight * 4.0) * pow(saturate(gl * 1.7), 6.0) * pow(nh, 12.0) * 3.0 * saturate(1.2 - dist / 120.0);
                // color del cuerpo del agua: más claro en crestas y a contraluz (subsuperficie)
                float amp = max(_JSRWaveAmp, 0.05);
                float hn = IN.h / (0.9 * amp);
                float3 body = lerp(_Deep.rgb, _Shallow.rgb, saturate(0.30 + hn * 0.9 + NdV * 0.18));
                float sss = pow(saturate(dot(V, -L)), 3.0) * saturate(hn * 1.5 + 0.35);
                float day = saturate(max(lc.r, max(lc.g, lc.b)) * 0.8);
                body = body * (0.25 + 0.75 * day) + _Shallow.rgb * lc * sss * 0.5 + _JSRSkyHorizon.rgb * (1.0 - day) * 0.22;
                float3 col = lerp(body, refl, fres);
                // espuma en crestas
                float n = JSRFbm(wp.xz * 0.55 + t * float2(0.15, -0.1));
                float foam = smoothstep(0.26, 0.55, hn) * smoothstep(0.38, 0.72, n) * _FoamAmount * saturate(1.2 - dist / 220.0);
                // vetas largas de espuma que arrastra el viento
                float streak = smoothstep(0.58, 0.84, JSRFbm(wp.xz * float2(0.035, 0.42) + t * float2(0.05, 0.02))) * smoothstep(-0.1, 0.4, hn) * 0.24 * saturate(1.1 - dist / 170.0);
                foam = max(foam, streak * _FoamAmount);
                col = lerp(col, (0.55 + 0.45 * day) * float3(0.95, 0.98, 1.0) * max(lc, 0.25), saturate(foam));
                // niebla atmosférica hacia el color del horizonte (con el halo del sol)
                float fogf = 1.0 - exp(-pow(dist * _JSRFog, 2.0));
                float3 fogc = JSRSkyGradient(normalize(float3(-V.x, 0.015, -V.z)));
                col = lerp(col, fogc, saturate(fogf));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
