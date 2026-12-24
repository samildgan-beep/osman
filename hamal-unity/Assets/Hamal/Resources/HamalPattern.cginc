// Malzeme desenleri: renk çarpanı (c), parlaklık çarpanı (g), yükseklik (h, metre).
// Bu dosya Tools~/Preview içinde GLSL'e çevrilip aynen çalıştırılır; yalnızca ortak sözdizimi kullanın.
float hash21 (float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
float vnoise (float2 p)
{
    float2 i = floor(p); float2 f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(hash21(i), hash21(i + float2(1.0, 0.0)), f.x), lerp(hash21(i + float2(0.0, 1.0)), hash21(i + float2(1.0, 1.0)), f.x), f.y);
}
float fbm (float2 p) { return vnoise(p) * 0.5 + vnoise(p * 2.13 + 7.1) * 0.28 + vnoise(p * 4.37 + 3.7) * 0.22; }
// Derz: hücre kenarında 1; uzakta kaybolur ki titreme olmasın
float groutW (float2 uv, float w, float2 deriv)
{
    float2 d = min(frac(uv), 1.0 - frac(uv)); float2 fw = deriv + 0.0001; float2 g = 1.0 - smoothstep(float2(w, w), w + fw, d);
    return max(g.x, g.y) * saturate(1.5 - max(fw.x, fw.y) * 3.0);
}
float grout (float2 uv, float w) { return groutW(uv, w, fwidth(uv)); }
float fine (float2 uv, float s) { return saturate(1.4 - length(fwidth(uv * s)) * 1.6); }

void HamalPattern (float k, float2 uv, out float3 c, out float g, out float h)
{
    c = float3(1.0, 1.0, 1.0); g = 1.0; h = 0.0; float wear = fbm(uv * 0.9);
    if (k < 0.5) { h = fbm(uv * 26.0) * 0.0012 * fine(uv, 26.0); c *= 0.94 + 0.09 * fbm(uv * 3.0); }
    else if (k < 1.5) { h = fbm(uv * 9.0) * 0.0016; c *= 0.93 + 0.12 * wear; g = 0.8 + 0.35 * wear; }
    else if (k < 2.5)
    {
        float2 q = uv * 48.0; float2 id = floor(q + (float2(vnoise(q * 1.7), vnoise(q * 1.7 + 9.0)) - 0.5) * 0.9); float r = hash21(id); float f = fine(uv, 48.0);
        float3 chip = r > 0.87 ? float3(0.42, 0.36, 0.33) : r > 0.76 ? float3(0.78, 0.62, 0.5) : r < 0.16 ? float3(1.16, 1.15, 1.12) : float3(0.96, 0.95, 0.93); c *= lerp(float3(0.92, 0.89, 0.86), chip, f);
        float j = grout(uv / 1.2, 0.003); c = lerp(c, float3(0.62, 0.5, 0.3), j * 0.8); g = 0.85 + 0.25 * wear; h = -j * 0.001;
    }
    else if (k < 3.5)
    {
        float w = fbm(uv * 1.7) * 3.4; float v = abs(vnoise(uv * 2.2 + w) - 0.5); float v2 = abs(vnoise(uv * 6.0 + w * 1.3) - 0.5);
        c *= 0.93 + 0.08 * fbm(uv * 5.0); c = lerp(c, float3(0.52, 0.53, 0.55), (1.0 - smoothstep(0.0, 0.055, v)) * 0.55 + (1.0 - smoothstep(0.0, 0.03, v2)) * 0.16);
    }
    else if (k < 4.5)
    {
        float2 q = float2(uv.x / 0.95, uv.y / 0.12); float2 fq = fwidth(q); q.x += hash21(float2(floor(q.y), 3.0)) * 7.0; float r = hash21(floor(q)); float2 gr = float2(uv.x * 2.2 + r * 40.0, uv.y * 34.0 + r * 17.0);
        float grain = fbm(gr + fbm(float2(uv.x * 1.4 + r * 9.0, uv.y * 7.0)) * 3.0); float j = groutW(q, 0.011, fq);
        c *= (0.76 + 0.34 * r) * (0.8 + 0.34 * grain); c.b *= 0.94 + 0.1 * r; c *= 1.0 - 0.6 * j; h = grain * 0.0005 - j * 0.0022; g = 0.75 + 0.45 * grain;
    }
    else if (k < 5.5) { float2 q = uv / 0.3; float j = grout(q, 0.0085); c *= 0.95 + 0.07 * hash21(floor(q)); c = lerp(c, float3(0.62, 0.61, 0.59), j); g = 1.0 - 0.75 * j; h = -j * 0.002; }
    else if (k < 6.5) { float f = fbm(uv * 14.0); c *= 0.8 + 0.18 * fbm(uv * 2.6) + 0.1 * f; h = f * 0.002; }
    else if (k < 7.5) { float s = fine(uv, 70.0); float r = hash21(floor(uv * 70.0)); c *= 0.82 + 0.5 * (r - 0.5) * s + 0.25 * wear; h = r * 0.0022 * s; float cr = abs(vnoise(uv * 0.8 + fbm(uv * 3.0) * 0.8) - 0.5); c *= 0.72 + 0.28 * smoothstep(0.0, 0.012, cr); }
    else if (k < 8.5) { float2 q = uv / 0.4; float2 fq = fwidth(q); q.x += frac(floor(q.y) * 0.5); float r = hash21(floor(q)); float j = groutW(q, 0.016, fq); c *= 0.84 + 0.2 * r + 0.08 * fbm(uv * 20.0); c *= 1.0 - 0.5 * j; h = fbm(uv * 22.0) * 0.0014 - j * 0.005; }
    else if (k < 9.5) { float f = fbm(uv * 32.0) * fine(uv, 32.0); c *= 0.87 + 0.16 * fbm(uv * 0.7) + 0.05 * f; h = f * 0.0035; float drip = vnoise(float2(uv.x * 5.0, uv.y * 0.25)); c *= 0.93 + 0.08 * drip; }
    else if (k < 10.5) { float s = vnoise(float2(uv.x * 1.6, uv.y * 240.0)) * fine(uv, 40.0); g = 0.85 + 0.25 * s; c *= 0.96 + 0.06 * s; }
    else if (k < 11.5)
    {
        float2 q = uv.yx; float warp = fbm(float2(q.x * 1.3, q.y * 5.0)) * 2.6; float ring = vnoise(float2(q.x * 0.9, q.y * 15.0 + warp * 2.2)); float pore = vnoise(float2(q.x * 14.0, q.y * 260.0)) * fine(uv, 60.0);
        c *= 0.8 + 0.3 * ring - 0.13 * pore; c.b *= 0.92 + 0.12 * ring; h = -pore * 0.0004; g = 0.85 + 0.25 * ring;
    }
    else if (k < 13.5) { h = fbm(uv * 60.0) * 0.00012; }
    else if (k < 14.5)
    {
        float s = fine(uv, 150.0); float2 q = uv * 150.0 * 3.14159; float w = sin(q.x) * sin(q.y); c *= 0.9 + 0.12 * fbm(uv * 11.0) + 0.09 * w * s; h = w * 0.0005 * s + fbm(uv * 11.0) * 0.0015;
    }
    else if (k < 15.5) { h = fbm(uv * 90.0) * 0.0003; }
    else if (k < 16.5) { float f = fbm(uv * 13.0); c *= 0.62 + 0.7 * f; h = f * 0.004; }
    else if (k < 17.5) { c *= 1.0; }
    else if (k < 18.5) { float s = vnoise(float2(uv.x * 170.0, uv.y * 3.0)) * fine(uv, 60.0); c *= 0.92 + 0.07 * fbm(uv * 6.0) + 0.05 * s; h = s * 0.0003; }
}
