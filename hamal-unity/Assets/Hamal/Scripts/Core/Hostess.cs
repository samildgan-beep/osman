using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    public enum Talk { Greet, Where, Done, Hurt, Wall, Rest, Idle, Bye }

    /// Ev sahibi kadınlar: her işte biri evdedir. Kimliği, insan modelinin adı ve konuşmaları.
    public sealed class Hostess
    {
        public string Id, Tr, En; public bool Newlywed; public string[][] Lines;
        public string Name { get { return L.T(Tr, En); } }
        public string Line(Talk t, int n) { var a = Lines[(int)t]; return a[(n % a.Length + a.Length) % a.Length]; }

        static Hostess H(string id, string tr, string en, bool newly, params string[] lines) { var h = new Hostess { Id = id, Tr = tr, En = en, Newlywed = newly, Lines = new string[8][] }; for (int i = 0; i < 8; i++) h.Lines[i] = lines[i].Split('|'); return h; }

        public static readonly Hostess[] All =
        {
            H("elif", "Elif Hanım", "Elif", true, "Hoş geldiniz! Geçen hafta evlendik, bu ilk evimiz.|Hoş geldiniz usta, yeni gelinim ben, her şey çeyizimden!", "Yeşil yere koyarsanız çok sevinirim.|Tam şuraya, eşimle ölçüp biçtik.", "Ay ne güzel oldu, ellerinize sağlık!|Tam hayal ettiğim gibi, teşekkürler!", "Eyvah, o çeyizimdendi!|Aman dikkat, daha hiç kullanmadık!", "Duvarları daha dün boyattık!|Aman duvara değmesin, yeni boyandı.", "Oturun soluklanın, çay koyayım mı?|Beliniz ağrımasın, acele yok.", "Perdeleri de bugün takacağız inşallah.|Düğünden beri koli açıyoruz.", "Allah razı olsun, eviniz şen olsun!"),
            H("pelin", "Pelin Hanım", "Pelin", true, "Merhaba! Balayından dün döndük, ev bomboş.|Hoş geldiniz, eşim işte, evi ben karşılıyorum.", "Işık alan yere koyalım, yeşil yere.|Orayı işaretledim, görüyor musunuz?", "Harika, resmini hemen eşime atıyorum!|Süper oldu, tam yerine oturdu.", "Ay, düğün hediyesiydi o!|Yavaş lütfen, taksidi bitmedi!", "Depozito yanmasın, duvara dikkat!|Duvar çizildi galiba…", "Bir su getireyim, dinlenin biraz.|Belinizi tuttunuz, iyi misiniz?", "Şuraya bir tablo mu assak?|Yeni ev kokusu çok güzel.", "Çok teşekkürler, sizi herkese önereceğim!"),
            H("ayla", "Ayla Hanım", "Ayla", false, "Hoş geldiniz, yol yorgunusunuzdur.|Buyurun, kapı açık, ayakkabıyla girebilirsiniz.", "Yeşil yere lütfen, komşular uyuyor.|Oraya bırakıverin, eğilerek ama!", "Elinize sağlık, pek güzel durdu.|Oh, bir eksik daha bitti.", "Aa, kırılmadı değil mi?|Aman yavaş, canınız da eşya da kıymetli.", "Duvar olur, yeter ki siz sakatlanmayın.|Biraz sağa sola bakın usta.", "Dinlenin, limonata yaptım.|Bel şakaya gelmez, oturun.", "Çiçekleri de balkona dizeceğim.|Bu apartman eskidir ama komşusu iyidir.", "Allah kazancınıza bereket versin."),
            H("nermin", "Nermin Hanım", "Nermin", false, "Günaydın. Toplantım var, hızlı ama özenli olalım.|Hoş geldiniz, liste bende, başlayabiliriz.", "Plana göre yeri yeşil işaretli.|Oraya, lütfen düz dursun.", "Güzel, bir maddeyi daha sildim.|Teşekkürler, tam yerinde.", "Bunu tutanağa yazmak zorundayım.|Lütfen daha dikkatli olun.", "Duvar masrafı hesaptan düşer, biliyorsunuz.|Köşeyi biraz geniş dönün.", "Ara verin, iş kazası istemem.|Beş dakika dinlenin, sorun değil.", "Elektrikçi de öğleden sonra gelecek.|Sigortayı kontrol ettim, tamam.", "İşinizi iyi yaptınız, teşekkür ederim."),
            H("muzeyyen", "Müzeyyen Teyze", "Auntie Müzeyyen", false, "Hoş geldin evladım, kapıda kalma.|Gel yavrum gel, maşallah aslan gibisin.", "Şuraya koyuver yavrum, yeşil yere.|Hah, oraya, rahmetli de oraya severdi.", "Ellerin dert görmesin evladım.|Maşallah, tüy gibi taşıdın!", "Ah yavrum, o annemden yadigârdı!|Canın sağ olsun ama yavaş evladım.", "Duvar dediğin boyanır, sen kendine bak.|Yavaş yavrum, duvarı yıkacaksın!", "Otur evladım, belini üşütme, çorba var.|Dinlen yavrum, eşya kaçmıyor.", "Benim bey de zamanında hamaldı.|Böreği fırına verdim, kokuyor mu?", "Allah senden razı olsun evladım, börek al yanına."),
        };
    }

    /// Ev sahibinin durduğu yerler ve aralarındaki yol: köşe → oda kapısı → koridor → kapı → köşe.
    public static class HostPath
    {
        public const float Radius = .24f;
        /// 0 salon, 1 yatak odası, 2 mutfak: eşya yerlerinden ve kapıdan uzak köşeler.
        public static Vector3 Stand(BuildingPlan p, int i) { float y = p.FloorY; return i == 0 ? new Vector3(p.Ax1 - .6f, y, p.FrontDepth - .55f) : i == 1 ? new Vector3(p.Ax0 + .6f, y, p.FrontDepth - .55f) : new Vector3(p.Ax0 + .55f, y, p.BackZ + .55f); }
        static float DoorX(BuildingPlan p, int i) { return p.Ax0 + p.AW * (i == 0 ? .75f : .25f); }
        public static List<Vector3> Route(BuildingPlan p, int from, int to)
        {
            var r = new List<Vector3> { Stand(p, from) }; if (from == to) return r; float y = p.FloorY; System.Func<int, float, Vector3> door = (i, o) => new Vector3(DoorX(p, i), y, i == 2 ? p.BackZ + o : p.FrontDepth - o);
            r.Add(door(from, .55f)); r.Add(new Vector3(DoorX(p, from), y, p.CorrZ)); if (DoorX(p, from) != DoorX(p, to)) r.Add(new Vector3(DoorX(p, to), y, p.CorrZ)); r.Add(door(to, .55f)); r.Add(Stand(p, to)); return r;
        }
        public static bool InFlat(BuildingPlan p, Vector3 v) { return v.x > p.Ax0 && Mathf.Abs(v.y - p.FloorY) < 1.2f && v.z > 0; }
    }
}
