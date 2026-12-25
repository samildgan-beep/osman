// Doku dosyası gerektirmez: desen ve kabartma konumdan üretilir, renk köşe renginden gelir.
// Geçişler elle yazıldı (yüzey shader'ı değil): böylece Unity açılmadan aynı DirectX derleyicisiyle denetlenebilir.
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
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"
    #include "UnityPBSLighting.cginc"
    #include "HamalPattern.cginc"
    float _Pattern, _Gloss, _Metal, _Glow, _Local, _Wet;

    struct vin { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
    struct v2f
    {
        float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; float3 q : TEXCOORD3; float4 tint : TEXCOORD4;
        UNITY_FOG_COORDS(5) UNITY_SHADOW_COORDS(6)
    };
    v2f vert (vin v)
    {
        v2f o; UNITY_INITIALIZE_OUTPUT(v2f, o); o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal);
        o.p = lerp(o.w, v.vertex.xyz, _Local); o.q = lerp(o.n, v.normal, _Local); o.tint = v.color; UNITY_TRANSFER_SHADOW(o, float2(0, 0)); UNITY_TRANSFER_FOG(o, o.pos); return o;
    }
    SurfaceOutputStandard surface (v2f i)
    {
        float3 a = abs(i.q); float2 uv = a.y > a.x && a.y > a.z ? i.p.xz : a.x > a.z ? i.p.zy : i.p.xy; float3 c; float g, h;
        HamalPattern(_Pattern, uv, c, g, h); c *= GammaToLinearSpace(i.tint.rgb);
        // Mikkelsen kabartması: yüksekliğin ekran türevinden dünya normali
        float3 N = normalize(i.n), dx = ddx(i.w), dy = ddy(i.w), r1 = cross(dy, N), r2 = cross(N, dx); float det = dot(dx, r1);
        float3 W = abs(det) * N - sign(det) * (ddx(h) * r1 + ddy(h) * r2); float len = dot(W, W); W = len > 1e-20 ? W / sqrt(len) : N;
        float puddle = _Wet * smoothstep(.42, .6, fbm(uv * .7)) * saturate(N.y); W = normalize(lerp(W, N, puddle));
        SurfaceOutputStandard o; UNITY_INITIALIZE_OUTPUT(SurfaceOutputStandard, o); o.Normal = W; o.Occlusion = 1; o.Alpha = 1;
        o.Albedo = c * (1 - .45 * _Wet); o.Smoothness = lerp(saturate(_Gloss * g), .94, max(puddle, _Wet * .35)); o.Metallic = _Metal; o.Emission = c * _Glow; return o;
    }
    ENDCG
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        // Ana geçiş: güneş, ortam ışığı, yansıma
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            float4 frag (v2f i) : SV_Target
            {
                SurfaceOutputStandard o = surface(i); float3 v = normalize(_WorldSpaceCameraPos - i.w); UNITY_LIGHT_ATTENUATION(atten, i, i.w);
                UnityGIInput d; UNITY_INITIALIZE_OUTPUT(UnityGIInput, d); d.light.color = _LightColor0.rgb; d.light.dir = normalize(_WorldSpaceLightPos0.xyz); d.worldPos = i.w; d.worldViewDir = v; d.atten = atten;
                d.probeHDR[0] = unity_SpecCube0_HDR; d.probeHDR[1] = unity_SpecCube1_HDR;
                #if defined(UNITY_SPECCUBE_BLENDING) || defined(UNITY_SPECCUBE_BOX_PROJECTION)
                d.boxMin[0] = unity_SpecCube0_BoxMin;
                #endif
                #ifdef UNITY_SPECCUBE_BOX_PROJECTION
                d.boxMax[0] = unity_SpecCube0_BoxMax; d.probePosition[0] = unity_SpecCube0_ProbePosition; d.boxMax[1] = unity_SpecCube1_BoxMax; d.boxMin[1] = unity_SpecCube1_BoxMin; d.probePosition[1] = unity_SpecCube1_ProbePosition;
                #endif
                UnityGI gi; UNITY_INITIALIZE_OUTPUT(UnityGI, gi); LightingStandard_GI(o, d, gi);
                float4 c = LightingStandard(o, v, gi); c.rgb += o.Emission; UNITY_APPLY_FOG(i.fogCoord, c); return float4(c.rgb, 1);
            }
            ENDCG
        }
        // Ek geçiş: her lamba için bir kez
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One ZWrite Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_fog
            float4 frag (v2f i) : SV_Target
            {
                SurfaceOutputStandard o = surface(i); UNITY_LIGHT_ATTENUATION(atten, i, i.w); UnityGI gi; UNITY_INITIALIZE_OUTPUT(UnityGI, gi);
                gi.light.color = _LightColor0.rgb * atten; gi.light.dir = normalize(UnityWorldSpaceLightDir(i.w)); float4 c = LightingStandard(o, normalize(_WorldSpaceCameraPos - i.w), gi); UNITY_APPLY_FOG(i.fogCoord, c); return float4(c.rgb, 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            struct v2s { V2F_SHADOW_CASTER; };
            v2s vertShadow (appdata_base v) { v2s o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 fragShadow (v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
