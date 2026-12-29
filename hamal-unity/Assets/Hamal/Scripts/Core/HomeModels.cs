using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Döşeli evlerin eşyaları: taşınmaz, yerinde durur. Ölçüler metre; ön yüz +z, sırtı duvara gelir.
    public static partial class ItemCatalog
    {
        static readonly Dictionary<string, Vector3> homeSize = new Dictionary<string, Vector3>
        {
            { "h_bed", new Vector3(1.5f,.56f,2.02f) }, { "h_dresser", new Vector3(1f,.8f,.44f) }, { "h_lamp", new Vector3(.36f,1.62f,.36f) }, { "h_toilet", new Vector3(.4f,.82f,.66f) }, { "h_tub", new Vector3(1.5f,.56f,.7f) }, { "h_basket", new Vector3(.4f,.56f,.32f) },
            { "h_closet", new Vector3(.8f,1.95f,.5f) }, { "h_pantry", new Vector3(.76f,1.86f,.38f) }, { "h_mat", new Vector3(.95f,.012f,.58f) }, { "h_wallshelf", new Vector3(.8f,.4f,.19f) }, { "h_nightlamp", new Vector3(.24f,.4f,.24f) }, { "h_tea", new Vector3(.62f,.14f,.34f) }, { "h_meal", new Vector3(.66f,.2f,.66f) }, { "h_coats", new Vector3(1f,.95f,.13f) }, { "h_photos", new Vector3(1f,.66f,.03f) }, { "h_kettle", new Vector3(.3f,.3f,.7f) }, { "h_towels", new Vector3(.5f,.62f,.09f) },
        };
        /// Duvarda ya da masa üstünde duran, çarpışmayan süs mü
        public static bool Ornament(string id) { return id == "h_nightlamp" || id == "h_tea" || id == "h_meal" || id == "h_coats" || id == "h_photos" || id == "h_kettle" || id == "h_towels" || id == "h_mat" || id == "h_wallshelf"; }
        public static Vector3 HomeSize(string id) { Vector3 s; if (homeSize.TryGetValue(id, out s)) return s; var d = Get(id); return d == null ? Vector3.zero : d.Size; }

        /// Döşeli evde duran parçanın ağı, ortasına göre. Hazır modeller dosyadan geldiği için burada yoktur.
        public static List<Box> Home(string id)
        {
            var d = Get(id); if (d != null) return Model(d, false); var s = homeSize[id]; var b = new B { X = s.x / 2, Y = s.y / 2, Z = s.z / 2 }; float X = b.X, H = s.y, Z = b.Z; var linen = C(.93f,.91f,.86f); var china = C(.96f,.96f,.95f);
            switch (id)
            {
                case "h_bed":
                    b.P(-X,.12f,-Z+.06f,X,.32f,Z,Mat.Wood,Walnut,Form.Box,.012f); foreach (int e in new[]{-1,1}) foreach (float z in new[]{-Z+.12f,Z-.08f}) b.M(e*(X-.08f),.06f,z,.06f,.12f,.06f,Mat.Wood,Walnut,Form.Taper); b.P(-X,.1f,-Z,X,1.1f,-Z+.07f,Mat.Wood,Walnut*1.1f,Form.Box,.02f); foreach (int e in new[]{-1,1}) b.P(e*.03f,.55f,-Z+.06f,e*(X-.06f),1.04f,-Z+.13f,Mat.Fabric,C(.55f,.5f,.45f),Form.Soft);
                    b.P(-X+.03f,.3f,-Z+.09f,X-.03f,.5f,Z-.03f,Mat.Fabric,linen,Form.Box,.05f); b.P(-X+.005f,.27f,-Z+.62f,X-.005f,.545f,Z-.01f,Mat.Fabric,C(.36f,.47f,.56f),Form.Box,.05f); b.P(-X+.002f,.29f,-Z+.6f,X-.002f,.556f,-Z+.82f,Mat.Fabric,linen,Form.Box,.03f); b.P(-X,.25f,Z-.62f,X,.56f,Z-.12f,Mat.Fabric,C(.74f,.4f,.3f),Form.Box,.03f); for (int i=0;i<4;i++) b.P(-X-.001f,.26f,Z-.56f+i*.11f,X+.001f,.561f,Z-.53f+i*.11f,Mat.Fabric,C(.86f,.7f,.45f),Form.Box,.02f);
                    foreach (int e in new[]{-1,1}) { b.M(e*.36f,.58f,-Z+.34f,.62f,.17f,.42f,Mat.Fabric,linen*1.03f,Form.Soft); b.Tilt(-14); } b.M(0,.63f,-Z+.5f,.42f,.15f,.34f,Mat.Fabric,C(.74f,.4f,.3f),Form.Soft); b.Tilt(-28); break;
                case "h_dresser":
                    b.P(-X,H-.03f,-Z,X,H,Z,Mat.Wood,Oak,Form.Box,.008f); b.P(-X+.015f,.09f,-Z+.005f,X-.015f,H-.03f,Z-.024f,Mat.Wood,Oak*.85f); foreach (int e in new[]{-1,1}) foreach (int t in new[]{-1,1}) b.M(e*(X-.06f),.05f,t*(Z-.06f),.045f,.1f,.045f,Mat.Wood,Walnut,Form.Taper); for (int r=0;r<3;r++) foreach (int e in new[]{0,1}) { float x0=-X+.025f+e*(X-.02f), y0=.105f+r*.221f; b.Panel(x0,y0,x0+X-.032f,y0+.21f,Z-.004f,Oak*1.05f,.026f); b.Knob(x0+(X-.032f)/2,y0+.105f,Z+.012f,.014f,Brass); }
                    b.M(0,H+.44f,-Z+.03f,.62f,.82f,.03f,Mat.Wood,Oak*.8f,Form.CylZ,.006f); b.M(0,H+.44f,-Z+.046f,.55f,.75f,.012f,Mat.Metal,C(.93f,.95f,.96f),Form.CylZ,.003f); b.M(-.32f,H+.065f,.04f,.05f,.13f,.05f,Mat.Glass,C(.9f,.6f,.7f),Form.CylY,.008f); b.M(-.32f,H+.145f,.04f,.026f,.03f,.026f,Mat.Metal,Brass,Form.CylY,.004f); b.M(-.24f,H+.045f,.08f,.045f,.09f,.045f,Mat.Enamel,C(.35f,.5f,.6f),Form.CylY,.008f); b.P(.2f,H,-.06f,.4f,H+.08f,.08f,Mat.Wood,Walnut*1.2f,Form.Box,.01f); b.P(.29f,H+.035f,.08f,.31f,H+.055f,.085f,Mat.Metal,Brass); b.P(-.42f,H,-.17f,.42f,H+.003f,.17f,Mat.Fabric,linen,Form.Box,-1); break;
                case "h_lamp":
                    b.M(0,.015f,0,.28f,.03f,.28f,Mat.Metal,Brass*.8f,Form.CylY,.008f); b.M(0,.68f,0,.024f,1.3f,.024f,Mat.Metal,Brass*.8f,Form.CylY); b.M(0,1.44f,0,.36f,.34f,.36f,Mat.Fabric,C(.93f,.85f,.68f),Form.Cone,.01f); b.M(0,1.275f,0,.27f,.012f,.27f,Mat.Glow,C(1,.82f,.55f)*.8f,Form.CylY,.002f); b.M(0,1.612f,0,.22f,.012f,.22f,Mat.Glow,C(1,.82f,.55f)*.6f,Form.CylY,.002f); b.M(.1f,1.18f,0,.004f,.16f,.004f,Mat.Metal,Brass,Form.CylY); break;
                case "h_toilet":
                    b.P(-.19f,.4f,-Z,.19f,.8f,-Z+.18f,Mat.Enamel,china,Form.Box,.025f); b.P(-.2f,.78f,-Z,.2f,.82f,-Z+.19f,Mat.Enamel,china,Form.Box,.012f); b.M(0,.822f,-Z+.095f,.05f,.012f,.05f,Mat.Metal,Steel,Form.CylY,.003f); b.M(0,.17f,-.02f,.24f,.34f,.4f,Mat.Enamel,china*.98f,Form.Cone,.02f); b.M(0,.31f,.06f,.37f,.24f,.53f,Mat.Enamel,china,Form.Ball); b.M(0,.41f,.06f,.38f,.035f,.52f,Mat.Enamel,china*.97f,Form.CylY,.012f); b.M(0,.434f,.06f,.37f,.018f,.5f,Mat.Enamel,china,Form.CylY,.008f); break;
                case "h_tub":
                    b.P(-X,0,-Z,X,.5f,Z,Mat.Enamel,china*.97f,Form.Box,.03f); foreach (int e in new[]{-1,1}) { b.P(-X,.48f,e*(Z-.07f),X,.56f,e*Z,Mat.Enamel,china,Form.Box,.02f); b.P(e*(X-.08f),.48f,-Z,e*X,.56f,Z,Mat.Enamel,china,Form.Box,.02f); } b.P(-X+.08f,.5f,-Z+.07f,X-.08f,.512f,Z-.07f,Mat.Glass,C(.6f,.82f,.88f),Form.Box,-1); b.P(-X+.08f,.5f,-Z+.07f,X-.08f,.505f,Z-.07f,Mat.Enamel,C(.78f,.87f,.9f),Form.Box,-1);
                    b.M(-X+.04f,.67f,0,.03f,.22f,.03f,Mat.Metal,Steel,Form.CylY); b.M(-X+.1f,.77f,0,.15f,.026f,.026f,Mat.Metal,Steel,Form.CylX,.005f); b.M(X-.25f,.6f,-Z+.035f,.05f,.13f,.05f,Mat.Enamel,C(.3f,.6f,.5f),Form.CylY,.01f); b.M(X-.33f,.59f,-Z+.035f,.05f,.11f,.05f,Mat.Enamel,C(.9f,.6f,.3f),Form.CylY,.01f); b.P(X-.7f,.2f,Z-.004f,X-.35f,.57f,Z+.014f,Mat.Fabric,C(.8f,.5f,.42f),Form.Box,.006f); break;
                case "h_basket":
                    b.M(0,.25f,0,.4f,.5f,.32f,Mat.Wood,C(.72f,.56f,.36f),Form.Box,.04f); for (int i=0;i<6;i++) b.M(0,.05f+i*.08f,0,.404f,.012f,.324f,Mat.Wood,C(.55f,.4f,.24f),Form.Box,.04f); b.M(-.05f,.5f,0,.26f,.12f,.24f,Mat.Fabric,C(.35f,.5f,.68f),Form.Soft); b.M(.08f,.51f,.03f,.2f,.1f,.2f,Mat.Fabric,linen,Form.Soft); break;
                case "h_closet":
                    b.P(-X+.01f,.07f,-Z+.004f,X-.01f,H-.04f,Z-.02f,Mat.Wood,Oak*.9f); b.P(-X+.02f,0,-Z+.02f,X-.02f,.07f,Z-.04f,Mat.Wood,Oak*.6f); b.P(-X,H-.04f,-Z,X,H,Z,Mat.Wood,Oak,Form.Box,.01f); foreach (int e in new[]{0,1}) { float x0=-X+.014f+e*(X-.012f); b.Panel(x0,.08f,x0+X-.016f,1f,Z-.004f,Oak*1.05f,.05f); b.Panel(x0,1.01f,x0+X-.016f,H-.05f,Z-.004f,Oak*1.05f,.05f); b.Handle(e==0?-.035f:.035f,1f,Z+.012f,.18f,true,Brass); } break;
                case "h_pantry":
                {
                    b.P(-X,.05f,-Z,X,.86f,Z-.02f,Mat.Wood,White*.98f); b.P(-X+.02f,0,-Z,X-.02f,.05f,Z-.04f,Mat.Wood,Walnut); b.P(-X-.008f,.86f,-Z,X+.008f,.885f,Z,Mat.Wood,Walnut*1.2f,Form.Box,.006f); foreach (int e in new[]{0,1}) { float x0=-X+.012f+e*(X-.01f); b.Panel(x0,.06f,x0+X-.016f,.85f,Z-.004f,White,.05f); b.Knob(e==0?-.05f:.05f,.62f,Z+.012f,.014f,Brass); }
                    foreach (int e in new[]{-1,1}) b.P(e*(X-.022f),.885f,-Z,e*X,H,Z-.1f,Mat.Wood,White); b.P(-X,.885f,-Z,X,H,-Z+.012f,Mat.Wood,White*.92f); b.P(-X-.008f,H-.03f,-Z,X+.008f,H,Z-.09f,Mat.Wood,Walnut*1.2f,Form.Box,.006f); for (int i=1;i<3;i++) b.P(-X+.02f,.885f+i*.315f,-Z,X-.02f,.905f+i*.315f,Z-.11f,Mat.Wood,White);
                    for (int i=0;i<3;i++) { float y=.905f+i*.315f-(i==0?.02f:0); if (i==1) for (int k=0;k<4;k++) { b.M(-.27f+k*.18f,y+.055f,-.03f,.08f,.11f,.08f,Mat.Glass,C(.95f,.96f,.96f),Form.CylY,.008f); b.M(-.27f+k*.18f,y+.045f,-.03f,.07f,.08f,.07f,Mat.Enamel,k==0?C(.75f,.4f,.15f):k==1?C(.93f,.88f,.72f):k==2?C(.35f,.2f,.12f):C(.55f,.6f,.25f),Form.CylY,.006f); b.M(-.27f+k*.18f,y+.12f,-.03f,.075f,.02f,.075f,Mat.Metal,Brass,Form.CylY,.004f); }
                        else if (i==0) { for (int k=0;k<6;k++) b.M(-.2f,y+.01f+k*.013f,-.03f,.2f,.01f,.2f,Mat.Enamel,k%2==0?china:C(.35f,.5f,.62f),Form.CylY,.004f); for (int k=0;k<3;k++) { b.M(.06f+k*.12f,y+.04f,-.02f,.08f,.08f,.08f,Mat.Enamel,k==1?C(.8f,.42f,.3f):china,Form.Cone,.006f); } } else { b.M(-.18f,y+.08f,-.03f,.16f,.16f,.16f,Mat.Enamel,C(.3f,.5f,.55f),Form.Ball); b.M(.16f,y+.09f,-.03f,.22f,.18f,.16f,Mat.Wood,C(.72f,.56f,.36f),Form.Box,.03f); } } break;
                }
                case "h_mat":
                    b.P(-X,0,-Z,X,.008f,Z,Mat.Fabric,C(.55f,.62f,.6f),Form.Box,-1); b.P(-X+.05f,.001f,-Z+.05f,X-.05f,.0095f,Z-.05f,Mat.Fabric,linen,Form.Box,-1); b.P(-X+.08f,.001f,-Z+.08f,X-.08f,.011f,Z-.08f,Mat.Fabric,C(.55f,.62f,.6f),Form.Box,-1); break;
                case "h_wallshelf":
                {
                    b.P(-X,.06f,-Z,X,.085f,Z,Mat.Wood,Walnut*1.15f,Form.Box,.005f); foreach (int e in new[]{-1,1}) b.P(e*.28f-.01f,0,-Z,e*.28f+.01f,.06f,Z-.05f,Mat.Metal,Dark*1.5f,Form.Box,.004f); Color[] k = { C(.62f,.16f,.14f), C(.16f,.3f,.45f), C(.8f,.68f,.42f), C(.18f,.36f,.26f), C(.85f,.82f,.75f) }; float x=-X+.05f; for (int i=0;i<9;i++) { float w=.02f+(i*7%5)*.006f, h=.17f+(i*3%4)*.02f; b.P(x,.085f,-Z+.02f,x+w-.001f,.085f+h,Z-.03f,Mat.Cardboard,k[i%5],Form.Box,.002f); x += w; }
                    b.M(.24f,.135f,0,.12f,.1f,.12f,Mat.Concrete,C(.8f,.45f,.3f),Form.Cone,.006f); for (int i=0;i<9;i++) { b.M(.24f+Mathf.Sin(i*2.4f)*.05f,.23f+(i%3)*.03f,Mathf.Cos(i*2.4f)*.035f,.05f,.13f,.02f,Mat.Leaf,C(.25f,.5f,.2f),Form.Ball); b.Tilt(0,i*40,Mathf.Sin(i*2.4f)*-35); } break;
                }
                case "h_nightlamp":
                    b.M(0,.09f,0,.13f,.18f,.13f,Mat.Enamel,C(.3f,.5f,.55f),Form.Ball); b.M(0,.2f,0,.02f,.08f,.02f,Mat.Metal,Brass,Form.CylY); b.M(0,.31f,0,.24f,.17f,.24f,Mat.Fabric,C(.93f,.87f,.74f),Form.Cone,.006f); b.M(0,.228f,0,.17f,.01f,.17f,Mat.Glow,C(1,.82f,.55f)*.8f,Form.CylY,.002f); break;
                case "h_tea":
                    b.M(0,.01f,0,.42f,.02f,.3f,Mat.Metal,Steel,Form.CylY,.006f); foreach (int e in new[]{-1,1}) { b.M(e*.1f,.024f,.03f,.1f,.008f,.1f,Mat.Enamel,china,Form.CylY,.003f); b.M(e*.1f,.066f,.03f,.052f,.076f,.052f,Mat.Glass,C(.95f,.97f,.98f),Form.Cone,.004f); b.M(e*.1f,.06f,.03f,.042f,.058f,.042f,Mat.Enamel,C(.55f,.14f,.04f),Form.Cone,.004f); } b.M(0,.05f,-.08f,.08f,.06f,.08f,Mat.Enamel,C(.85f,.86f,.9f),Form.Ball); b.P(.22f,0,-.14f,.31f,.014f,.02f,Mat.Rubber,Dark,Form.Box,.004f); b.P(-.31f,0,-.1f,-.22f,.02f,.06f,Mat.Cardboard,C(.7f,.25f,.2f),Form.Box,.002f); break;
                case "h_meal":
                    b.M(0,.003f,0,.62f,.006f,.62f,Mat.Fabric,C(.86f,.3f,.26f),Form.CylY,-1); b.M(0,.007f,0,.5f,.004f,.5f,Mat.Fabric,linen,Form.CylY,-1); foreach (int e in new[]{-1,1}) { b.M(0,.018f,e*.2f,.22f,.016f,.22f,Mat.Enamel,china,Form.CylY,.006f); b.M(0,.028f,e*.2f,.15f,.012f,.15f,Mat.Enamel,C(.94f,.94f,.92f),Form.CylY,.004f); foreach (int k in new[]{-1,1}) b.P(k*.14f-.007f,.009f,e*.2f-.08f,k*.14f+.007f,.014f,e*.2f+.08f,Mat.Metal,Steel,Form.Box,.002f); b.M(e*.2f,.06f,.02f,.06f,.11f,.06f,Mat.Glass,C(.85f,.94f,.97f),Form.Cone,.004f); }
                    b.M(0,.05f,0,.2f,.08f,.2f,Mat.Wood,Oak*.8f,Form.Ball); for (int i=0;i<4;i++) b.M(Mathf.Sin(i*1.6f)*.045f,.09f,Mathf.Cos(i*1.6f)*.045f,.07f,.07f,.07f,Mat.Enamel,i%2==0?C(.8f,.14f,.1f):C(.95f,.6f,.12f),Form.Ball); break;
                case "h_coats":
                {
                    b.P(-X,.84f,-Z,X,.95f,-Z+.025f,Mat.Wood,Walnut*1.2f,Form.Box,.006f); Color[] k = { C(.2f,.28f,.4f), C(.62f,.22f,.18f), C(.55f,.47f,.34f) }; for (int i=0;i<5;i++) { float x=-.4f+i*.2f; b.M(x,.86f,-Z+.05f,.018f,.018f,.06f,Mat.Metal,Brass,Form.CylZ); b.M(x,.87f,-Z+.08f,.03f,.03f,.03f,Mat.Metal,Brass,Form.Ball); }
                    for (int i=0;i<3;i++) { float x=-.4f+i*.4f, h=.62f+i*.09f; b.M(x,.86f-h/2,0,.3f,h,.1f,Mat.Fabric,k[i],Form.Soft); foreach (int e in new[]{-1,1}) { b.M(x+e*.15f,.83f-h*.4f,-.005f,.085f,h*.72f,.075f,Mat.Fabric,k[i]*.92f,Form.Soft); b.Tilt(0,0,e*5); } b.P(x-.004f,.84f-h,.044f,x+.004f,.8f,.052f,Mat.Fabric,k[i]*.6f); } break;
                }
                case "h_photos":
                {
                    float[] p = { -.5f,.22f,.3f,.4f, -.14f,.0f,.3f,.24f, -.14f,.3f,.24f,.34f, .22f,.12f,.28f,.36f }; Color[] k = { C(.55f,.62f,.68f), C(.72f,.6f,.45f), C(.45f,.52f,.4f), C(.65f,.5f,.48f) }; for (int i=0;i<4;i++) { float x=p[i*4], y=p[i*4+1], w=p[i*4+2], h=p[i*4+3]; b.P(x,y,-Z,x+w,y+h,Z-.006f,Mat.Wood,i%2==0?Walnut:Dark*1.5f,Form.Box,.005f); b.P(x+.018f,y+.018f,Z-.007f,x+w-.018f,y+h-.018f,Z-.004f,Mat.Enamel,White,Form.Box,-1); b.P(x+.045f,y+.045f,Z-.005f,x+w-.045f,y+h-.045f,Z-.002f,Mat.Enamel,k[i],Form.Box,-1);
                        for (int q=0;q<2+i%2;q++) { float cx=x+w/2+(q-(1+i%2)/2f)*.062f, cy=y+h*.42f+(q%2)*.02f; b.M(cx,cy-.03f,Z-.002f,.07f,.075f,.002f,Mat.Fabric,q%2==0?C(.25f,.3f,.45f):C(.75f,.35f,.32f),Form.CylZ,-1); b.M(cx,cy+.03f,Z-.0015f,.042f,.05f,.002f,Mat.Enamel,C(.85f,.66f,.54f),Form.CylZ,-1); b.M(cx,cy+.047f,Z-.001f,.046f,.025f,.002f,Mat.Fabric,C(.2f,.13f,.09f),Form.CylZ,-1); } } break;
                }
                case "h_kettle":
                    // Tezgâh üstü: demlik, ekmek kutusu, baharatlar; z boyunca dizilir
                    b.M(0,.09f,.24f,.17f,.16f,.17f,Mat.Metal,Steel,Form.Cone,.02f); b.M(0,.22f,.24f,.12f,.11f,.12f,Mat.Enamel,C(.92f,.92f,.9f),Form.Ball); b.M(0,.285f,.24f,.022f,.022f,.022f,Mat.Rubber,Dark,Form.Ball); b.M(0,.11f,.345f,.02f,.1f,.05f,Mat.Rubber,Dark,Form.Box,.008f); b.M(0,.13f,.145f,.022f,.09f,.022f,Mat.Metal,Steel,Form.CylY); b.Tilt(-40);
                    b.M(0,.085f,-.18f,.24f,.17f,.32f,Mat.Wood,Oak,Form.Box,.03f); b.M(-.122f,.09f,-.18f,.012f,.02f,.1f,Mat.Metal,Brass,Form.CylZ); for (int i=0;i<3;i++) { b.M(.06f,.05f,.06f+i*.001f-.055f*i+.03f,.045f,.1f,.045f,Mat.Glass,C(.95f,.95f,.95f),Form.CylY,.006f); b.M(.06f,.035f,.06f-.054f*i+.03f,.038f,.06f,.038f,Mat.Enamel,i==0?C(.7f,.12f,.06f):i==1?C(.3f,.36f,.14f):C(.8f,.55f,.12f),Form.CylY,.004f); } break;
                case "h_towels":
                    b.M(0,.6f,-.01f,.5f,.018f,.018f,Mat.Metal,Steel,Form.CylX); foreach (int e in new[]{-1,1}) b.M(e*.24f,.6f,-Z+.02f,.03f,.03f,.05f,Mat.Metal,Steel,Form.CylZ); b.P(-.21f,.06f,-.026f,-.02f,.615f,.012f,Mat.Fabric,C(.42f,.6f,.62f),Form.Box,.012f); b.P(.02f,.16f,-.026f,.21f,.615f,.012f,Mat.Fabric,C(.9f,.82f,.66f),Form.Box,.012f); break;
            }
            for (int i = 0; i < b.O.Count; i++) { var o = b.O[i]; o.C.y -= H / 2; b.O[i] = o; } return b.O;
        }
    }
}
