"""Shader'ların sözdizimini Unity açmadan denetler: UnityCG yerine küçük taklitler koyup glslangValidator ile HLSL derler.
   Unity'nin kendi yüzey shader üretimini denemez."""
import os, re, subprocess, sys, tempfile
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Hamal/Resources')
STUB = '''
#define fixed4 float4
#define fixed3 float3
#define fixed float
#define half4 float4
#define half3 float3
#define half2 float2
#define half float
Texture2D _t; SamplerState _s; struct sampler2D_ { int i; };
#define sampler2D static sampler2D_
float4 tex2D(sampler2D_ s, float2 u) { return _t.SampleLevel(_s, u, 0); }
float4x4 unity_ObjectToWorld, unity_WorldToObject, unity_MatrixVP; float4 _Time, _ProjectionParams, _WorldSpaceLightPos0, _LightColor0; float3 _WorldSpaceCameraPos;
struct appdata_base { float4 vertex : POSITION; float3 normal : NORMAL; float4 texcoord : TEXCOORD0; };
struct appdata_full { float4 vertex : POSITION; float4 tangent : TANGENT; float3 normal : NORMAL; float4 texcoord : TEXCOORD0; float4 color : COLOR; };
struct appdata_img { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; };
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
float4 UnityObjectToClipPos(float4 v) { return mul(unity_MatrixVP, mul(unity_ObjectToWorld, v)); } float4 UnityObjectToClipPos(float3 v) { return UnityObjectToClipPos(float4(v, 1)); }
float3 UnityObjectToWorldNormal(float3 n) { return normalize(mul((float3x3)unity_ObjectToWorld, n)); }
float3 UnityWorldSpaceViewDir(float3 p) { return _WorldSpaceCameraPos - p; } float3 GammaToLinearSpace(float3 c) { return c * c; }
void DecodeDepthNormal(float4 e, out float d, out float3 n) { d = e.z; n = e.xyz; }
v2f_img vert_img(appdata_img v) { v2f_img o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
struct SurfaceOutputStandard { float3 Albedo; float3 Normal; float3 Emission; float Metallic; float Smoothness; float Occlusion; float Alpha; };
struct UnityLight { float3 color; float3 dir; }; struct UnityGI { UnityLight light; }; struct UnityGIInput { UnityLight light; };
float4 LightingStandard(SurfaceOutputStandard s, float3 v, UnityGI g) { return float4(s.Albedo * g.light.color, 1); } void LightingStandard_GI(SurfaceOutputStandard s, UnityGIInput d, inout UnityGI g) {}
TextureCube _c; float4 unity_SpecCube0_HDR; float3 DecodeHDR(float4 a, float4 b) { return a.rgb; }
#define UNITY_SAMPLE_TEXCUBE_LOD(t, d, l) _c.SampleLevel(_s, d, l)
#define UNITY_SAMPLE_TEXCUBE(t, d) _c.SampleLevel(_s, d, 0)
#define UNITY_INITIALIZE_OUTPUT(T, o) o = (T)0
#define INTERNAL_DATA float3 _td;
float3 WNV(float3 w, float3 n) { return w * n; }
#define WorldNormalVector(I, n) WNV(I.worldNormal, n)
#define UNITY_FOG_COORDS(i) float fc : TEXCOORD7;
#define UNITY_TRANSFER_FOG(o, p)
#define UNITY_APPLY_FOG(a, b)
'''
bad = 0
def comp(name, src, entry, stage):
    global bad
    with tempfile.NamedTemporaryFile('w', suffix='.hlsl', delete=False) as f: f.write(src)
    r = subprocess.run(['glslangValidator', '-D', '-V', '-S', stage, '-e', entry, '-o', os.devnull, f.name], capture_output=True, text=True); os.unlink(f.name); ok = r.returncode == 0; bad += not ok
    print(('TAMAM ' if ok else 'HATA  ') + name + ' ' + entry); 
    if not ok: print('\n'.join(l for l in r.stdout.splitlines() if 'ERROR' in l)[:1500])
def clean(s):
    s = re.sub(r'#include "HamalPattern.cginc"', lambda m: open(R + '/HamalPattern.cginc').read(), s); return re.sub(r'^\s*#(include|pragma).*$', '', s, flags=re.M)
for f in sorted(os.listdir(R)):
    if not f.endswith('.shader'): continue
    t = open(f'{R}/{f}').read(); inc = ''.join(re.findall(r'CGINCLUDE(.*?)ENDCG', t, re.S))
    for p in re.findall(r'CGPROGRAM(.*?)ENDCG', t, re.S):
        src = STUB + clean(inc + p).replace(': VFACE', ': TEXCOORD5')
        if '#pragma surface' in p:
            src = re.sub(r'(struct Input \{)(.*?)(\})', lambda m: m[1] + re.sub(r'(float\d?) (p|q|uv_MainTex|viewDir|worldNormal);', r'\1 \2 : TEXC_\2;', m[2]).replace('_td;', '_td;') + m[3], src, flags=re.S)
            for i, n in enumerate(['p', 'q', 'uv_MainTex', 'viewDir', 'worldNormal']): src = src.replace('TEXC_' + n + ';', f'TEXCOORD{i};')
            src = src.replace('float3 _td;', 'float3 _td : TEXCOORD6;') + '\nfloat4 _main(Input i) : SV_Target { SurfaceOutputStandard o = (SurfaceOutputStandard)0; surf(i, o); UnityGI g = (UnityGI)0; return float4(o.Albedo + o.Normal + o.Emission, o.Smoothness); }'; comp(f, src, '_main', 'frag')
        else:
            comp(f, src, re.search(r'#pragma fragment (\w+)', p)[1], 'frag'); comp(f, src, re.search(r'#pragma vertex (\w+)', p)[1], 'vert')
sys.exit(bad > 0)
