// Parlama (bloom), ACES ton eşleme, renk ayarı, kenar karartma.
Shader "Hidden/Hamal/Post"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _BloomTex; float4 _MainTex_TexelSize; float _Exposure, _Warm, _Strain;
    float4 box (float2 uv, float s) { float4 d = _MainTex_TexelSize.xyxy * float4(-s, -s, s, s); return (tex2D(_MainTex, uv + d.xy) + tex2D(_MainTex, uv + d.zy) + tex2D(_MainTex, uv + d.xw) + tex2D(_MainTex, uv + d.zw)) * .25; }
    float4 bright (v2f_img i) : SV_Target { float3 c = min(box(i.uv, 1).rgb, 8); float l = max(c.r, max(c.g, c.b)); return float4(c * saturate((l - 1) / max(l, .001)), 1); }
    float4 blur (v2f_img i) : SV_Target { return box(i.uv, 1); }
    float4 final (v2f_img i) : SV_Target
    {
        float3 c = (tex2D(_MainTex, i.uv).rgb + tex2D(_BloomTex, i.uv).rgb * .55) * _Exposure;
        c = saturate((c * (2.51 * c + .03)) / (c * (2.43 * c + .59) + .14));
        c = lerp(c, c * float3(1.06, 1, .9), _Warm); float l = dot(c, float3(.3, .59, .11)); c = lerp(l.xxx, c, 1.1);
        float2 d = i.uv - .5; float v = dot(d, d); c *= 1 - v * .7; c = lerp(c, float3(.5, .03, .01), saturate(v * 2.2 - .25) * _Strain);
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
            ENDCG }
    }
}
