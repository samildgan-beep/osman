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

    public static partial class ItemCatalog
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
    }
}
