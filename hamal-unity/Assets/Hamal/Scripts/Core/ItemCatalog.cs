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
        public bool Art;            // hazır, dokulu modeli var (Resources/Models/<Id>)
        public int Pay, MinRep;
        /// Yalnızca bu parçasından tutulur (saksı): parçanın merkezi ve yarı boyu. Hub boşsa her yerinden tutulabilir.
        public Vector3 Hub, HubExt; public bool HasHub { get { return HubExt.x > 0; } }
        public ItemDef Only(Vector3 hub, Vector3 ext) { Hub = hub; HubExt = ext; return this; }
        public string Name { get { return L.T(Tr, En); } }
        /// Bu ağırlık başlangıç gücüyle tek kişiye fazla.
        public bool Team { get { return Mass > 42f; } }
    }

    public static partial class ItemCatalog
    {
        public static readonly List<ItemDef> All = new List<ItemDef>
        {
            D("box", "Koli", "Moving box", .55f,.42f,.42f, 12, .15f, Room.Living, 60, 0),
            D("books", "Kitap kolisi", "Box of books", .48f,.36f,.36f, 24, .05f, Room.Bedroom, 80, 0),
            D("chair", "Sandalye", "Chair", .434f,.973f,.576f, 6, .15f, Room.Kitchen, 45, 0, art: true),
            D("nightstand", "Komodin", "Nightstand", .55f,.551f,.45f, 17, .2f, Room.Bedroom, 70, 0, art: true),
            D("plant", "Salon bitkisi", "House plant", .587f,1.336f,.634f, 34, .5f, Room.Living, 85, 0, up: true, art: true).Only(new Vector3(-.0445f, -.4025f, .0465f), new Vector3(.2335f, .2665f, .2335f)),
            D("vase", "Seramik vazo", "Ceramic vase", .265f,.52f,.264f, 5, .95f, Room.Living, 95, 0, art: true),
            D("pouf", "Puf", "Pouf", .885f,.624f,.621f, 9, 0f, Room.Living, 60, 0, art: true),
            D("stool", "Bar taburesi", "Bar stool", .461f,1.023f,.471f, 7, .05f, Room.Kitchen, 50, 0, art: true),
            D("coffee", "Orta sehpa", "Coffee table", 1.202f,.39f,.6f, 21, .15f, Room.Living, 120, 1, art: true),
            D("roundtable", "Yuvarlak masa", "Round table", .796f,.746f,.796f, 26, .15f, Room.Kitchen, 150, 1, art: true),
            D("microwave", "Mikrodalga", "Microwave", .52f,.32f,.4f, 14, .45f, Room.Kitchen, 90, 0),
            D("tv", "Televizyon", "Television", 1.24f,.76f,.12f, 17, .8f, Room.Living, 170, 1, front: true),
            D("armchair", "Berjer", "Armchair", .848f,1.065f,.766f, 29, .1f, Room.Living, 150, 1, art: true),
            D("lounge", "Dinlenme koltuğu", "Lounge chair", .86f,.996f,1.014f, 27, .1f, Room.Living, 190, 2, art: true),
            D("table", "Cam sehpa", "Glass table", 1.05f,.44f,.6f, 22, .85f, Room.Living, 180, 2),
            D("desk", "Çalışma masası", "Desk", 1.3f,.75f,.62f, 35, .2f, Room.Bedroom, 190, 2),
            D("shelf", "Kitaplık", "Bookshelf", 1.078f,1.556f,.371f, 39, .2f, Room.Living, 210, 2, art: true),
            D("console", "Televizyon ünitesi", "TV unit", 1.83f,.51f,.39f, 41, .25f, Room.Living, 230, 3, art: true),
            D("mirror", "Boy aynası", "Tall mirror", .7f,1.7f,.07f, 15, 1f, Room.Bedroom, 240, 3, front: true),
            D("mattress", "Yatak", "Mattress", 1.4f,1.95f,.2f, 27, 0f, Room.Bedroom, 180, 3),
            D("washer", "Çamaşır makinesi", "Washing machine", .6f,.85f,.58f, 68, .3f, Room.Bath, 290, 3),
            D("sofa", "Kanepe", "Sofa", 1.95f,.766f,.883f, 60, .1f, Room.Living, 340, 4, art: true),
            D("wardrobe", "Gardırop", "Wardrobe", 1.15f,2.0f,.58f, 76, .25f, Room.Bedroom, 380, 5),
            D("aquarium", "Akvaryum", "Aquarium", .9f,.55f,.42f, 36, .95f, Room.Living, 360, 5, up: true),
            D("fridge", "Buzdolabı", "Refrigerator", .7f,1.82f,.68f, 80, .35f, Room.Kitchen, 430, 6, up: true),
            D("piano", "Duvar piyanosu", "Upright piano", 1.42f,1.2f,.6f, 150, .5f, Room.Living, 900, 9),
        };

        public static ItemDef Get(string id) { return All.Find(d => d.Id == id); }

        static ItemDef D(string id, string tr, string en, float x, float y, float z, float mass, float fragile, Room room, int pay, int rep, bool front = false, bool up = false, bool art = false)
        {
            return new ItemDef { Id = id, Tr = tr, En = en, Size = new Vector3(x, y, z), Mass = mass, Fragile = fragile, Room = room, Pay = pay, MinRep = rep, FrontFragile = front, KeepUpright = up, Art = art };
        }
    }
}
