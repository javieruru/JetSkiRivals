#ifndef JSR_COMMON_INCLUDED
#define JSR_COMMON_INCLUDED

// Valores globales que fija TimeOfDay.cs cada fotograma (cielo, luz dominante, niebla y olas).
float4 _JSRSkyTop, _JSRSkyHorizon, _JSRSkyBottom;
float4 _JSRSunDir;      // xyz = hacia el sol (disco), w = intensidad del resplandor
float4 _JSRSunColor;    // color del disco y su halo
float4 _JSRMoonDir;     // xyz = hacia la luna, w = visibilidad 0..1
float4 _JSRLightDir;    // xyz = hacia la luz direccional dominante (sol o luna)
float4 _JSRLightColor;  // color*intensidad de esa luz
float4 _JSRCloudLight, _JSRCloudDark;
float  _JSRCloudCover, _JSRStars, _JSRWaveTime, _JSRWaveAmp, _JSRFog, _JSRNight;

// Olas: (dirX, dirZ, longitud de onda, amplitud). DEBE coincidir con WaveField.cs
static const float4 JSR_W[6] =
{
    float4( 0.98,  0.20, 48.0, 0.55),
    float4( 0.80, -0.60, 31.0, 0.30),
    float4( 0.30,  0.95, 22.0, 0.22),
    float4(-0.60,  0.80, 14.0, 0.12),
    float4( 0.90,  0.43,  9.0, 0.06),
    float4(-0.20, -0.98,  6.0, 0.04)
};

// Suma de «senos exponenciales»: crestas afiladas y valles anchos. Devuelve altura y gradiente horizontal.
void JSRWaves(float2 p, float t, float fade, out float h, out float2 g)
{
    h = 0; g = float2(0, 0);
    [unroll] for (int i = 0; i < 6; i++)
    {
        float2 dir = normalize(JSR_W[i].xy);
        float k = 6.2831853 / JSR_W[i].z;
        float w = sqrt(9.81 * k) * 0.75;
        float A = JSR_W[i].w * _JSRWaveAmp * (i >= 3 ? fade : 1.0);
        float th = k * dot(dir, p) - w * t + i * 1.7;
        float e = exp(sin(th) - 1.0);
        h += A * (e - 0.4658);
        g += A * e * cos(th) * k * dir;
    }
}

float JSRHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float JSRNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(JSRHash(i), JSRHash(i + float2(1, 0)), f.x), lerp(JSRHash(i + float2(0, 1)), JSRHash(i + float2(1, 1)), f.x), f.y);
}
float JSRFbm(float2 p)
{
    float v = 0, a = 0.5;
    [unroll] for (int i = 0; i < 4; i++) { v += a * JSRNoise(p); p = p * 2.03 + 17.3; a *= 0.5; }
    return v;
}

// Degradado del cielo + resplandor del sol. Se usa tanto en el cielo como en el reflejo del agua y la niebla.
float3 JSRSkyGradient(float3 d)
{
    float y = d.y;
    float3 c = lerp(_JSRSkyHorizon.rgb, _JSRSkyTop.rgb, pow(saturate(y), 0.42));
    c = lerp(c, _JSRSkyBottom.rgb, saturate(-y * 2.5));
    float sd = saturate(dot(d, _JSRSunDir.xyz));
    float low = 1.0 + (1.0 - saturate(_JSRSunDir.y * 3.0)) * 1.5;      // más halo cerca del horizonte
    c += _JSRSunColor.rgb * (pow(sd, 6.0) * 0.07 + pow(sd, 48.0) * 0.38) * _JSRSunDir.w * low;
    return c;
}

#endif
