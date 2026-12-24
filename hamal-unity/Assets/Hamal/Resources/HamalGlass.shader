Shader "Hamal/Glass"
{
    Properties { _Alpha ("Saydamlık", Range(0,1)) = .25  _Tint ("Renk", Color) = (1,1,1,1)  _Pulse ("Hedef parıltısı", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Alpha, _Pulse; fixed4 _Tint;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; float3 w : TEXCOORD2; fixed4 c : COLOR; UNITY_FOG_COORDS(3) };
            v2f vert (appdata_full i)
            {
                v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.w = mul(unity_ObjectToWorld, i.vertex).xyz; o.n = UnityObjectToWorldNormal(i.normal);
                o.v = _WorldSpaceCameraPos - o.w; o.c = i.color * _Tint; UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(i.v); float f = pow(1 - abs(dot(n, v)), 3);
                half4 env = UNITY_SAMPLE_TEXCUBE(unity_SpecCube0, reflect(-v, n)); float3 r = DecodeHDR(env, unity_SpecCube0_HDR);
                float band = _Pulse * (.35 + .35 * sin(i.w.y * 14 - _Time.y * 4));
                fixed4 c = fixed4(lerp(i.c.rgb, r, saturate(f) * (1 - _Pulse)) + band * i.c.rgb, saturate(_Alpha + f * .5 + band * .3) * i.c.a);
                UNITY_APPLY_FOG(i.fogCoord, c); return c;
            }
            ENDCG
        }
    }
}
