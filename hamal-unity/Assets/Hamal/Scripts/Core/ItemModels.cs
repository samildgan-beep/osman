using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Eşyaların ayrıntılı modelleri. Koordinatlar metre, eşya merkezine göre; her parça eşyanın çarpışma kutusunda kalır.
    public static partial class ItemCatalog
    {
        static readonly Color Oak = C(.66f,.46f,.27f), Walnut = C(.38f,.23f,.14f), White = C(.93f,.93f,.91f), Dark = C(.07f,.075f,.085f), Steel = C(.72f,.74f,.76f), Brass = C(.84f,.64f,.3f), Shadow = C(.12f,.09f,.07f);
        static Color C(float r, float g, float b) { return new Color(r, g, b, 1); }

        sealed class B
        {
            public readonly List<Box> O = new List<Box>(); public float X, Y, Z;
            /// Köşeden köşeye parça
            public void P(float x0, float y0, float z0, float x1, float y1, float z1, Mat m, Color c, Form f = Form.Box, float bev = 0) { O.Add(Box.MinMax(Mathf.Min(x0,x1), Mathf.Min(y0,y1), Mathf.Min(z0,z1), Mathf.Max(x0,x1), Mathf.Max(y0,y1), Mathf.Max(z0,z1), m, c, Solid.Visual).As(f, bev)); }
            /// Merkez + ölçü
            public void M(float x, float y, float z, float sx, float sy, float sz, Mat m, Color c, Form f = Form.Box, float bev = 0) { O.Add(new Box(new Vector3(x,y,z), new Vector3(sx,sy,sz), m, c, Solid.Visual).As(f, bev)); }
            public void Tilt(float pitch, float yaw = 0, float roll = 0) { var b = O[O.Count-1]; b.Pitch = pitch; O[O.Count-1] = b.Turn(yaw, roll); }
            public void Knob(float x, float y, float z, float r, Color c) { M(x, y, z - r*.6f, r*.9f, r*.9f, r*1.2f, Mat.Metal, c, Form.CylZ); M(x, y, z - r*.35f, r*2, r*2, r*.7f, Mat.Metal, c, Form.Ball); }
            /// Yatay/dikey çubuk kulp
            public void Handle(float x, float y, float z, float len, bool vert, Color c)
            {
                float d = .028f; if (vert) { M(x, y, z - .008f, .014f, len, .014f, Mat.Metal, c, Form.CylY, .003f); M(x, y+len*.38f, z-d/2-.004f, .01f, .01f, d, Mat.Metal, c, Form.CylZ); M(x, y-len*.38f, z-d/2-.004f, .01f, .01f, d, Mat.Metal, c, Form.CylZ); }
                else { M(x, y, z - .008f, len, .014f, .014f, Mat.Metal, c, Form.CylX, .003f); M(x+len*.38f, y, z-d/2-.004f, .01f, .01f, d, Mat.Metal, c, Form.CylZ); M(x-len*.38f, y, z-d/2-.004f, .01f, .01f, d, Mat.Metal, c, Form.CylZ); }
            }
            public void Feet(float dx, float dz, float r, float h, Mat m, Color c, Form f = Form.Taper) { foreach (int a in new[]{-1,1}) foreach (int b in new[]{-1,1}) M(a*(X-dx), -Y+h/2, b*(Z-dz), r*2, h, r*2, m, c, f); }
            /// Aynalı kapak: çerçeve + içeri çökük göbek
            public void Panel(float x0, float y0, float x1, float y1, float z, Color c, float rail)
            {
                P(x0, y0, z-.018f, x1, y1, z-.008f, Mat.Wood, c*.93f); P(x0, y0, z-.018f, x0+rail, y1, z, Mat.Wood, c, Form.Box, .003f); P(x1-rail, y0, z-.018f, x1, y1, z, Mat.Wood, c, Form.Box, .003f); P(x0+rail, y0, z-.018f, x1-rail, y0+rail, z, Mat.Wood, c, Form.Box, .003f); P(x0+rail, y1-rail, z-.018f, x1-rail, y1, z, Mat.Wood, c, Form.Box, .003f); P(x0+rail+.018f, y0+rail+.018f, z-.012f, x1-rail-.018f, y1-rail-.018f, z-.004f, Mat.Wood, c, Form.Box, .004f);
            }
        }

        /// Üreticinin koyduğu tutamaklar (eşya çerçevesinde): kolinin el delikleri, yatağın kayışları.
        public static Vector3[] Handles(ItemDef d)
        {
            float X = d.Size.x / 2, Y = d.Size.y / 2, Z = d.Size.z / 2; if (d.Id == "box" || d.Id == "books") return new[] { new Vector3(-X, Y * .35f, 0), new Vector3(X, Y * .35f, 0) }; if (d.Id == "piano") return new[] { new Vector3(-.34f, 0, -Z), new Vector3(.34f, 0, -Z) }; if (d.Id == "wardrobe" || d.Id == "fridge")
            {   // Taşıma kayışı: düz yüzlü uzun eşyayı çepeçevre sarar, dört yanında tutamağı vardır
                var k = new List<Vector3>(); float a = Mathf.Min(X - .1f, .32f), b = Mathf.Min(Z - .08f, .19f); foreach (int f in new[] { -1, 1 }) foreach (int s in new[] { -1, 1 }) { k.Add(new Vector3(s * a, -.1f, f * Z)); k.Add(new Vector3(f * X, -.1f, s * b)); } return k.ToArray();
            }
            if (d.Id != "mattress") return new Vector3[0];
            var r = new List<Vector3>(); foreach (int f in new[] { -1, 1 }) foreach (int s in new[] { -1, 1 }) { r.Add(new Vector3(s * .36f, -.1f, f * Z)); r.Add(new Vector3(-.1f, s * .36f, f * Z)); r.Add(new Vector3(.1f, s * .36f, f * Z)); } return r.ToArray();
        }

        /// belt: taşıma kayışı sarılı mı (evde duran eşyada yoktur)
        public static List<Box> Model(ItemDef d, bool belt = true)
        {
            if (d.Art) return new List<Box> { new Box(Vector3.zero, d.Size, Mat.Cardboard, C(.7f,.6f,.5f), Solid.Visual) }; // ağı dosyadan gelir; bu yalnızca kapladığı yer
            var b = new B { X = d.Size.x/2, Y = d.Size.y/2, Z = d.Size.z/2 }; float X = b.X, Y = b.Y, Z = b.Z;
            switch (d.Id)
            {
                case "box": case "books":
                {
                    var c = d.Id == "box" ? C(.77f,.58f,.37f) : C(.66f,.47f,.29f); b.P(-X+.004f,-Y,-Z+.004f, X-.004f, Y-.006f, Z-.004f, Mat.Cardboard, c, Form.Box, .008f);
                    b.P(-X,Y-.007f,-Z, X, Y-.003f, -.002f, Mat.Cardboard, c*1.04f, Form.Box, .001f); b.P(-X,Y-.007f,.002f, X, Y-.003f, Z, Mat.Cardboard, c*.98f, Form.Box, .001f);
                    b.P(-X-.0005f,Y-.004f,-.028f, X+.0005f, Y, .028f, Mat.Enamel, C(.72f,.6f,.4f), Form.Box, .001f); foreach (int s in new[]{-1,1}) { b.P(s*(X-.005f),Y-.11f,-.028f, s*X, Y, .028f, Mat.Enamel, C(.72f,.6f,.4f), Form.Box, .001f); b.M(s*(X-.004f),Y*.35f,0,.008f,.03f,.1f,Mat.Rubber,Shadow,Form.Box,.012f); }
                    b.P(-X*.62f,-Y*.5f,Z-.005f, X*.05f, Y*.12f, Z, Mat.Enamel, White, Form.Box, .001f); for (int i=0;i<3;i++) b.P(-X*.55f,-Y*.06f-i*.03f,Z-.001f,-X*(.15f+.12f*i),-Y*.06f-i*.03f+.009f,Z+.0005f,Mat.Rubber,Dark,Form.Box,-1);
                    foreach (int s in new[]{0,1}) { float x = X*.45f+s*.055f; b.M(x,-Y*.3f,Z-.001f,.012f,.075f,.002f,Mat.Rubber,C(.6f,.12f,.08f),Form.Box,-1); b.M(x,-Y*.3f+.035f,Z-.001f,.026f,.026f,.002f,Mat.Rubber,C(.6f,.12f,.08f),Form.Box,-1); b.Tilt(0,0,45); } break;
                }
                case "chair":
                {
                    float seat = -.02f; foreach (int s in new[]{-1,1}) { b.M(s*(X-.022f),(-Y+seat)/2,Z-.024f,.04f,seat+Y,.04f,Mat.Wood,Oak,Form.Taper); b.P(s*(X-.04f),-Y,-Z, s*X, Y-.02f, -Z+.036f, Mat.Wood, Oak, Form.Box,.01f); b.M(s*(X-.02f),Y-.018f,-Z+.018f,.04f,.036f,.036f,Mat.Wood,Oak,Form.Ball); b.P(s*(X-.032f),-Y*.55f,-Z+.03f, s*(X-.012f), -Y*.55f+.026f, Z-.03f, Mat.Wood, Oak,Form.Box,.006f); }
                    b.P(-X+.01f,seat-.05f,-Z+.02f,X-.01f,seat,Z-.012f,Mat.Wood,Oak*.95f,Form.Box,.01f); b.P(-X+.022f,seat-.018f,-Z+.045f,X-.022f,seat+.045f,Z,Mat.Fabric,C(.7f,.28f,.2f),Form.Soft); b.P(-X+.03f,-Y*.4f,0,X-.03f,-Y*.4f+.024f,.024f,Mat.Wood,Oak,Form.CylX);
                    b.P(-X+.03f,Y-.11f,-Z+.004f,X-.03f,Y,-Z+.03f,Mat.Wood,Oak,Form.Box,.01f); b.P(-X+.03f,Y*.35f,-Z+.008f,X-.03f,Y*.35f+.045f,-Z+.028f,Mat.Wood,Oak,Form.Box,.007f); for (int i=-2;i<=2;i++) b.P(i*.066f-.009f,Y*.35f+.03f,-Z+.01f,i*.066f+.009f,Y-.1f,-Z+.026f,Mat.Wood,Oak,Form.CylY); break;
                }
                case "nightstand":
                    b.P(-X,Y-.028f,-Z,X,Y,Z,Mat.Wood,Oak,Form.Box,.008f); b.P(-X+.015f,-Y+.1f,-Z+.005f,X-.015f,Y-.028f,Z-.026f,Mat.Wood,Walnut); b.Feet(.05f,.05f,.022f,.12f,Mat.Wood,Walnut);
                    for (int i=0;i<2;i++) { float y0=-Y+.115f+i*.2f; b.Panel(-X+.03f,y0,X-.03f,y0+.188f,Z-.022f,Walnut*1.25f,.028f); b.Knob(0,y0+.094f,Z-.004f,.015f,Brass); } b.P(-.05f,Y-.001f,-Z,.05f,Y,-Z+.02f,Mat.Rubber,Dark,Form.Box,-1); break;
                case "plant":
                {
                    var clay = C(.8f,.42f,.27f); b.M(0,-Y+.15f,0,.34f,.3f,.34f,Mat.Concrete,clay,Form.Cone,.012f); b.M(0,-Y+.295f,0,.38f,.05f,.38f,Mat.Concrete,clay*1.05f,Form.CylY,.012f); b.M(0,-Y+.315f,0,.31f,.02f,.31f,Mat.Asphalt,C(.2f,.13f,.08f),Form.CylY); b.M(0,-Y+.012f,0,.44f,.024f,.44f,Mat.Concrete,clay*.9f,Form.CylY,.006f);
                    b.M(0,-.12f,0,.035f,.5f,.035f,Mat.Wood,C(.42f,.32f,.18f),Form.CylY); b.M(.03f,.1f,.02f,.026f,.45f,.026f,Mat.Wood,C(.42f,.32f,.18f),Form.CylY); b.Tilt(8,0,-10);
                    var r = new Rng(77); for (int i=0;i<34;i++) { float a = i*137.5f, h = i/34f, reach = Mathf.Lerp(.235f,.1f,h*h), y = Mathf.Lerp(-Y+.5f,Y-.12f,h), l = Mathf.Lerp(.24f,.17f,h), rad=a*Mathf.Deg2Rad; b.M(Mathf.Sin(rad)*reach*.55f,y,Mathf.Cos(rad)*reach*.55f,l*.48f,.012f,l,Mat.Leaf,Color3(.17f,.42f,.15f,.36f,.62f,.24f,r.Value),Form.Ball); b.Tilt(r.Range(-38,12),a,r.Range(-14,14)); }
                    b.M(0,Y-.06f,0,.05f,.12f,.05f,Mat.Leaf,C(.42f,.68f,.28f),Form.Ball); b.M(X-.03f,.05f,0,.06f,.02f,.1f,Mat.Leaf,C(.3f,.58f,.22f),Form.Ball); b.M(-X+.03f,.1f,0,.06f,.02f,.1f,Mat.Leaf,C(.3f,.58f,.22f),Form.Ball); b.M(0,.08f,Z-.03f,.1f,.02f,.06f,Mat.Leaf,C(.3f,.58f,.22f),Form.Ball); b.M(0,.02f,-Z+.03f,.1f,.02f,.06f,Mat.Leaf,C(.3f,.58f,.22f),Form.Ball); break;
                }
                case "microwave":
                    b.P(-X,-Y+.015f,-Z,X,Y,Z-.03f,Mat.Enamel,White,Form.Box,.014f); b.Feet(.05f,.06f,.016f,.02f,Mat.Rubber,Dark,Form.CylY); b.P(-X+.004f,-Y+.02f,Z-.032f,X*.48f,Y-.005f,Z-.012f,Mat.Enamel,White*.97f,Form.Box,.008f); b.P(-X+.035f,-Y+.05f,Z-.014f,X*.34f,Y-.035f,Z-.009f,Mat.Screen,Dark,Form.Box,.004f); for (int i=0;i<7;i++) b.P(-X+.06f,-Y+.075f+i*.028f,Z-.0095f,X*.28f,-Y+.077f+i*.028f,Z-.0085f,Mat.Metal,C(.2f,.21f,.22f),Form.Box,-1);
                    b.Handle(X*.41f,0,Z,.22f,true,Steel); b.P(X*.5f,-Y+.02f,Z-.032f,X-.004f,Y-.005f,Z-.014f,Mat.Enamel,C(.8f,.81f,.8f),Form.Box,.006f); b.P(X*.56f,Y-.075f,Z-.015f,X-.02f,Y-.03f,Z-.011f,Mat.Screen,Dark,Form.Box,.003f); b.P(X*.62f,Y-.063f,Z-.0115f,X-.045f,Y-.043f,Z-.0105f,Mat.Glow,C(.2f,.9f,.6f),Form.Box,-1);
                    for (int i=0;i<9;i++) b.M(X*.6f+i%3*.036f,.03f-i/3*.032f,Z-.013f,.026f,.02f,.006f,Mat.Rubber,C(.45f,.47f,.48f),Form.Box,.004f); b.M(X*.6f+.036f,-Y+.055f,Z-.014f,.05f,.05f,.024f,Mat.Metal,Steel,Form.CylZ,.004f); break;
                case "tv":
                    b.P(-X,-Y+.055f,-.018f,X,Y,.012f,Mat.Rubber,Dark,Form.Box,.008f); b.P(-X+.007f,-Y+.075f,.01f,X-.007f,Y-.007f,.0145f,Mat.Screen,C(.02f,.026f,.04f),Form.Box,.002f); b.P(-X+.2f,-Y+.1f,-.048f,X-.2f,Y*.25f,-.012f,Mat.Rubber,Dark*1.6f,Form.Box,.016f); for (int i=0;i<9;i++) b.P(-X+.28f+i*.075f,-.1f,-.05f,-X+.32f+i*.075f,-.09f,-.046f,Mat.Rubber,C(.02f,.02f,.02f),Form.Box,-1);
                    b.P(-X*.02f,-Y+.06f,.012f,X*.02f,-Y+.068f,.0155f,Mat.Metal,Steel,Form.Box,.001f); b.M(X-.05f,-Y+.065f,.013f,.006f,.006f,.004f,Mat.Glow,C(1,.1f,.05f),Form.Ball); foreach (int s in new[]{-1,1}) { b.M(s*X*.62f,-Y+.035f,.018f,.022f,.09f,.022f,Mat.Metal,Steel,Form.Box,.005f); b.Tilt(-22); b.P(s*X*.62f-.013f,-Y,-Z,s*X*.62f+.013f,-Y+.013f,Z,Mat.Metal,Steel,Form.Box,.005f); } break;
                case "armchair": case "sofa":
                {
                    bool sofa = d.Id == "sofa"; var c = sofa ? C(.16f,.38f,.41f) : C(.8f,.52f,.15f); float arm = sofa ? .2f : .15f, top = Y*.38f; int n = sofa ? 3 : 1; b.Feet(.09f,.09f,.024f,.13f,Mat.Wood,Walnut);
                    b.P(-X+.03f,-Y+.11f,-Z+.02f,X-.03f,-Y+.29f,Z-.035f,Mat.Fabric,c*.86f,Form.Box,.03f); b.P(-X+.03f,-Y+.2f,-Z,X-.03f,Y-.07f,-Z+.2f,Mat.Fabric,c*.95f,Form.Box,.05f); b.M(0,Y-.075f,-Z+.1f,X*2-.06f,.15f,.2f,Mat.Fabric,c*.98f,Form.CylX,.03f);
                    foreach (int s in new[]{-1,1}) { b.P(s*(X-arm+.015f),-Y+.11f,-Z+.03f,s*(X-.015f),top-.06f,Z-.02f,Mat.Fabric,c*.93f,Form.Box,.04f); b.M(s*(X-arm/2),top-.05f,.005f,arm,.15f,Z*2-.03f,Mat.Fabric,c,Form.CylZ,.02f); b.M(s*(X-arm/2),top-.05f,Z-.013f,.045f,.045f,.026f,Mat.Wood,Walnut,Form.Ball); }
                    float w = (X*2-arm*2)/n; for (int i=0;i<n;i++) { float a = -X+arm+w*i; b.P(a+.004f,-Y+.24f,-Z+.14f,a+w-.004f,-Y+.46f,Z,Mat.Fabric,c*1.07f,Form.Soft); b.M(a+w/2,Y*.36f,-Z+.245f,w-.01f,Y*1.02f,.21f,Mat.Fabric,c*1.1f,Form.Soft); b.Tilt(-9); b.M(a+w/2,Y*.38f,-Z+.352f,.022f,.022f,.012f,Mat.Fabric,c*.6f,Form.Ball); }
                    if (sofa) { b.M(-X+.36f,.09f,-.02f,.4f,.38f,.15f,Mat.Fabric,C(.88f,.62f,.22f),Form.Soft); b.Tilt(-20,14,12); b.M(X-.35f,.08f,-.02f,.38f,.36f,.14f,Mat.Fabric,C(.88f,.84f,.74f),Form.Soft); b.Tilt(-18,-16,-8); } break;
                }
                case "table":
                    b.P(-X,Y-.012f,-Z,X,Y,Z,Mat.Glass,C(.62f,.86f,.82f),Form.Box,.004f); foreach (int s in new[]{-1,1}) { b.P(-X,Y-.012f,s*(Z-.002f),X,Y-.001f,s*Z,Mat.Screen,C(.2f,.5f,.44f),Form.Box,.001f); b.P(s*(X-.002f),Y-.012f,-Z,s*X,Y-.001f,Z,Mat.Screen,C(.2f,.5f,.44f),Form.Box,.001f); }
                    foreach (int s in new[]{-1,1}) { foreach (int t in new[]{-1,1}) { b.M(s*(X-.06f),-.008f,t*(Z-.06f),.032f,Y*2-.02f,.032f,Mat.Wood,Walnut,Form.Taper); b.M(s*(X-.06f),Y-.017f,t*(Z-.06f),.05f,.01f,.05f,Mat.Metal,Brass,Form.CylY,.002f); } b.P(s*(X-.074f),Y-.075f,-Z+.06f,s*(X-.046f),Y-.04f,Z-.06f,Mat.Wood,Walnut,Form.Box,.005f); b.P(-X+.06f,Y-.075f,s*(Z-.074f),X-.06f,Y-.04f,s*(Z-.046f),Mat.Wood,Walnut,Form.Box,.005f); }
                    for (int i=0;i<9;i++) b.P(-X+.07f,-Y+.12f,-Z+.075f+i*.052f,X-.07f,-Y+.135f,-Z+.108f+i*.052f,Mat.Wood,Oak,Form.Box,.004f); b.P(-.22f,-Y+.135f,-.09f,.02f,-Y+.158f,.09f,Mat.Cardboard,C(.7f,.2f,.18f),Form.Box,.002f); b.P(-.2f,-Y+.158f,-.08f,.03f,-Y+.178f,.08f,Mat.Cardboard,C(.2f,.35f,.5f),Form.Box,.002f); break;
                case "desk":
                    b.P(-X,Y-.03f,-Z,X,Y,Z,Mat.Wood,Oak,Form.Box,.007f); b.P(-X+.04f,-Y*.1f,-Z+.04f,X-.4f,Y-.03f,-Z+.058f,Mat.Wood,Oak*.9f); foreach (int t in new[]{-1,1}) { b.M(-X+.05f,-.015f,t*(Z-.05f),.035f,Y*2-.03f,.035f,Mat.Metal,Dark*1.6f,Form.Box,.006f); } b.P(-X+.035f,-Y,-Z+.05f,-X+.065f,-Y+.03f,Z-.05f,Mat.Metal,Dark*1.6f,Form.Box,.006f);
                    b.P(X-.43f,-Y+.05f,-Z+.03f,X-.02f,Y-.03f,Z-.04f,Mat.Enamel,White); foreach (int a in new[]{0,1}) foreach (int t in new[]{-1,1}) b.M(X-.4f+a*.35f,-Y+.026f,t*(Z-.09f),.024f,.052f,.052f,Mat.Rubber,Dark,Form.CylX,.006f); for (int i=0;i<3;i++) { float y=-Y+.06f+i*.217f; b.P(X-.427f,y,Z-.042f,X-.023f,y+.208f,Z-.024f,Mat.Enamel,White*.98f,Form.Box,.004f); b.Handle(X-.225f,y+.16f,Z,.14f,false,Steel); } b.M(-X+.16f,Y-.0005f,-Z+.09f,.06f,.003f,.06f,Mat.Rubber,Dark,Form.CylY); break;
                case "shelf":
                {
                    foreach (int s in new[]{-1,1}) b.P(s*(X-.024f),-Y,-Z,s*X,Y,Z,Mat.Wood,Walnut,Form.Box,.004f); b.P(-X+.02f,-Y+.06f,-Z,X-.02f,Y,-Z+.01f,Mat.Wood,Walnut*.8f); b.P(-X+.02f,-Y,Z-.05f,X-.02f,-Y+.06f,Z-.03f,Mat.Wood,Walnut*.85f); b.P(-X+.02f,Y-.024f,-Z,X-.02f,Y,Z,Mat.Wood,Walnut,Form.Box,.004f);
                    var r = new Rng(31); Color[] sp = { C(.62f,.16f,.14f), C(.16f,.3f,.45f), C(.8f,.68f,.42f), C(.18f,.36f,.26f), C(.85f,.82f,.75f), C(.35f,.2f,.35f), C(.82f,.48f,.16f) };
                    for (int i=0;i<5;i++) { float y=-Y+.06f+i*.352f; b.P(-X+.02f,y,-Z+.008f,X-.02f,y+.022f,Z-.004f,Mat.Wood,Walnut,Form.Box,.004f); float x=-X+.03f, end = i%2==0 ? X-.2f : X*.35f; if (i%2==1) x += .16f; while (x < end) { float w=r.Range(.018f,.045f), h=r.Range(.19f,.29f), z=r.Range(.05f,.08f); var c=r.Pick(sp)*r.Range(.85f,1.1f); b.P(x,y+.022f,-Z+.05f,x+w-.001f,y+.022f+h,Z-z,Mat.Cardboard,c,Form.Box,.003f); b.P(x+.002f,y+.022f+h*.78f,Z-z-.001f,x+w-.003f,y+.022f+h*.82f,Z-z+.0008f,Mat.Metal,Brass,Form.Box,-1); x += w; } if (i%2==0) { b.M(X-.11f,y+.1f,0,.12f,.155f,.12f,Mat.Enamel,i==2?C(.85f,.55f,.4f):C(.3f,.5f,.55f),Form.Ball); b.M(X-.11f,y+.18f,0,.05f,.05f,.05f,Mat.Enamel,i==2?C(.85f,.55f,.4f):C(.3f,.5f,.55f),Form.CylY,.01f); } } break;
                }
                case "mirror":
                    b.P(-X+.02f,-Y+.02f,-Z,X-.02f,Y-.02f,Z-.03f,Mat.Wood,Walnut*.7f); b.P(-X+.05f,-Y+.05f,Z-.034f,X-.05f,Y-.05f,Z-.022f,Mat.Metal,C(.93f,.95f,.96f),Form.Box,.002f); foreach (int s in new[]{-1,1}) { b.P(s*(X-.055f),-Y,-Z+.006f,s*X,Y,Z-.008f,Mat.Metal,Brass*.9f,Form.Box,.012f); b.P(-X,s*(Y-.055f),-Z+.006f,X,s*Y,Z-.008f,Mat.Metal,Brass*.9f,Form.Box,.012f); b.P(s*(X-.036f),-Y+.02f,Z-.016f,s*(X-.02f),Y-.02f,Z,Mat.Metal,Brass,Form.CylY); b.P(-X+.02f,s*(Y-.036f),Z-.016f,X-.02f,s*(Y-.02f),Z,Mat.Metal,Brass,Form.CylX); foreach (int t in new[]{-1,1}) b.M(s*(X-.028f),t*(Y-.028f),Z-.012f,.05f,.05f,.024f,Mat.Metal,Brass,Form.Ball); } break;
                case "mattress":
                    b.P(-X,-Y,-Z+.01f,X,Y,Z-.01f,Mat.Fabric,C(.9f,.88f,.83f),Form.Box,.05f); foreach (int s in new[]{-1,1}) { for (int i=0;i<4;i++) for (int k=0;k<6;k++) b.M(-X+.18f+i*.347f,-Y+.17f+k*.322f,s*(Z-.032f),.36f,.335f,.064f,Mat.Fabric,C(.94f,.92f,.88f),Form.Soft); b.P(-X+.04f,-Y+.002f,s*(Z-.028f),X-.04f,-Y+.014f,s*(Z-.016f),Mat.Fabric,C(.35f,.48f,.62f),Form.CylX); b.P(-X+.04f,Y-.014f,s*(Z-.028f),X-.04f,Y-.002f,s*(Z-.016f),Mat.Fabric,C(.35f,.48f,.62f),Form.CylX); b.P(s*(X-.014f),-Y+.04f,-Z+.016f,s*(X-.002f),Y-.04f,-Z+.028f,Mat.Fabric,C(.35f,.48f,.62f),Form.CylY); b.P(s*(X-.014f),-Y+.04f,Z-.028f,s*(X-.002f),Y-.04f,Z-.016f,Mat.Fabric,C(.35f,.48f,.62f),Form.CylY); } foreach (var h in Handles(d)) { float f = h.z > 0 ? 1 : -1; b.M(h.x,h.y,f*(Z+.012f),.15f,.034f,.008f,Mat.Fabric,C(.3f,.42f,.56f),Form.Box,.003f); foreach (int e in new[]{-1,1}) b.M(h.x+e*.07f,h.y,f*(Z-.004f),.016f,.036f,.034f,Mat.Fabric,C(.3f,.42f,.56f),Form.Box,.003f); } break;
                case "washer":
                    b.P(-X,-Y+.025f,-Z,X,Y,Z-.03f,Mat.Enamel,White,Form.Box,.012f); b.P(-X-.0f,Y-.028f,-Z,X,Y,Z-.02f,Mat.Enamel,White*1.02f,Form.Box,.008f); b.Feet(.06f,.07f,.02f,.03f,Mat.Rubber,Dark,Form.CylY); b.P(-X+.005f,-Y+.035f,Z-.034f,X-.005f,Y-.14f,Z-.026f,Mat.Enamel,White,Form.Box,.004f); b.P(-X+.005f,Y-.135f,Z-.034f,X-.005f,Y-.032f,Z-.02f,Mat.Enamel,C(.85f,.86f,.87f),Form.Box,.005f);
                    b.P(-X+.02f,Y-.122f,Z-.022f,-X+.18f,Y-.045f,Z-.015f,Mat.Enamel,White,Form.Box,.004f); b.P(-X+.05f,Y-.075f,Z-.017f,-X+.15f,Y-.062f,Z-.013f,Mat.Rubber,C(.5f,.51f,.52f),Form.Box,.003f); b.M(0,Y-.084f,Z-.016f,.066f,.066f,.03f,Mat.Metal,Steel,Form.CylZ,.006f); b.M(0,Y-.062f,Z-.0015f,.004f,.014f,.003f,Mat.Rubber,Dark,Form.Box,-1); b.P(.08f,Y-.112f,Z-.022f,X-.03f,Y-.052f,Z-.017f,Mat.Screen,Dark,Form.Box,.003f); b.P(.1f,Y-.094f,Z-.0175f,.17f,Y-.07f,Z-.016f,Mat.Glow,C(.35f,.75f,1),Form.Box,-1); for (int i=0;i<3;i++) b.M(.21f+i*.02f,Y-.082f,Z-.016f,.009f,.009f,.004f,Mat.Glow,i==0?C(.3f,1,.4f):C(.3f,.3f,.32f),Form.Ball);
                    b.M(0,-.055f,Z-.02f,.43f,.43f,.034f,Mat.Metal,Steel,Form.Ring); b.M(0,-.055f,Z-.018f,.36f,.36f,.026f,Mat.Rubber,Dark,Form.Ring); b.M(0,-.055f,Z-.03f,.35f,.35f,.012f,Mat.Rubber,C(.03f,.03f,.035f),Form.CylZ); b.M(0,-.055f,Z-.022f,.31f,.31f,.04f,Mat.Screen,C(.06f,.08f,.1f),Form.Ball); b.M(.2f,-.055f,Z-.01f,.03f,.09f,.02f,Mat.Metal,Steel*.9f,Form.Box,.006f); b.P(X-.17f,-Y+.05f,Z-.028f,X-.05f,-Y+.12f,Z-.022f,Mat.Enamel,White*.94f,Form.Box,.003f); break;
                case "wardrobe":
                    b.P(-X+.012f,-Y+.08f,-Z+.004f,X-.012f,Y-.05f,Z-.022f,Mat.Wood,Walnut*.95f); b.P(-X+.02f,-Y,-Z+.02f,X-.02f,-Y+.08f,Z-.04f,Mat.Wood,Walnut*.7f); b.P(-X,Y-.035f,-Z,X,Y,Z,Mat.Wood,Walnut*1.1f,Form.Box,.012f); b.P(-X+.006f,Y-.062f,-Z+.002f,X-.006f,Y-.035f,Z-.008f,Mat.Wood,Walnut,Form.Box,.01f);
                    for (int i=0;i<3;i++) { float a=-X+.02f+i*.3705f, e=a+.3675f; if (i==1) { b.P(a,-Y+.42f,Z-.026f,e,Y-.07f,Z-.012f,Mat.Wood,Walnut*1.2f,Form.Box,.005f); b.P(a+.03f,-Y+.45f,Z-.014f,e-.03f,Y-.1f,Z-.009f,Mat.Metal,C(.93f,.95f,.96f),Form.Box,.003f); } else { b.Panel(a,-Y+.42f,e,.18f,Z-.008f,Walnut*1.2f,.05f); b.Panel(a,.184f,e,Y-.07f,Z-.008f,Walnut*1.2f,.05f); } b.Panel(a,-Y+.09f,e,-Y+.41f,Z-.008f,Walnut*1.2f,.04f); b.Knob((a+e)/2,-Y+.25f,Z,.014f,Brass); if (i!=1) b.Handle(i==0?e-.025f:a+.025f,-.05f,Z,.16f,true,Brass); } break;
                case "aquarium":
                {
                    b.P(-X,-Y,-Z,X,-Y+.045f,Z,Mat.Rubber,Dark,Form.Box,.006f); b.P(-X,Y-.05f,-Z,X,Y,Z,Mat.Rubber,Dark,Form.Box,.008f); b.P(-X+.012f,-Y+.045f,-Z+.012f,X-.012f,-Y+.095f,Z-.012f,Mat.Asphalt,C(.86f,.75f,.55f)); b.P(-X+.004f,-Y+.045f,-Z+.004f,X-.004f,Y-.05f,Z-.004f,Mat.Glass,C(.75f,.92f,.95f),Form.Box,.002f); b.P(-X+.012f,-Y+.09f,-Z+.012f,X-.012f,Y-.1f,Z-.012f,Mat.Glass,C(.16f,.55f,.72f),Form.Box,.002f); b.P(-X+.1f,Y-.056f,-.03f,X-.1f,Y-.048f,.03f,Mat.Glow,C(.75f,.92f,1),Form.Box,-1);
                    var r = new Rng(12); for (int i=0;i<16;i++) { float h=r.Range(.12f,.32f), x=r.Range(-X+.07f,X-.07f), z=r.Range(-Z+.05f,-Z+.14f); b.M(x,-Y+.09f+h/2,z,.016f,h,.007f,Mat.Leaf,C(.16f,.5f,.2f)*r.Range(.8f,1.4f),Form.Ball); b.Tilt(r.Range(-8,8),r.Range(0,180),r.Range(-12,12)); }
                    b.M(.2f,-Y+.12f,-.02f,.17f,.12f,.13f,Mat.Concrete,C(.5f,.47f,.45f),Form.Ball); b.M(.3f,-Y+.1f,.05f,.09f,.07f,.09f,Mat.Concrete,C(.42f,.4f,.4f),Form.Ball); foreach (var f in new[]{new Vector3(-.2f,.02f,.06f),new Vector3(.08f,-.06f,.09f),new Vector3(-.02f,.09f,0),new Vector3(.28f,.06f,.04f)}) { var c = f.x>0?C(1,.62f,.08f):C(1,.32f,.06f); b.M(f.x,f.y,f.z,.075f,.042f,.02f,Mat.Glow,c*.55f,Form.Ball); b.M(f.x-.042f,f.y,f.z,.03f,.038f,.006f,Mat.Glow,c*.5f,Form.Ball); b.M(f.x+.024f,f.y+.006f,f.z+.009f,.007f,.007f,.004f,Mat.Rubber,Dark,Form.Ball); } break;
                }
                case "fridge":
                    b.P(-X,-Y+.03f,-Z,X,Y,Z-.085f,Mat.Enamel,C(.74f,.76f,.78f),Form.Box,.012f); b.P(-X+.02f,-Y+.012f,-Z+.03f,X-.02f,-Y+.06f,Z-.1f,Mat.Rubber,Dark); b.Feet(.07f,.12f,.02f,.03f,Mat.Rubber,Dark,Form.CylY); b.P(-X+.006f,-Y+.06f,Z-.088f,X-.006f,Y-.006f,Z-.078f,Mat.Rubber,C(.3f,.31f,.32f)); float split = Y*.3f; b.P(-X,-Y+.06f,Z-.08f,X,split-.004f,Z-.026f,Mat.Metal,C(.8f,.82f,.84f),Form.Box,.016f); b.P(-X,split+.004f,Z-.08f,X,Y,Z-.026f,Mat.Metal,C(.8f,.82f,.84f),Form.Box,.016f);
                    b.Handle(X-.05f,split-.24f,Z,.4f,true,Steel); b.Handle(X-.05f,split+.2f,Z,.3f,true,Steel); b.P(-.08f,split+.32f,Z-.028f,.08f,split+.4f,Z-.024f,Mat.Screen,Dark,Form.Box,.004f); b.P(-.045f,split+.352f,Z-.0245f,.02f,split+.372f,Z-.0235f,Mat.Glow,C(.4f,.8f,1),Form.Box,-1);
                    b.P(-X+.1f,split-.17f,Z-.027f,-X+.21f,split-.05f,Z-.0245f,Mat.Cardboard,C(.95f,.88f,.5f),Form.Box,-1); b.M(-X+.155f,split-.06f,Z-.022f,.024f,.024f,.01f,Mat.Rubber,C(.8f,.15f,.12f),Form.CylZ,.003f); b.P(-X+.25f,split-.2f,Z-.027f,-X+.36f,split-.1f,Z-.0245f,Mat.Cardboard,C(.55f,.75f,.85f),Form.Box,-1); b.M(-X+.3f,split-.11f,Z-.022f,.024f,.024f,.01f,Mat.Rubber,C(.2f,.5f,.25f),Form.CylZ,.003f); break;
                case "piano":
                {
                    var k = C(.045f,.04f,.04f); b.P(-X+.03f,-Y+.06f,-Z+.01f,X-.03f,Y-.03f,-.03f,Mat.Enamel,k,Form.Box,.008f); b.P(-X,Y-.03f,-Z,X,Y,.005f,Mat.Enamel,k,Form.Box,.01f); foreach (int s in new[]{-1,1}) { b.P(s*(X-.045f),-Y+.04f,-Z,s*X,Y-.03f,-.02f,Mat.Enamel,k,Form.Box,.008f); b.P(s*(X-.05f),-.12f,-.04f,s*X,.11f,Z-.015f,Mat.Enamel,k,Form.Box,.02f); b.M(s*(X-.045f),(-Y+.06f-.12f)/2,Z-.055f,.07f,Y-.18f,.07f,Mat.Enamel,k,Form.Taper,.01f); b.P(s*(X-.08f),-Y+.03f,-.05f,s*(X-.01f),-Y+.08f,Z-.005f,Mat.Enamel,k,Form.Box,.01f); b.M(s*(X-.045f),-Y+.018f,Z-.05f,.02f,.036f,.036f,Mat.Metal,Brass,Form.CylX,.004f); b.M(s*(X-.06f),-Y+.018f,-Z+.05f,.02f,.036f,.036f,Mat.Metal,Brass,Form.CylX,.004f); }
                    foreach (var h in Handles(d)) { b.M(h.x,h.y,-Z-.012f,.15f,.026f,.012f,Mat.Metal,Brass,Form.Box,.005f); foreach (int e in new[]{-1,1}) b.M(h.x+e*.07f,h.y,-Z-.002f,.018f,.05f,.022f,Mat.Metal,Brass,Form.Box,.004f); }
                    b.P(-X+.04f,-.12f,-.04f,X-.04f,-.045f,Z,Mat.Enamel,k,Form.Box,.01f); b.P(-X+.05f,.07f,-.05f,X-.05f,.3f,-.022f,Mat.Enamel,k*1.4f,Form.Box,.006f); b.P(-X*.55f,.12f,-.03f,X*.55f,.135f,.03f,Mat.Enamel,k*1.3f,Form.Box,.004f); b.P(-X+.05f,-.045f,.015f,X-.05f,-.035f,.05f,Mat.Fabric,C(.5f,.06f,.07f));
                    int keys = 45; float w = (X*2-.11f)/keys; for (int i=0;i<keys;i++) { float x=-X+.055f+i*w; b.P(x+.0008f,-.045f,.045f,x+w-.0008f,-.021f,Z-.022f,Mat.Enamel,C(.95f,.94f,.89f),Form.Box,.0025f); int o=i%7; if (o!=2&&o!=6&&i<keys-1) b.P(x+w*.68f,-.03f,.045f,x+w*1.32f,-.009f,.17f,Mat.Rubber,k,Form.Box,.003f); }
                    b.P(-X+.09f,-Y+.16f,-.032f,X-.09f,-.16f,-.022f,Mat.Enamel,k*1.3f,Form.Box,.006f); for (int i=-1;i<=1;i++) { b.M(i*.075f,-Y+.1f,.02f,.035f,.012f,.1f,Mat.Metal,Brass,Form.Ball); } b.P(-.14f,.2f,-.0225f,.14f,.235f,-.0205f,Mat.Metal,Brass,Form.Box,-1); break;
                }
            }
            if (belt && (d.Id == "wardrobe" || d.Id == "fridge")) Belt(b, d); return b.O;
        }
        static void Belt(B b, ItemDef d)
        {
            float X = b.X, Y = -.1f, Z = b.Z; var c = C(.85f,.36f,.06f); foreach (int s in new[]{-1,1}) { b.M(0,Y,s*(Z+.001f),X*2+.008f,.045f,.004f,Mat.Fabric,c,Form.Box,.001f); b.M(s*(X+.001f),Y,0,.004f,.045f,Z*2+.008f,Mat.Fabric,c,Form.Box,.001f); }
            foreach (var h in Handles(d)) { bool front = Mathf.Abs(Mathf.Abs(h.z) - Z) < .001f; if (front) { float f = h.z > 0 ? 1 : -1; b.M(h.x,h.y,f*(Z+.014f),.15f,.034f,.007f,Mat.Fabric,c*.7f,Form.Box,.003f); foreach (int e in new[]{-1,1}) b.M(h.x+e*.07f,h.y,f*(Z+.007f),.016f,.036f,.014f,Mat.Fabric,c*.7f,Form.Box,.003f); } else { float f = h.x > 0 ? 1 : -1; b.M(f*(X+.014f),h.y,h.z,.007f,.034f,.15f,Mat.Fabric,c*.7f,Form.Box,.003f); foreach (int e in new[]{-1,1}) b.M(f*(X+.007f),h.y,h.z+e*.07f,.014f,.036f,.016f,Mat.Fabric,c*.7f,Form.Box,.003f); } }
        }
        static Color Color3(float r0, float g0, float b0, float r1, float g1, float b1, float t) { return C(r0+(r1-r0)*t, g0+(g1-g0)*t, b0+(b1-b0)*t); }
    }
}
