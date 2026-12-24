// Doku dosyası gerektirmeyen yüzey: desen dünya (veya nesne) konumundan üretilir, renk köşe renginden gelir.
Shader "Hamal/Surface"
{
    Properties
    {
        _Pattern ("Desen", Float) = 0
        _Gloss ("Parlaklık", Range(0,1)) = 0.2
        _Metal ("Metallik", Range(0,1)) = 0
        _Glow ("Işıma", Float) = 0
        _Local ("Nesne uzayı", Float) = 0
        _Wet ("Islaklık", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma target 3.0
        float _Pattern, _Gloss, _Metal, _Glow, _Local, _Wet;
        struct Input { float3 p; float3 n; float4 tint : COLOR; };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz, wn = UnityObjectToWorldNormal(v.normal);
            o.p = lerp(wp, v.vertex.xyz, _Local); o.n = lerp(wn, v.normal, _Local);
        }
        float hash (float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
        float noise (float2 p)
        {
            float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y);
        }
        float fbm (float2 p) { return noise(p) * .5 + noise(p * 2.1) * .3 + noise(p * 4.3) * .2; }
        // Derz: hücre kenarında 1; uzakta kendiliğinden yumuşar
        float grout (float2 uv, float w)
        {
            float2 d = min(frac(uv), 1 - frac(uv)), fw = fwidth(uv) + 1e-4;
            float2 g = 1 - smoothstep(w, w + fw, d); return max(g.x, g.y) * saturate(1.5 - max(fw.x, fw.y) * 3);
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 a = abs(IN.n); float2 uv = a.y > a.x && a.y > a.z ? IN.p.xz : a.x > a.z ? IN.p.zy : IN.p.xy;
            float3 c = GammaToLinearSpace(IN.tint.rgb); float g = _Gloss, k = _Pattern, wear = fbm(uv * .9);
            if (k < .5) c *= .93 + .1 * fbm(uv * 7);                                          // sıva
            else if (k < 1.5) { c *= .9 + .16 * wear; g *= .7 + .5 * wear; }                   // yağlı boya
            else if (k < 2.5) { float h = hash(floor(uv * 55)); c *= h > .86 ? .55 : h < .12 ? 1.12 : .95; float j = grout(uv / 1.2, .004); c *= 1 - .35 * j; } // mozaik
            else if (k < 3.5) { float v = abs(noise(uv * 3 + fbm(uv * 5) * 2.5) - .5); c *= .84 + .16 * smoothstep(0, .09, v); }  // mermer
            else if (k < 4.5) { float row = floor(uv.y / .11); float2 q = float2(uv.x / .8 + hash(row.xx) * 7, uv.y / .11); c *= .78 + .34 * hash(floor(q)); c *= .88 + .2 * noise(float2(uv.x * 5, uv.y * 90)); c *= 1 - .5 * grout(q, .012); } // parke
            else if (k < 5.5) { float j = grout(uv / .3, .012); c *= (.95 + .08 * hash(floor(uv / .3))) * (1 - .4 * j); g *= 1 - .7 * j; } // karo
            else if (k < 6.5) c *= .8 + .3 * fbm(uv * 5);                                      // beton
            else if (k < 7.5) { c *= .7 + .55 * hash(floor(uv * 90)); c *= .85 + .3 * wear; }    // asfalt
            else if (k < 8.5) { float2 q = uv / float2(.4, .4); c *= (.84 + .22 * hash(floor(q))) * (1 - .45 * grout(q, .02)); } // kaldırım
            else if (k < 9.5) { c *= .86 + .2 * fbm(uv * 1.3); c *= .96 + .06 * noise(uv * 60); }  // cephe
            else if (k < 11.5 && k > 10.5) c *= .8 + .32 * noise(float2(uv.x * 40, uv.y * 3) + 3 * fbm(uv * 2)); // ahşap
            else if (k < 14.5 && k > 13.5) { float2 w = frac(uv * 160); c *= .84 + .2 * abs(w.x - w.y) + .1 * fbm(uv * 9); } // kumaş
            else if (k < 16.5 && k > 15.5) c *= .65 + .6 * fbm(uv * 11);                        // yaprak
            else if (k < 18.5 && k > 17.5) c *= .92 + .1 * noise(float2(uv.x * 120, uv.y * 4)); // karton
            o.Albedo = c * (1 - .35 * _Wet); o.Smoothness = lerp(g, .9, _Wet * smoothstep(.35, .6, wear)); o.Metallic = _Metal; o.Emission = c * _Glow;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
