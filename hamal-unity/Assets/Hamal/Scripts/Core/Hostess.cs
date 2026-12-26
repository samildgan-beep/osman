using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    public enum Talk { Greet, Where, Done, Hurt, Wall, Rest, Idle, Bye, /* çizik eşyayı görünce */ Scratch, /* çok hasarlı eşya */ Wreck, /* iş sonu pazarlığı */ Haggle }

    /// Ev sahibi kadınlar: her işte biri evdedir. Kimliği, insan modelinin adı ve konuşmaları.
    public sealed class Hostess
    {
        public string Id, Tr, En; public bool Newlywed; public string[][] Lines = new string[11][], LinesEn = new string[11][];
        public string Name { get { return L.T(Tr, En); } }
        public string Line(Talk t, int n) { var a = L.Turkish ? Lines[(int)t] : LinesEn[(int)t]; return a[(n % a.Length + a.Length) % a.Length]; }

        static Hostess H(string id, string tr, string en, bool newly) { return new Hostess { Id = id, Tr = tr, En = en, Newlywed = newly }; }
        /// Aynı durum için sözler | ile ayrılır, sırayla söylenir.
        Hostess Say(Talk t, string tr, string en) { Lines[(int)t] = tr.Split('|'); LinesEn[(int)t] = en.Split('|'); return this; }

        public static readonly Hostess[] All =
        {
            H("elif", "Elif Hanım", "Elif", true)
                .Say(Talk.Greet, "Hoş geldiniz! Geçen hafta evlendik, bu ilk evimiz.|Hoş geldiniz usta, yeni gelinim ben, her şey çeyizimden!", "Welcome! We got married last week, this is our very first home.|Hello, boss! I'm the new bride, all of this is from my dowry!")
                .Say(Talk.Where, "Yeşil yere koyarsanız çok sevinirim.|Tam şuraya, eşimle ölçüp biçtik.", "I'd be so happy if you put it on the green spot.|Right there! My husband and I measured it all.")
                .Say(Talk.Done, "Ay ne güzel oldu, ellerinize sağlık!|Tam hayal ettiğim gibi, teşekkürler!", "Oh, it looks lovely, thank you!|Just how I dreamed it, thanks!")
                .Say(Talk.Hurt, "Eyvah, o çeyizimdendi!|Aman dikkat, daha hiç kullanmadık!", "Oh no, that was from my dowry!|Careful, we haven't even used it yet!")
                .Say(Talk.Wall, "Duvarları daha dün boyattık!|Aman duvara değmesin, yeni boyandı.", "We painted those walls yesterday!|Please, not the wall, the paint is fresh!")
                .Say(Talk.Rest, "Oturun soluklanın, çay koyayım mı?|Beliniz ağrımasın, acele yok.", "Sit down and catch your breath. Shall I make tea?|Mind your back, there's no hurry.")
                .Say(Talk.Idle, "Perdeleri de bugün takacağız inşallah.|Düğünden beri koli açıyoruz.", "The curtains go up today too, hopefully.|We've been opening boxes since the wedding.")
                .Say(Talk.Bye, "Allah razı olsun, eviniz şen olsun!", "Bless you both, thank you so much!")
                .Say(Talk.Scratch, "Aa, burası çizilmiş! Daha yeni gelin eşyası bu…|Bu çizik de ne? Eşim görmesin!|Ağlayacağım şimdi, gıcır gıcırdı bu!|Olsun… üstüne dantel örterim artık.", "Wait, is that a scratch? It was brand new…|What is this mark? My husband must not see it!|I'm going to cry, it was spotless this morning!|Well… I suppose a doily will cover it.")
                .Say(Talk.Wreck, "Mahvolmuş bu! Annem duyarsa bayılır!|Bu artık çeyiz değil, hurda!", "It's ruined! My mother will faint when she hears!|This isn't a dowry any more, it's scrap!")
                .Say(Talk.Haggle, "Eşyayı geçtim, binayı da mahvettin! Yeni evliyiz biz, şu fiyattan biraz düşelim.|Binayı da mahvettin usta! Komşulara ne diyeceğim? Bu kadar veririm.", "Never mind the furniture, you wrecked the building too! We're newlyweds, let's bring that price down.|You ruined the building as well! What do I tell the neighbours? This is what I'll pay."),
            H("pelin", "Pelin Hanım", "Pelin", true)
                .Say(Talk.Greet, "Merhaba! Balayından dün döndük, ev bomboş.|Hoş geldiniz, eşim işte, evi ben karşılıyorum.", "Hi! We got back from our honeymoon yesterday, the place is empty.|Welcome! My husband is at work, so you've got me.")
                .Say(Talk.Where, "Işık alan yere koyalım, yeşil yere.|Orayı işaretledim, görüyor musunuz?", "Let's put it where the light is, on the green spot.|I marked it over there, can you see it?")
                .Say(Talk.Done, "Harika, resmini hemen eşime atıyorum!|Süper oldu, tam yerine oturdu.", "Great, I'm sending my husband a photo right now!|Perfect, it fits just right.")
                .Say(Talk.Hurt, "Ay, düğün hediyesiydi o!|Yavaş lütfen, taksidi bitmedi!", "Hey, that was a wedding present!|Gently, please! We're still paying for it!")
                .Say(Talk.Wall, "Duvara dikkat!|Duvar çizildi galiba…", "Watch the wall!|I think you just scraped the wall…")
                .Say(Talk.Rest, "Bir su getireyim, dinlenin biraz.|Belinizi tuttunuz, iyi misiniz?", "Let me get you some water, take a break.|You're holding your back, are you all right?")
                .Say(Talk.Idle, "Şuraya bir tablo mu assak?|Yeni ev kokusu çok güzel.", "Should we hang a picture there?|I love that new-home smell.")
                .Say(Talk.Bye, "Çok teşekkürler, sizi herkese önereceğim!", "Thank you so much, I'll recommend you to everyone!")
                .Say(Talk.Scratch, "Bir saniye… bu çizik önceden yoktu!|Bunun fotoğrafını çekiyorum, çizilmiş!|Hmm, 'vintage' mı oldu şimdi bu?|Ya, taksidi bitmeden eskidi!", "One second… that scratch wasn't there before!|I'm taking a photo of that scratch!|Hmm, so is it 'vintage' now?|Oh come on, it got old before we finished paying for it!")
                .Say(Talk.Wreck, "Şaka mı bu? Resmen parçalanmış!|Bunu internete yazsam bir yıldız alırsınız!", "Is this a joke? It's practically in pieces!|If I post this online you're getting one star!")
                .Say(Talk.Haggle, "Bir de merdivenlere bak, binayı da mahvettin! Tam ücret beklemiyorsun herhâlde?|Binayı da mahvettin! Yorum yazmamı istemiyorsan indirim yapalım.", "And look at the stairs, you wrecked the building too! You don't expect full price, do you?|You wrecked the building as well! How about a discount and I skip the review?"),
            H("ayla", "Ayla Hanım", "Ayla", false)
                .Say(Talk.Greet, "Hoş geldiniz, yol yorgunusunuzdur.|Buyurun, kapı açık, ayakkabıyla girebilirsiniz.", "Welcome, you must be tired from the road.|Come in, the door is open. Shoes are fine.")
                .Say(Talk.Where, "Yeşil yere lütfen, komşular uyuyor.|Oraya bırakıverin, eğilerek ama!", "On the green spot, please. The neighbours are asleep.|Just set it down there, and bend your knees!")
                .Say(Talk.Done, "Elinize sağlık, pek güzel durdu.|Oh, bir eksik daha bitti.", "Well done, it looks very nice there.|Ah, one less thing to worry about.")
                .Say(Talk.Hurt, "Aa, kırılmadı değil mi?|Aman yavaş, canınız da eşya da kıymetli.", "Oh! It isn't broken, is it?|Gently now. You matter as much as the furniture.")
                .Say(Talk.Wall, "Duvar olur, yeter ki siz sakatlanmayın.|Biraz sağa sola bakın usta.", "Walls are walls, just don't hurt yourselves.|Look left and right a little, boss.")
                .Say(Talk.Rest, "Dinlenin, limonata yaptım.|Bel şakaya gelmez, oturun.", "Rest a while, I made lemonade.|Backs are no joke. Sit down.")
                .Say(Talk.Idle, "Çiçekleri de balkona dizeceğim.|Bu apartman eskidir ama komşusu iyidir.", "I'll put my flowers out on the balcony.|It's an old building, but the neighbours are good.")
                .Say(Talk.Bye, "Allah kazancınıza bereket versin.", "May your work always be plentiful.")
                .Say(Talk.Scratch, "Aa, şurası çizilmiş galiba. Gözlüğümü takayım…|Ufak bir çizik olmuş, canınız sağ olsun.|Ah, kenarı sıyrılmış. Biraz cila ister.|Bunu duvara çevirelim de görünmesin.", "Oh, is that a scratch? Let me get my glasses…|A little scratch. Well, these things happen.|Ah, the edge is scuffed. It needs some polish.|Let's turn that side to the wall, shall we?")
                .Say(Talk.Wreck, "Eyvah eyvah, bu toparlanmaz artık!|Yirmi yıl kullandım, yirmi dakikada bitirdiniz!", "Oh my, there's no fixing that!|I had it for twenty years and you finished it in twenty minutes!")
                .Say(Talk.Haggle, "Kusura bakmayın ama binayı da mahvettiniz. Biraz indirim yapsanız?|Güzel çalıştınız da… binayı da mahvettiniz evladım. Şuna anlaşalım.", "I'm sorry to say it, but you wrecked the building too. A small discount, perhaps?|You worked hard, but… you ruined the building as well. Shall we agree on this?"),
            H("nermin", "Nermin Hanım", "Nermin", false)
                .Say(Talk.Greet, "Günaydın. Toplantım var, hızlı ama özenli olalım.|Hoş geldiniz, liste bende, başlayabiliriz.", "Good morning. I have a meeting, so quick but careful, please.|Welcome. I have the list here, we can start.")
                .Say(Talk.Where, "Plana göre yeri yeşil işaretli.|Oraya, lütfen düz dursun.", "The place is marked in green, as planned.|Over there, and keep it straight, please.")
                .Say(Talk.Done, "Güzel, bir maddeyi daha sildim.|Teşekkürler, tam yerinde.", "Good, that's another item off my list.|Thank you, exactly in place.")
                .Say(Talk.Hurt, "Bunu tutanağa yazmak zorundayım.|Lütfen daha dikkatli olun.", "I'll have to write that down.|Please be more careful.")
                .Say(Talk.Wall, "Duvarı gördüm, dikkat edin.|Köşeyi biraz geniş dönün.", "I saw that. Mind the wall.|Take the corner a little wider.")
                .Say(Talk.Rest, "Ara verin, iş kazası istemem.|Beş dakika dinlenin, sorun değil.", "Take a break, I don't want an accident here.|Five minutes' rest, no problem.")
                .Say(Talk.Idle, "Elektrikçi de öğleden sonra gelecek.|Sigortayı kontrol ettim, tamam.", "The electrician is coming this afternoon.|I checked the fuse box. All good.")
                .Say(Talk.Bye, "İşinizi iyi yaptınız, teşekkür ederim.", "You did your job well. Thank you.")
                .Say(Talk.Scratch, "Çizik. Listede 'çizik yok' yazıyordu.|Bunu not ediyorum: sol yüzey, bir çizik.|Bu eşya sizden önce kusursuzdu.|Dikkatli olun demiştim, değil mi?", "A scratch. My list says 'no scratches'.|I'm noting this down: one scratch, visible.|This piece was flawless before you arrived.|I did say 'careful', didn't I?")
                .Say(Talk.Wreck, "Bu kabul edilemez. Tam hasar.|Bunu taşıma değil, yıkım olarak yazıyorum.", "This is unacceptable. Total loss.|I'm filing this under 'demolition', not 'moving'.")
                .Say(Talk.Haggle, "Raporum hazır: binayı da mahvettiniz. Yeni teklifim budur.|Madde yedi: binayı da mahvettiniz. Ücreti buna göre düzelttim.", "My report is ready: you wrecked the building too. This is my revised offer.|Item seven: you wrecked the building as well. I adjusted the fee accordingly."),
            H("muzeyyen", "Müzeyyen Teyze", "Auntie Müzeyyen", false)
                .Say(Talk.Greet, "Hoş geldin evladım, kapıda kalma.|Gel yavrum gel, maşallah aslan gibisin.", "Welcome, my dear, don't stand at the door.|Come in, come in. Look at you, strong as a lion!")
                .Say(Talk.Where, "Şuraya koyuver yavrum, yeşil yere.|Hah, oraya, rahmetli de oraya severdi.", "Pop it down over there, dear, on the green.|Yes, there! My late husband liked it there too.")
                .Say(Talk.Done, "Ellerin dert görmesin evladım.|Maşallah, tüy gibi taşıdın!", "Bless your hands, my dear.|My, you carried it like a feather!")
                .Say(Talk.Hurt, "Ah yavrum, o annemden yadigârdı!|Canın sağ olsun ama yavaş evladım.", "Oh dear, that was my mother's!|Never mind, dear, but do go slowly.")
                .Say(Talk.Wall, "Duvar dediğin boyanır, sen kendine bak.|Yavaş yavrum, duvarı yıkacaksın!", "Walls can be painted, dear, look after yourself.|Slowly, dear, you'll knock the wall down!")
                .Say(Talk.Rest, "Otur evladım, belini üşütme, çorba var.|Dinlen yavrum, eşya kaçmıyor.", "Sit down, dear, there's soup on the stove.|Rest, my dear, the furniture isn't going anywhere.")
                .Say(Talk.Idle, "Benim bey de zamanında hamaldı.|Böreği fırına verdim, kokuyor mu?", "My husband was a mover too, in his day.|The pastry is in the oven, can you smell it?")
                .Say(Talk.Bye, "Allah senden razı olsun evladım, börek al yanına.", "Bless you, my dear. Take some pastry with you!")
                .Say(Talk.Scratch, "Ah yavrum, çizmişsin bunu! Neyse, benim de yüzüm çizgili.|Şu çiziğe bak, kedi mi tırmaladı bunu?|Evladım, bu çizik rahmetliden kalmadı, senden kaldı!|Aman, biraz ceviz sürerim, geçer.", "Oh dear, you scratched it! Well, I have wrinkles too.|Look at that scratch, did a cat do this?|My dear, that scratch isn't from my late husband, it's from you!|Never mind, I'll rub a walnut on it.")
                .Say(Talk.Wreck, "Yavrum sen bunu taşımamışsın, dövmüşsün!|Ah ah, annemin yadigârı gitti elden!", "My dear, you didn't carry it, you beat it up!|Oh no, my mother's keepsake is gone!")
                .Say(Talk.Haggle, "Yavrum binayı da mahvettin! Emekli maaşım bu kadarına yeter.|Binayı da mahvettin evladım! Şu kadar vereyim, üstüne börek.", "My dear, you wrecked the building too! My pension only stretches to this.|You ruined the building as well, my dear! I'll give you this much, plus pastry."),
        };
    }

    /// Ev sahibinin durduğu yerler ve aralarındaki yol: köşe → oda kapısı → koridor → kapı → köşe.
    public static class HostPath
    {
        public const float Radius = .24f; /// Daire kapısının iç yanı: hamalı burada bekler
        public const int Door = 3;
        /// 0 salon, 1 yatak odası, 2 mutfak: eşya yerlerinden ve kapıdan uzak köşeler; 3 daire kapısının yanı (geçişi kapatmaz).
        public static Vector3 Stand(BuildingPlan p, int i) { float y = p.FloorY; return i == Door ? new Vector3(p.Ax0 + .5f, y, p.CorrZ + p.CorrW / 2 - .26f) : i == 0 ? new Vector3(p.Ax1 - .6f, y, p.FrontDepth - .55f) : i == 1 ? new Vector3(p.Ax0 + .6f, y, p.FrontDepth - .55f) : new Vector3(p.Ax0 + .55f, y, p.BackZ + .55f); }
        static float DoorX(BuildingPlan p, int i) { return i == Door ? p.Ax0 + .5f : p.Ax0 + p.AW * (i == 0 ? .75f : .25f); }
        public static List<Vector3> Route(BuildingPlan p, int from, int to)
        {
            var r = new List<Vector3> { Stand(p, from) }; if (from == to) return r; float y = p.FloorY; System.Func<int, float, Vector3> door = (i, o) => new Vector3(DoorX(p, i), y, i == 2 ? p.BackZ + o : p.FrontDepth - o);
            if (from != Door) { r.Add(door(from, .55f)); r.Add(new Vector3(DoorX(p, from), y, p.CorrZ)); } if (to != Door) { if (DoorX(p, from) != DoorX(p, to)) r.Add(new Vector3(DoorX(p, to), y, p.CorrZ)); r.Add(door(to, .55f)); } r.Add(Stand(p, to)); return r;
        }
        /// Noktanın bulunduğu oda (ev sahibinin duracağı köşe); koridor ve banyo için -1.
        public static int RoomAt(BuildingPlan p, Vector3 v) { Room r; return !Walkway.InRoom(p, v, out r) || r == Room.Bath ? -1 : r == Room.Living ? 0 : r == Room.Bedroom ? 1 : 2; }
        public static bool InFlat(BuildingPlan p, Vector3 v) { return v.x > p.Ax0 && Mathf.Abs(v.y - p.FloorY) < 1.2f && v.z > 0; }
        /// Daire kapısının önü ya da içi: ev sahibi hamalı görür ve onunla konuşur.
        public static bool AtHome(BuildingPlan p, Vector3 v) { float x = v.x - p.Ax0, z = v.z - p.CorrZ; return InFlat(p, v) || Mathf.Abs(v.y - p.FloorY) < 1.2f && v.z > 0 && x * x + z * z < 9; }
    }
}
