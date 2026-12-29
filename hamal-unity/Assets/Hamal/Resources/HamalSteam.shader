Shader "Hamal/Steam"
{
    // Yemek buharı: kameraya dönük yumuşak bulutçuklar. uv: bulutçuk içindeki yer, uv2: gürültü kayması ve dönüş. _Lit: mutfağın aydınlığı.
    Properties { _Lit ("Aydınlık", Float) = 1  _Ceil ("Tavan yüksekliği", Float) = 100 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Lit, _Ceil;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; fixed4 c : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; float3 w : TEXCOORD2; fixed4 c : COLOR; UNITY_FOG_COORDS(3) };
            v2f vert (appdata i)
            {
                v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.w = mul(unity_ObjectToWorld, i.vertex).xyz; o.uv = i.uv; o.k = i.uv2; o.c = i.c; UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            float hash (float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 43758.5); }
            float noise (float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y); }
            fixed4 frag (v2f i) : SV_Target
            {
                float s = sin(i.k.y), c = cos(i.k.y); float2 q = float2(i.uv.x * c - i.uv.y * s, i.uv.x * s + i.uv.y * c); float n = noise(q * 2.2 + i.k.x) * .65 + noise(q * 4.7 - i.k.x) * .35;
                float r = saturate(1 - dot(i.uv, i.uv)); float a = r * r * saturate(n * 1.9 - .25) * i.c.a;
                a *= saturate((_Ceil - i.w.y) * 5) * saturate((distance(_WorldSpaceCameraPos, i.w) - .15) * 2.5);
                fixed4 o = fixed4(i.c.rgb * _Lit * lerp(.62, 1.04, n), a); UNITY_APPLY_FOG(i.fogCoord, o); return o;
            }
            ENDCG
        }
    }
}
