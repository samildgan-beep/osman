// Ortam gölgesi (SSAO), parlama (bloom), ACES ton eşleme, renk ayarı, hafif gren.
Shader "Hidden/Hamal/Post"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _BloomTex, _AoTex, _CameraDepthNormalsTexture; float4 _MainTex_TexelSize; float4x4 _Proj, _InvProj; float _Exposure, _Warm, _Strain, _Ao, _Far;
    float4 box (float2 uv, float s) { float4 d = _MainTex_TexelSize.xyxy * float4(-s, -s, s, s); return (tex2D(_MainTex, uv + d.xy) + tex2D(_MainTex, uv + d.zy) + tex2D(_MainTex, uv + d.xw) + tex2D(_MainTex, uv + d.zw)) * .25; }
    float4 bright (v2f_img i) : SV_Target { float3 c = min(box(i.uv, 1).rgb, 8); float l = max(c.r, max(c.g, c.b)); return float4(c * saturate((l - 1) / max(l, .001)), 1); }
    float4 blur (v2f_img i) : SV_Target { return box(i.uv, 1); }

    // Görüş uzayında konum: x sağ, y yukarı, z ileri (metre)
    float3 viewPos (float2 uv, out float3 n) { float d; DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, uv), d, n); n.z = -n.z; float2 q = (uv * 2 - 1) * float2(_InvProj._m00, _InvProj._m11); return float3(q, 1) * d * _Far; }
    float ign (float2 p) { return frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715)))); }
    float4 ao (v2f_img i) : SV_Target
    {
        float3 n, m, p = viewPos(i.uv, n); if (p.z > _Far * .95) return 1; float a0 = ign(i.uv * _MainTex_TexelSize.zw) * 6.2831853, sum = 0; float2 r = .38 / p.z * float2(_Proj._m00, _Proj._m11) * .5; r = min(r, .14);
        for (int k = 0; k < 14; k++)
        {
            float t = (k + .5) / 14, a = a0 + k * 2.399963; float3 q = viewPos(i.uv + float2(cos(a), sin(a)) * r * sqrt(t), m) - p; float d2 = dot(q, q), inv = 1 / sqrt(d2 + 1e-5); sum += max(0, dot(q, n) * inv - .08 - .004 * p.z) * saturate(1 - d2 / .16);
        }
        return float4((saturate(1 - sum / 14 * 2.6)).xxx, 1);
    }
    float4 aoBlur (v2f_img i) : SV_Target
    {
        float3 n, m; float z = viewPos(i.uv, n).z, s = 0, w = 0;
        for (int y = -2; y < 2; y++) for (int x = -2; x < 2; x++) { float2 u = i.uv + (float2(x, y) + .5) * _MainTex_TexelSize.xy; float k = saturate(1 - abs(viewPos(u, m).z - z) / (.02 * z + .02)) * saturate(dot(n, m)) + .001; s += tex2D(_MainTex, u).r * k; w += k; }
        return float4((s / w).xxx, 1);
    }
    // ACES (Stephen Hill uyarlaması): parlak renkler beyaza kesilmeden yumuşar, koyular koyu kalır
    float3 aces (float3 c)
    {
        c /= .6; c = float3(dot(c, float3(.59719, .35458, .04823)), dot(c, float3(.076, .90834, .01566)), dot(c, float3(.0284, .13383, .83777)));
        c = (c * (c + .0245786) - .000090537) / (c * (.983729 * c + .432951) + .238081);
        return saturate(float3(dot(c, float3(1.60475, -.53108, -.07367)), dot(c, float3(-.10208, 1.10813, -.00605)), dot(c, float3(-.00327, -.07276, 1.07602))));
    }
    float4 final (v2f_img i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb; if (_Ao > 0) { float a = lerp(1, tex2D(_AoTex, i.uv).r, _Ao * saturate(1.6 - dot(c, .33) * .7)); c *= lerp(float3(a, a, a), 1, c * .35 * (1 - a)); }
        c = (c + tex2D(_BloomTex, i.uv).rgb * .5) * _Exposure; c = aces(c);
        c = lerp(c, c * float3(1.05, 1, .92), _Warm); float l = dot(c, float3(.3, .59, .11)); c = lerp(l.xxx, c, 1.08) + (ign(i.uv * _MainTex_TexelSize.zw + frac(_Time.y) * 60) - .5) * .012;
        float2 d = i.uv - .5; float v = dot(d, d); c *= 1 - v * .5; c = lerp(c, float3(.5, .03, .01), saturate(v * 2.2 - .25) * _Strain);
        return float4(c, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment bright
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment blur
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment final
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment ao
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment aoBlur
            #pragma target 3.0
            ENDCG }
    }
}
