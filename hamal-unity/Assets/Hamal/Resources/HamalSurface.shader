// Doku dosyası gerektirmez: desen ve kabartma konumdan üretilir, renk köşe renginden gelir.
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
        #pragma target 3.5
        #include "HamalPattern.cginc"
        float _Pattern, _Gloss, _Metal, _Glow, _Local, _Wet;
        struct Input { float3 p; float3 q; float4 tint : COLOR; float3 worldNormal; INTERNAL_DATA };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.p = lerp(mul(unity_ObjectToWorld, v.vertex).xyz, v.vertex.xyz, _Local); o.q = lerp(UnityObjectToWorldNormal(v.normal), v.normal, _Local);
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 a = abs(IN.q); float2 uv = a.y > a.x && a.y > a.z ? IN.p.xz : a.x > a.z ? IN.p.zy : IN.p.xy; float3 c; float g, h;
            HamalPattern(_Pattern, uv, c, g, h); c *= GammaToLinearSpace(IN.tint.rgb);
            // Mikkelsen kabartması: yüksekliğin ekran türevinden dünya normali
            float3 T = WorldNormalVector(IN, float3(1,0,0)), B = WorldNormalVector(IN, float3(0,1,0)), N = WorldNormalVector(IN, float3(0,0,1));
            float3 dx = ddx(IN.p), dy = ddy(IN.p); if (_Local > .5) { dx = mul((float3x3)unity_ObjectToWorld, dx); dy = mul((float3x3)unity_ObjectToWorld, dy); }
            float3 r1 = cross(dy, N), r2 = cross(N, dx); float det = dot(dx, r1); float3 grad = sign(det) * (ddx(h) * r1 + ddy(h) * r2); float3 W = normalize(abs(det) * N - grad + N * 1e-9);
            o.Normal = normalize(float3(dot(T, W), dot(B, W), max(.05, dot(N, W))));
            float puddle = _Wet * smoothstep(.42, .6, fbm(uv * .7)) * saturate(N.y); if (puddle > 0) o.Normal = normalize(lerp(o.Normal, float3(0,0,1), puddle));
            o.Albedo = c * (1 - .45 * _Wet); o.Smoothness = lerp(saturate(_Gloss * g), .94, max(puddle, _Wet * .35)); o.Metallic = _Metal; o.Emission = c * _Glow;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
