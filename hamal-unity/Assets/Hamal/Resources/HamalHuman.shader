// İnsan: deri (yumuşak ışık geçişi), kumaş, saç. Normal dokusu düz RGB okunur; içe aktarma ayarına bağlı değildir.
Shader "Hamal/Human"
{
    Properties
    {
        _MainTex ("Renk", 2D) = "white" {}
        _Color ("Ton", Color) = (1,1,1,1)
        _Bumps ("Kabartma", 2D) = "gray" {}
        _BumpScale ("Kabartma gücü", Float) = 0
        _Gloss ("Parlaklık", Range(0,1)) = 0.3
        _Sss ("Deri altı ışık", Range(0,1)) = 0
        _Sheen ("Kumaş tüyü", Range(0,1)) = 0
        _Orm ("Gölge, pürüz, metal", 2D) = "white" {}
        _OrmOn ("Pürüz dokusu var", Float) = 0
        _Metal ("Metal", Range(0,1)) = 0
        _Cutoff ("Kesme", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Yüz", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Human fullforwardshadows addshadow exclude_path:deferred exclude_path:prepass
        #pragma target 3.0
        #include "UnityPBSLighting.cginc"
        sampler2D _MainTex, _Bumps, _Orm; fixed4 _Color; half _BumpScale, _Gloss, _Sss, _Sheen, _Cutoff, _OrmOn, _Metal;
        struct Input { float2 uv_MainTex; float3 viewDir; float facing : VFACE; };

        half4 LightingHuman (SurfaceOutputStandard s, half3 viewDir, UnityGI gi)
        {
            half4 c = LightingStandard(s, viewDir, gi); half nl = dot(s.Normal, gi.light.dir), wrap = saturate((nl + .4) / 1.4) - saturate(nl);
            c.rgb += s.Albedo * gi.light.color * wrap * _Sss * half3(.85, .28, .16); return c;
        }
        void LightingHuman_GI (SurfaceOutputStandard s, UnityGIInput data, inout UnityGI gi) { LightingStandard_GI(s, data, gi); }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color; clip(c.a - _Cutoff); half3 n = tex2D(_Bumps, IN.uv_MainTex).rgb * 2 - 1; n = normalize(half3(n.xy * _BumpScale, lerp(1, max(n.z, .2), saturate(_BumpScale)))); n.z *= IN.facing < 0 ? -1 : 1;
            o.Normal = n; half rim = pow(1 - saturate(dot(normalize(IN.viewDir), n)), 3); o.Albedo = c.rgb * (1 + rim * _Sheen); half3 m = tex2D(_Orm, IN.uv_MainTex).rgb; o.Occlusion = lerp(1, m.r, _OrmOn); o.Smoothness = lerp(_Gloss, 1 - m.g, _OrmOn); o.Metallic = lerp(_Metal, m.b, _OrmOn); o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}
