// Gökyüzü: ufuk geçişi, güneş ya da ay, rüzgârla akan bulut, gece yıldız.
Shader "Hamal/Sky"
{
    Properties
    {
        _Top ("Tepe", Color) = (.2,.42,.78,1)
        _Horizon ("Ufuk", Color) = (.62,.76,.88,1)
        _SunColor ("Güneş", Color) = (1,.9,.7,1)
        _SunDir ("Yön", Vector) = (0,1,0,0)
        _Cloud ("Bulut", Range(0,1)) = .45
        _Night ("Gece", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Top, _Horizon, _SunColor, _SunDir; float _Cloud, _Night;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            float hash (float2 p) { float3 q = frac(p.xyx * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float vnoise (float2 p) { float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y); }
            float cloud (float2 p) { float s = 0, a = .5; for (int i = 0; i < 5; i++) { s += a * vnoise(p); p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 3.1; a *= .5; } return s; }
            float4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir), l = normalize(_SunDir.xyz); float y = max(d.y, 0), s = saturate(dot(d, l)); float3 c = lerp(_Horizon.rgb, _Top.rgb, 1 - exp(-y * 3.2));
                c += _SunColor.rgb * (pow(s, 6) * .12 + pow(s, 90) * .35) * (1 - _Night * .7); float disc = smoothstep(.99955, .99975, s); c += _SunColor.rgb * disc * lerp(14, 2.2, _Night);
                if (_Night > 0) { float2 g = d.xz / (abs(d.y) + .4) * 90, id = floor(g); float h = hash(id); float2 o = frac(g) - .5 - (float2(hash(id + 7), hash(id + 19)) - .5) * .6; c += step(.93, h) * smoothstep(.12, 0, length(o)) * (h - .9) * 9 * _Night * smoothstep(.02, .25, d.y) * (.7 + .3 * sin(_Time.y * 3 + h * 400)); }
                if (d.y > .015)
                {
                    float2 p = d.xz / (d.y + .12) * 1.15 + _Time.y * float2(.006, .002); float n = cloud(p), m = smoothstep(1 - _Cloud, 1.22 - _Cloud, n + .22) * smoothstep(.015, .16, d.y); float lit = saturate((n - cloud(p + l.xz * .22)) * 2.6 + .55);
                    float3 k = lerp(_Horizon.rgb * .72, _SunColor.rgb * lerp(1.12, .16, _Night), lit); c = lerp(c, k, m * .9);
                }
                return float4(lerp(c, _Horizon.rgb, saturate(-d.y * 8)), 1);
            }
            ENDCG
        }
    }
}
