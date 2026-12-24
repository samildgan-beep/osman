using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    public enum Room { Living, Bedroom, Kitchen, Bath }

    /// Ölçü: x genişlik, y yükseklik, z derinlik. Ön yüz +z.
    public sealed class ItemDef
    {
        public string Id, Tr, En;
        public Vector3 Size;
        public float Mass;
        public float Fragile;       // 0 sağlam .. 1 cam
        public bool FrontFragile;   // ekran / ayna yüzü
        public bool KeepUpright;    // buzdolabı, akvaryum: yatırılırsa zarar görür
        public Room Room;
        public int Pay, MinRep;
        public string Name { get { return L.T(Tr, En); } }
        /// Bu ağırlık başlangıç gücüyle tek kişiye fazla.
        public bool Team { get { return Mass > 42f; } }
    }

    public static class ItemCatalog
    {
        public static readonly List<ItemDef> All = new List<ItemDef>
        {
            D("box", "Koli", "Moving box", .55f,.42f,.42f, 12, .15f, Room.Living, 60, 0),
            D("books", "Kitap kolisi", "Box of books", .48f,.36f,.36f, 24, .05f, Room.Bedroom, 80, 0),
            D("chair", "Sandalye", "Chair", .46f,.92f,.48f, 6, .15f, Room.Kitchen, 45, 0),
            D("nightstand", "Komodin", "Nightstand", .5f,.55f,.42f, 17, .2f, Room.Bedroom, 70, 0),
            D("plant", "Salon bitkisi", "House plant", .5f,1.25f,.5f, 11, .5f, Room.Living, 85, 0, up: true),
            D("microwave", "Mikrodalga", "Microwave", .52f,.32f,.4f, 14, .45f, Room.Kitchen, 90, 0),
            D("tv", "Televizyon", "Television", 1.24f,.76f,.12f, 17, .8f, Room.Living, 170, 1, front: true),
            D("armchair", "Berjer", "Armchair", .86f,.95f,.84f, 31, .1f, Room.Living, 150, 1),
            D("table", "Cam sehpa", "Glass table", 1.05f,.44f,.6f, 22, .85f, Room.Living, 180, 2),
            D("desk", "Çalışma masası", "Desk", 1.3f,.75f,.62f, 35, .2f, Room.Bedroom, 190, 2),
            D("shelf", "Kitaplık", "Bookshelf", .8f,1.85f,.32f, 39, .2f, Room.Living, 210, 2),
            D("mirror", "Boy aynası", "Tall mirror", .7f,1.7f,.07f, 15, 1f, Room.Bedroom, 240, 3, front: true),
            D("mattress", "Yatak", "Mattress", 1.4f,1.95f,.2f, 27, 0f, Room.Bedroom, 180, 3),
            D("washer", "Çamaşır makinesi", "Washing machine", .6f,.85f,.58f, 68, .3f, Room.Bath, 290, 3),
            D("sofa", "Üçlü koltuk", "Three-seat sofa", 1.95f,.84f,.86f, 60, .1f, Room.Living, 340, 4),
            D("wardrobe", "Gardırop", "Wardrobe", 1.15f,2.0f,.58f, 76, .25f, Room.Bedroom, 380, 5),
            D("aquarium", "Akvaryum", "Aquarium", .9f,.55f,.42f, 36, .95f, Room.Living, 360, 5, up: true),
            D("fridge", "Buzdolabı", "Refrigerator", .7f,1.82f,.68f, 80, .35f, Room.Kitchen, 430, 6, up: true),
            D("piano", "Duvar piyanosu", "Upright piano", 1.42f,1.2f,.6f, 150, .5f, Room.Living, 900, 9),
        };

        public static ItemDef Get(string id) { return All.Find(d => d.Id == id); }

        static ItemDef D(string id, string tr, string en, float x, float y, float z, float mass, float fragile, Room room, int pay, int rep, bool front = false, bool up = false)
        {
            return new ItemDef { Id = id, Tr = tr, En = en, Size = new Vector3(x, y, z), Mass = mass, Fragile = fragile, Room = room, Pay = pay, MinRep = rep, FrontFragile = front, KeepUpright = up };
        }

        /// Eşyanın görünen parçaları; hepsi eşya merkezine göre ve kutusunun içinde kalır.
        public static List<Box> Model(ItemDef d)
        {
            var o = new List<Box>();
            float X = d.Size.x / 2, Y = d.Size.y / 2, Z = d.Size.z / 2;
            Color oak = C(.62f,.42f,.24f), walnut = C(.36f,.22f,.14f), white = C(.93f,.94f,.93f), dark = C(.09f,.1f,.11f), steel = C(.68f,.7f,.72f);
            // p: normalize edilmiş (-1..1) köşelerden parça
            System.Action<float,float,float,float,float,float,Mat,Color> p = (x0,y0,z0,x1,y1,z1,m,c) =>
                o.Add(Box.MinMax(x0*X, y0*Y, z0*Z, x1*X, y1*Y, z1*Z, m, c, Solid.Visual));
            switch (d.Id)
            {
                case "box": case "books":
                    var card = d.Id == "box" ? C(.76f,.57f,.36f) : C(.65f,.46f,.28f);
                    p(-.985f,-1,-.985f,.985f,.985f,.985f, Mat.Cardboard, card);
                    p(-1,.8f,-.13f,1,1,.13f, Mat.Rubber, C(.82f,.72f,.5f));
                    p(-.6f,-.5f,.98f,.1f,.1f,1, Mat.Enamel, white); break;
                case "chair":
                    foreach (float sx in new[]{-1f,.78f}) { p(sx,-1,.75f,sx+.22f,-.05f,1,Mat.Wood,oak); p(sx,-1,-1,sx+.22f,1,-.78f,Mat.Wood,oak); }
                    p(-1,-.08f,-.85f,1,.02f,1,Mat.Wood,oak); p(-.92f,.02f,-.75f,.92f,.1f,.95f,Mat.Fabric,C(.72f,.3f,.22f));
                    p(-.8f,.72f,-.97f,.8f,.96f,-.82f,Mat.Wood,oak); p(-.8f,.38f,-.97f,.8f,.55f,-.82f,Mat.Wood,oak); break;
                case "nightstand":
                    Case(p, walnut, .1f); Drawers(p, 1, 2, -.78f, .8f, oak); break;
                case "plant":
                    p(-.55f,-1,-.55f,.55f,-.5f,.55f,Mat.Enamel,C(.82f,.42f,.28f)); p(-.48f,-.52f,-.48f,.48f,-.47f,.48f,Mat.Rubber,C(.2f,.13f,.08f));
                    p(-.06f,-.5f,-.06f,.06f,.3f,.06f,Mat.Wood,walnut);
                    p(-1,-.05f,-.35f,.15f,.4f,.5f,Mat.Leaf,C(.22f,.48f,.2f)); p(-.2f,.1f,-1,1,.6f,.3f,Mat.Leaf,C(.28f,.56f,.24f)); p(-.6f,.45f,-.5f,.6f,1,1,Mat.Leaf,C(.32f,.62f,.27f)); break;
                case "microwave":
                    p(-1,-1,-1,1,1,.9f,Mat.Enamel,white); p(-.92f,-.8f,.88f,.45f,.8f,.95f,Mat.Screen,dark);
                    p(.42f,-.75f,.9f,.5f,.75f,1,Mat.Metal,steel); p(.6f,.4f,.88f,.92f,.75f,.94f,Mat.Glow,C(.2f,.9f,.6f)); break;
                case "tv":
                    p(-1,-.86f,-.5f,1,1,.6f,Mat.Rubber,dark); p(-.97f,-.8f,.58f,.97f,.95f,1,Mat.Screen,C(.03f,.05f,.09f));
                    p(-.45f,-.9f,-1,.45f,.2f,-.4f,Mat.Rubber,dark); p(-.5f,-1,-1,.5f,-.95f,1,Mat.Metal,steel); break;
                case "armchair": case "sofa":
                    var cloth = d.Id == "sofa" ? C(.2f,.42f,.45f) : C(.8f,.55f,.18f); float arm = d.Id == "sofa" ? .8f : .68f;
                    foreach (float sx in new[]{-.95f,.8f}) foreach (float sz in new[]{-.9f,.7f}) p(sx,-1,sz,sx+.15f*(d.Id=="sofa"?.5f:1),-.8f,sz+.16f,Mat.Wood,walnut);
                    p(-.98f,-.82f,-.95f,.98f,-.3f,.95f,Mat.Fabric,cloth*.9f); p(-1,-.6f,-1,1,1,-.55f,Mat.Fabric,cloth);
                    p(-1,-.7f,-.9f,-arm,.3f,1,Mat.Fabric,cloth); p(arm,-.7f,-.9f,1,.3f,1,Mat.Fabric,cloth);
                    int n = d.Id == "sofa" ? 3 : 1; for (int i = 0; i < n; i++) { float a = -arm+2*arm*i/n+.01f, b = -arm+2*arm*(i+1)/n-.01f;
                        p(a,-.32f,-.55f,b,.02f,.97f,Mat.Fabric,cloth*1.08f); p(a,.02f,-.6f,b,.82f,-.28f,Mat.Fabric,cloth*1.12f); } break;
                case "table":
                    p(-1,.88f,-1,1,1,1,Mat.Glass,C(.6f,.82f,.8f)); p(-.85f,-.5f,-.8f,.85f,-.42f,.8f,Mat.Wood,oak);
                    foreach (float sx in new[]{-.95f,.87f}) foreach (float sz in new[]{-.95f,.81f}) p(sx,-1,sz,sx+.08f,.88f,sz+.14f,Mat.Metal,steel); break;
                case "desk":
                    p(-1,.9f,-1,1,1,1,Mat.Wood,oak); p(-.97f,-1,-.95f,-.92f,.9f,.95f,Mat.Enamel,white); p(.4f,-.8f,-.95f,.97f,.9f,.9f,Mat.Enamel,white);
                    for (int i=0;i<3;i++){ float y=-.74f+i*.54f; p(.43f,y,.88f,.94f,y+.5f,.95f,Mat.Enamel,white*.96f); p(.6f,y+.34f,.94f,.78f,y+.38f,1,Mat.Metal,steel);} 
                    p(.45f,-1,-.9f,.93f,-.8f,.8f,Mat.Metal,steel); break;
                case "shelf":
                    p(-1,-1,-1,-.93f,1,1,Mat.Wood,walnut); p(.93f,-1,-1,1,1,1,Mat.Wood,walnut); p(-.95f,-1,-1,.95f,1,-.92f,Mat.Wood,walnut*.8f);
                    for (int i=0;i<=5;i++){ float y=-1+i*.392f; p(-.94f,y,-.95f,.94f,y+.035f,1,Mat.Wood,walnut); } break;
                case "mirror":
                    p(-1,-1,-1,1,1,.4f,Mat.Wood,oak); p(-.9f,-.96f,.35f,.9f,.96f,.75f,Mat.Screen,C(.75f,.82f,.86f));
                    p(-1,-1,.3f,-.9f,1,1,Mat.Wood,oak); p(.9f,-1,.3f,1,1,1,Mat.Wood,oak); p(-.9f,.96f,.3f,.9f,1,1,Mat.Wood,oak); p(-.9f,-1,.3f,.9f,-.96f,1,Mat.Wood,oak); break;
                case "mattress":
                    p(-1,-1,-1,1,1,1,Mat.Fabric,C(.9f,.88f,.82f)); break;
                case "washer":
                    p(-1,-.95f,-1,1,1,.92f,Mat.Enamel,white); p(-.9f,-1,-.9f,.9f,-.95f,.85f,Mat.Rubber,dark);
                    p(-.95f,.68f,.9f,.95f,.95f,.96f,Mat.Enamel,steel); p(.35f,.74f,.94f,.85f,.9f,.98f,Mat.Glow,C(.3f,.7f,1)); p(-.8f,.72f,.95f,-.62f,.9f,1,Mat.Metal,dark);
                    p(-.62f,-.6f,.9f,.62f,.42f,.97f,Mat.Metal,steel); p(-.5f,-.5f,.95f,.5f,.32f,1,Mat.Screen,dark); break;
                case "wardrobe":
                    Case(p, oak, .06f);
                    for (int i=0;i<3;i++){ float a=-.95f+i*.64f; p(a,-.88f,.92f,a+.62f,.95f,.97f,Mat.Wood,i==1?white:oak*1.12f); p(a+(i==2?.05f:.53f),-.1f,.96f,a+(i==2?.09f:.57f),.14f,1,Mat.Metal,steel);} break;
                case "aquarium":
                    p(-1,-1,-1,1,-.85f,1,Mat.Rubber,dark); p(-1,.9f,-1,1,1,1,Mat.Rubber,dark); p(-.94f,-.86f,-.9f,.94f,-.7f,.9f,Mat.Cardboard,C(.85f,.72f,.5f));
                    p(-.94f,-.7f,-.9f,.94f,.62f,.9f,Mat.Glass,C(.2f,.6f,.75f)); p(-1,-.86f,-1,1,.92f,1,Mat.Glass,C(.75f,.9f,.92f));
                    p(-.4f,-.1f,-.1f,-.22f,.1f,.05f,Mat.Glow,C(1,.45f,.1f)); p(.3f,.2f,.1f,.45f,.36f,.25f,Mat.Glow,C(1,.7f,.1f)); p(.5f,-.7f,-.5f,.62f,.3f,-.35f,Mat.Leaf,C(.2f,.55f,.25f)); break;
                case "fridge":
                    p(-1,-.97f,-1,1,1,.85f,Mat.Enamel,steel); p(-.9f,-1,-.9f,.9f,-.97f,.8f,Mat.Rubber,dark);
                    p(-.99f,-.95f,.86f,.99f,.28f,.95f,Mat.Enamel,steel*1.1f); p(-.99f,.3f,.86f,.99f,.99f,.95f,Mat.Enamel,steel*1.1f);
                    p(.8f,-.35f,.95f,.87f,.2f,1,Mat.Metal,dark); p(.8f,.38f,.95f,.87f,.75f,1,Mat.Metal,dark); break;
                case "piano":
                    p(-1,-1,-1,1,.96f,-.1f,Mat.Enamel,dark); p(-1,.94f,-1,1,1,.02f,Mat.Enamel,dark*1.4f); p(-1,-.1f,-.1f,1,.12f,.98f,Mat.Enamel,dark);
                    p(-.9f,.12f,.2f,.9f,.16f,.92f,Mat.Enamel,white); for (int i=0;i<24;i++) if (i%7!=2&&i%7!=6) { float a=-.87f+i*.073f; p(a,.16f,.2f,a+.035f,.2f,.62f,Mat.Rubber,dark);} 
                    p(-1,-1,.7f,-.88f,-.1f,.9f,Mat.Enamel,dark); p(.88f,-1,.7f,1,-.1f,.9f,Mat.Enamel,dark); p(-.12f,-.95f,-.1f,.12f,-.9f,.35f,Mat.Metal,C(.85f,.65f,.25f)); break;
            }
            return o;
        }

        static void Case(System.Action<float,float,float,float,float,float,Mat,Color> p, Color c, float foot)
        {
            p(-1,-1+foot,-1,1,1,.92f,Mat.Wood,c); p(-.95f,-1,-.9f,.95f,-1+foot,.8f,Mat.Wood,c*.6f);
        }
        static void Drawers(System.Action<float,float,float,float,float,float,Mat,Color> p, int cols, int rows, float y0, float y1, Color c)
        {
            float h=(y1-y0)/rows;
            for (int i=0;i<rows;i++){ p(-.92f,y0+h*i+.03f,.9f,.92f,y0+h*(i+1)-.03f,.96f,Mat.Wood,c); p(-.15f,y0+h*(i+.5f)-.04f,.95f,.15f,y0+h*(i+.5f)+.04f,1,Mat.Metal,new Color(.8f,.65f,.3f)); }
        }
        static Color C(float r, float g, float b) { return new Color(r, g, b, 1); }
    }
}
