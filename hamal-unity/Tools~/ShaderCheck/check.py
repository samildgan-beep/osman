"""Shader'ları Unity'nin kendi CGIncludes dosyalarıyla, bütün ışık türleri için derler (glslangValidator).
   Kullanım: python3 check.py <Unity>/Editor/Data/CGIncludes"""
import re, subprocess, os, sys, tempfile
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/Hamal/Resources');I=sys.argv[1];X=tempfile.mkdtemp()
base='#define SHADER_API_D3D11 1\n#define SHADER_TARGET 50\n#define UNITY_VERSION 60000085\n#define UNITY_REVERSED_Z 1\n#define UNITY_COMPILER_HLSL 1\n#define UNITY_PBS_USE_BRDF1 1\n#define UNITY_SPECCUBE_BLENDING 1\n#define UNITY_SPECCUBE_BOX_PROJECTION 1\n#define UNITY_ENABLE_REFLECTION_BUFFERS 1\n#define UNITY_USE_DITHER_MASK_FOR_ALPHABLENDED_SHADOWS 1\n%s\n#include "HLSLSupport.cginc"\n#include "UnityShaderVariables.cginc"\n#include "UnityShaderUtilities.cginc"\n'
jobs=[];n=0
def add(name,defs,body,fe,ve):
  global n
  src=base%'\n'.join('#define %s 1'%d for d in defs.split())+re.sub(r'^\s*#pragma.*$','',body,flags=re.M)
  f=f'{X}/t{n}.hlsl';n+=1
  p=subprocess.run(['gcc','-E','-P','-x','c','-I'+I,'-I'+R,'-undef','-'],input=src,capture_output=True,text=True)
  if p.returncode: print('CPP',name,defs,p.stderr[:400])
  open(f,'w').write(p.stdout.encode('ascii','ignore').decode());
  jobs.extend((name,defs,f,e,k) for e,k in ((fe,'frag'),(ve,'vert')) if e)
files=[R+'/'+f for f in sorted(os.listdir(R)) if f.endswith('.shader')]
for path in files:
  t=open(path).read();inc=''.join(re.findall(r'CGINCLUDE(.*?)ENDCG',t,re.S))
  for q in re.findall(r'CGPROGRAM(.*?)ENDCG',t,re.S):
    b=inc+q;nm=os.path.basename(path)
    if '#pragma surface' in q:
      s='#include "UnityCG.cginc"\n#include "Lighting.cginc"\n#include "UnityPBSLighting.cginc"\n#define INTERNAL_DATA half3 internalSurfaceTtoW0; half3 internalSurfaceTtoW1; half3 internalSurfaceTtoW2;\n#define WorldNormalVector(data,normal) fixed3(dot(data.internalSurfaceTtoW0,normal), dot(data.internalSurfaceTtoW1,normal), dot(data.internalSurfaceTtoW2,normal))\n'+re.sub(r': (COLOR|VFACE);',';',b)
      L='LightingHuman' if 'LightingHuman' in b else 'LightingStandard'
      flds=re.search(r'struct Input\s*\{(.*?)\};',s,re.S)[1]
      s+='\nstruct VV{float4 sp:SV_Position; float4 a:TEXCOORD0,b:TEXCOORD1,c:TEXCOORD2,d:TEXCOORD3,e:TEXCOORD4,f:TEXCOORD5;};\nfloat4 mainx(VV v):SV_Target{Input i=(Input)0;'+('i.p=v.a.xyz;i.q=v.b.xyz;i.tint=v.c;i.internalSurfaceTtoW0=v.d.xyz;i.internalSurfaceTtoW1=v.e.xyz;i.internalSurfaceTtoW2=v.f.xyz;' if 'tint' in flds else 'i.uv_MainTex=v.a.xy;i.viewDir=v.b.xyz;i.facing=v.c.x;')+'SurfaceOutputStandard o=(SurfaceOutputStandard)0; surf(i,o); UnityGI g=(UnityGI)0; g.light.color=v.d.xyz; g.light.dir=v.e.xyz; return '+L+'(o,v.f.xyz,g);}'
      add(nm,'UNITY_PASS_FORWARDBASE DIRECTIONAL',s,'mainx',None);continue
    fe,ve=re.search(r'#pragma fragment (\w+)',q)[1],re.search(r'#pragma vertex (\w+)',q)[1]
    if 'fwdbase' in q: vs=['UNITY_PASS_FORWARDBASE DIRECTIONAL LIGHTPROBE_SH','UNITY_PASS_FORWARDBASE DIRECTIONAL LIGHTPROBE_SH SHADOWS_SCREEN FOG_EXP2']
    elif 'fwdadd' in q: vs=['UNITY_PASS_FORWARDADD '+x for x in('POINT FOG_EXP2','SPOT FOG_EXP2','SPOT SHADOWS_DEPTH SHADOWS_SOFT FOG_EXP2','DIRECTIONAL','POINT SHADOWS_CUBE SHADOWS_SOFT')]
    elif 'shadowcaster' in q: vs=['UNITY_PASS_SHADOWCASTER SHADOWS_DEPTH','UNITY_PASS_SHADOWCASTER SHADOWS_CUBE']
    elif 'multi_compile_fog' in q: vs=['','FOG_EXP2']
    else: vs=['']
    for v in vs: add(nm,v,b,fe,ve)
bad=0
for name,defs,f,e,k in jobs:
  r=subprocess.run(['glslangValidator','-D','-V','--auto-map-locations','--auto-map-bindings','-S',k,'-e',e,'-o',os.devnull,f],capture_output=True,text=True);print('HATA ' if r.returncode else 'TAMAM',name,e,defs)
  if r.returncode: bad=1;print('\n'.join([l for l in r.stdout.splitlines() if 'ERROR' in l][:6]))
sys.exit(bad)
