using UnityEngine;

namespace Hamal.Core
{
    /// Ev sahiplerinin sözleri: her kadın, her olay için en az altı ayrı cümle. {item} eşya, {room} oda, {side} yön, {treat} ikram, {list} gün boyu olanlar.
    public static class HostLines
    {
        public const int Kinds = 22, Least = 6;

        public static void Fill()
        {
            foreach (var h in Hostess.All) for (int t = 0; t < Kinds; t++) if (h.Lines[t] == null) h.Lines[t] = Shared((Talk)t).Split('|');
            Elif(Hostess.Find("elif")); Pelin(Hostess.Find("pelin")); Ayla(Hostess.Find("ayla")); Nermin(Hostess.Find("nermin")); Muzeyyen(Hostess.Find("muzeyyen"));
        }

        /// Türkçe oyunda, kadının kendine özgü sözü olmayan durumlar.
        static string Shared(Talk t)
        {
            switch (t)
            {
                case Talk.Lead: return "Gelin, göstereyim: yeri {room}.|Beni takip edin, {room} bu tarafta.|{item} {room} tarafına gidecek, buyurun.|Ben önden gideyim, siz arkamdan gelin.";
                case Talk.Door: return "Kapıyı tutuyorum, rahat geçin.|Ben çekildim, buyurun.|Yavaş yavaş, kapı bende.|Geçin geçin, tuttum.";
                case Talk.Near: return "Duvara yaklaştınız, aman!|Dikkat, değecek!|Biraz açılın duvardan.|Kenara az kaldı!";
                case Talk.Dear: return "Olamaz, en kıymetli eşyam çizilmiş!|Bunun değerini biliyor musunuz siz?|İçim gitti, gözüm gibi bakıyordum buna.|Kaça aldım ben bunu, haberiniz var mı?";
                case Talk.Again: return "Yine mi? Bu ikinci oldu.|Az önce de çizmiştiniz, unutmadım.|İki oldu, lütfen daha dikkatli.|Hâlâ aynı şey, bir çizik daha.";
                case Talk.FedUp: return "Yeter artık! Kaçıncı çizik bu?|Sabrım kalmadı, hepsini saydım!|Bu kadarı fazla! Evimi mi taşıyorsunuz, yıkıyor musunuz?|Artık gerçekten kızdım!";
                case Talk.Fall: return "İyi misiniz?|Aman! Bir yerinize bir şey oldu mu?|Ayağınıza düşmedi ya?|Durun, iyi misiniz?";
                case Talk.Item: return "Neyse ki sağlam görünüyor.|Bir bakayım, kırılmış mı?|Yüreğim ağzıma geldi.|Bu sefer ucuz atlattık.";
                case Talk.Adjust: return "Biraz {side} olsun.|Azıcık {side} kaydırır mısınız?|Şöyle hafif {side}.|Güzel de, biraz {side} lütfen.";
                case Talk.Serve: return "Buyurun, {treat}.|Yoruldunuz, {treat} alın.|Hak ettiniz: {treat}.|Size {treat} getirdim.";
                case Talk.Praise: return "Çok temiz çalışıyorsunuz.|Bir çizik bile yok, bravo!|İçim rahatladı, elinize sağlık.|Böyle devam, harikasınız.";
                case Talk.Fair: return "Tek çizik yok. Paranızın tamamı, helal olsun.|Tertemiz iş, pazarlık etmeye utanırım.|Konuştuğumuz gibi, tamamı burada.";
                default: return "Kolay gelsin.|Dikkatli olalım.|Teşekkür ederim.";
            }
        }

        // Aceleci: kısa keser, saate bakar, heyecanlıdır.
        static void Elif(Hostess h)
        {
            h.En_(Talk.Greet, "Finally, you're here! Come in, come in!|Hi! Quick, quick, guests are coming tonight!|Oh good, you made it! We have so much to do!|Hello! Straight in, no time for shoes!|There you are! I've been watching the window all morning.|Welcome! It's our first home, so let's get moving!");
            h.En_(Talk.Lead, "This way, quick! The {item} goes in the {room}!|Follow me, {room}, hurry!|Come on, I'll run ahead. {room}!|The {item}? {room}! Keep up!|Right behind me, please. To the {room}!|Let's go, let's go, {room} first!");
            h.En_(Talk.Where, "There! Right there!|That spot, by the wall. Perfect.|Just here, and we're done with this one!|Put it here, quick as you can!|See where I'm pointing? There!|Here, here, here!");
            h.En_(Talk.Door, "Go, go, I've got the door!|I'm out of the way, come through!|Door's open, don't stop now!|Quick, my arm's getting tired!|Come on, plenty of room!|Holding it! Go!");
            h.En_(Talk.Near, "Wall, wall, wall!|Oh! Too close!|Watch the side! The side!|Wait, you're going to touch it!|Eek, careful there!|Mind the paint, it's still fresh!");
            h.En_(Talk.Wall, "We painted that yesterday!|Oh no, the wall!|That left a mark, didn't it?|My husband did that wall himself!|Ouch! I felt that one!|Slow down a bit. I can't believe I said that.");
            h.En_(Talk.Scratch, "Hey, that's a scratch! Careful, please.|Oh no, it's marked. Okay, okay, moving on.|A scratch already? We just unpacked it!|Hm. A little one. Watch out next time, okay?|It was brand new this morning!|Okay, not a disaster. But careful!");
            h.En_(Talk.Dear, "No, no, no, not the {item}!|That was our wedding present!|Do you know how long we saved for that?|I'm going to cry. It was perfect!|My mother-in-law bought the {item}! She'll see it tonight!|Oh, my beautiful {item}!");
            h.En_(Talk.Again, "Another one? Seriously?|That's two now! Two!|You already scratched one thing today!|Again? We can't keep doing this!|I said quick, not careless!|Two scratches, and it's not even lunchtime!");
            h.En_(Talk.FedUp, "Stop! Just stop! That's it, I've had enough!|How many is that now? I've lost count!|Do you hate furniture or something?|I can't watch this any more!|No more! One more scratch and I'll carry it myself!|My first home, and you're wrecking it!");
            h.En_(Talk.Fall, "Oh! Are you okay?|Oh my God, your foot! Are you all right?|Hey, are you hurt?|Whoa! You okay?|Did it land on you? Are you okay?|Careful! Is your back all right?");
            h.En_(Talk.Item, "Okay. And the {item}? Please be fine...|Let me see. Did it break?|Phew. My heart stopped for a second.|It's in one piece. I think.|That noise took a year off my life.|Alright, it survived. Let's keep going.");
            h.En_(Talk.Wreck, "It's ruined! Completely ruined!|That was brand new! Look at it!|There's nothing left of it!|What do I tell my husband?|We haven't even used it once!|That's not a scratch, that's a disaster!");
            h.En_(Talk.Adjust, "Ooh, a bit to the {side}!|Quick thing, a little {side}?|Almost! Slightly {side}.|Tiny bit {side}, then it's perfect.|Could you nudge it {side}? Just a touch.|{side}, {side}, a little more {side}!");
            h.En_(Talk.Done, "Yes! I love it there!|Perfect! Next one!|Oh wow, it looks like a real home!|That's it! Just how I dreamed it!|Amazing, you're so fast!|Look at that! I could jump!");
            h.En_(Talk.Serve, "Here, {treat}! Quick break, you earned it.|Take {treat}, you must be dying!|{treat} for you. Two minutes, then back to it!|Here you go, {treat}!|Don't argue, have {treat}.|I grabbed {treat} for you!");
            h.En_(Talk.Praise, "Not one scratch! You're incredible!|We're actually ahead of schedule!|You're the best movers ever, honestly.|I can breathe again. This is going great!|Fast and clean. I'm impressed!|I'm telling all my friends about you!");
            h.En_(Talk.Rest, "Your back! Sit down for a second.|Okay, breathe. Even I can wait a minute.|You look pale. Take a break!|Stop, stop, rest a little.|Are you all right? Put it down for a bit.|One minute's rest. I'll count!");
            h.En_(Talk.Idle, "The curtains go up today too, hopefully.|What time is it? Already?|We've been opening boxes since the wedding.|Where did I put my phone...|Six guests, and no table yet. Great.|I still can't believe it's ours.");
            h.En_(Talk.Bye, "We did it! Thank you, thank you!|All done, and before the guests! You're a miracle!|Thank you so much! It's a home now!|That's everything! I could hug you again!|You saved my evening. Thank you!|Done already? You're amazing!");
            h.En_(Talk.Haggle, "Look, I counted: {list}. We're newlyweds, let's bring the price down.|Okay, quickly: {list}. I can't pay full price for that.|With {list}? Take a little off and we're good.|I hate doing this, but {list}. Here's what I can pay.|My guests will see {list}. That has to cost something.|No time to argue. {list}, so this is my offer.");
            h.En_(Talk.Fair, "Not a scratch! Here, all of it, and thank you!|Full price, no arguing, you were brilliant!|I'd be ashamed to haggle after that. Take it!|Perfect job. Full amount, quick, before I spend it!|You kept every promise. So do I. Here.|All of it! You earned every lira!");
        }

        // Pazarlıkçı: her şeyin fiyatını bilir, indirim kokusu alır.
        static void Pelin(Hostess h)
        {
            h.En_(Talk.Greet, "Hi! Before we start, the price is final, right?|Welcome! My husband's at work, so you'll be dealing with me.|Hello! I got three quotes, you know. Come in.|There you are. You're not charging for the stairs, are you?|Come in! Let's see if you're worth the money.|Hi! I hear you're good. Good and cheap, I hope.");
            h.En_(Talk.Lead, "The {item} goes in the {room}. Follow me.|{room}, this way. No extra charge for walking, I hope.|Come, I'll show you. It's the {room}.|After me. The {item} belongs in the {room}.|This way to the {room}. Mind my investment.|I measured the {room} myself. Come and see.");
            h.En_(Talk.Where, "Right there. I measured it twice.|On that spot. It'll look twice the price there.|There, where the light hits it.|See my finger? Exactly there.|Over there, please. That's what I'm paying for.|There. Free of charge, of course.");
            h.En_(Talk.Door, "I've got the door. That's worth a discount, no?|Come through, I'm holding it.|See? I'm practically working for you.|Plenty of space. No excuses now.|Go ahead, door's all yours.|I'll hold this. You hold that. Tight.");
            h.En_(Talk.Near, "Careful, that wall costs money.|Closer than that and I start counting.|Ah-ah-ah. Watch it.|You scrape it, you paint it.|I'm watching that corner. Are you?|Easy! Paint isn't free!");
            h.En_(Talk.Wall, "I'm adding that to the list.|That's coming off the bill.|Did you hear that? I heard a discount.|One wall mark. Noted.|A painter costs a fortune these days!|Lovely. And who pays for that?");
            h.En_(Talk.Scratch, "Hold on, that scratch wasn't there before.|First warning. I'm keeping count.|A scratch. We'll talk about that later.|Hmm. So is it 'vintage' now?|Small scratch, small discount. Be careful.|I'm taking a photo of that.");
            h.En_(Talk.Dear, "The {item}? Do you know what I paid for that?|We're still paying for the {item}!|That just lost half its value!|I bargained three weeks for that {item}!|Oh, this one's going to cost you.|Eleven instalments left on that, eleven!");
            h.En_(Talk.Again, "That's number two. The price is dropping.|Again? You're making my case for me.|Two scratches. Do you do two-for-one?|I remember the last one, you know.|Keep going and I'll be moving for free.|Second time today. I wrote it down.");
            h.En_(Talk.FedUp, "That's it! I'm done being nice!|How many is that? You should be paying me!|Enough! This is robbery with extra steps!|I could have broken it myself for free!|No more jokes. I'm really angry now.|Do you want a review? Oh, you'll get a review!");
            h.En_(Talk.Fall, "Hey! Are you okay?|Forget the bill for a second, are you hurt?|Oh! Are your feet all right?|Whoa, you okay there?|Are you hurt? Tell me honestly.|That sounded bad. Are you all right?");
            h.En_(Talk.Item, "Good. Now, what about my {item}?|Right. Let's see the damage.|You're fine. Is my wallet fine?|Lucky. For both of us.|Not broken. You just saved yourself some money.|Let me look at it. Closely.");
            h.En_(Talk.Wreck, "Is this a joke? It's in pieces!|I couldn't even sell that for parts!|That's a total loss. Total!|You owe me a {item}!|Well, that's your payment gone.|One star. One!");
            h.En_(Talk.Adjust, "Nearly. A little to the {side}.|I'm paying for perfect. A bit {side}, please.|Nudge it {side}, would you?|{side} a touch. There's no fee for that, right?|Good, but it wants to go {side}.|Slightly {side}. I have an eye for these things.");
            h.En_(Talk.Done, "Now that's worth the money!|Oh, it looks expensive there. I love it!|Perfect. I take back half of what I said.|Look at that! Money well spent.|Great, I'm sending my husband a photo!|It fits! I knew I measured right.");
            h.En_(Talk.Serve, "Here, {treat}. On the house. Literally.|{treat}? This one's free, I promise.|Have {treat}. Don't say I never give anything.|Take {treat}, you've earned it.|I got you {treat}. Remember this when we talk price.|Go on, {treat}. No strings attached. Almost.");
            h.En_(Talk.Praise, "No scratches? You're ruining my bargaining!|I have nothing to complain about. Annoying!|Honestly, you're better than the other two quotes.|Clean work. I might even pay you.|Fine, I admit it. You're good.|Five stars so far. Don't spoil it.");
            h.En_(Talk.Rest, "You're holding your back. Sit, it's free.|Take a break. You're no use to me broken.|Rest a minute. Off the clock, right?|Easy, a doctor costs more than a break.|Put it down for a moment. I won't charge you.|You all right? Breathe a little.");
            h.En_(Talk.Idle, "I got that lamp for half price, you know.|Should we hang a picture there?|The other company wanted double. Double!|I love that new-home smell. It was expensive.|Do you do evenings? Is that cheaper?|Everything's negotiable. Except my sofa.");
            h.En_(Talk.Bye, "And that's the last one! Now, about the price...|Beautiful work. Let's talk numbers.|All in! I'll recommend you. For a commission.|Done! That went better than I budgeted.|Thank you! You were worth it. Don't quote me.|Finished! Come, let's settle up.");
            h.En_(Talk.Haggle, "Let's go through my list: {list}. So, my price.|I counted {list}. You don't expect full pay, do you?|{list}. Discount now, or a review later?|Item by item: {list}. This is generous, believe me.|After {list}? This is my number.|I remember everything. {list}. Shall we say this?");
            h.En_(Talk.Fair, "I looked for something to complain about. Nothing. Here, take it all.|You beat me. Full price. Don't tell anyone.|Not one scratch. I hate it. Here's everything.|First time in my life I'm paying full price!|Fair is fair. The whole amount.|I had a speech ready and you ruined it. Full pay.");
        }

        // Duygusal: eşyaların hatırası vardır, kırılınca üzülür, kızması uzun sürer.
        static void Ayla(Hostess h)
        {
            h.En_(Talk.Greet, "Welcome. Come in, you must be tired from the road.|Hello, dear. Please, come in, the door's open.|Good morning. Forgive the mess, it's an emotional day.|Oh, you're here. I've been saying goodbye to the old place.|Welcome. Everything in that truck is a memory, you know.|Come in, come in. Mind the step.");
            h.En_(Talk.Lead, "Come with me, the {item} goes in the {room}.|This way, dear. To the {room}.|Let me walk ahead. It's the {room}.|I know just the place for the {item}. The {room}.|Follow me, slowly. The {room} is over here.|The {room}, please. I'll show you.");
            h.En_(Talk.Where, "Just there, where it can see the window.|Right there, please. Gently.|In that spot. It stood like that in the old house.|There, do you see? By the wall.|Here is good. Bend your knees, now.|Over there, dear. Take your time.");
            h.En_(Talk.Door, "I've got the door, don't rush.|Come through, dear, I'm out of your way.|Slowly now, there's room.|I'm holding it. Take all the time you need.|There we go, come on in.|Mind your fingers on the frame.");
            h.En_(Talk.Near, "Oh, the wall, the wall...|Careful, that was my grandmother's!|A little away from the wall, please.|I can hardly look...|Gently, gently, it's very close.|Oh dear, mind the corner.");
            h.En_(Talk.Wall, "Oh! Well, walls can be painted.|That's all right. Just don't hurt yourself.|A little mark. The house has to get to know us.|Oh dear, that sounded sore.|Look left and right a little, will you?|Never mind the wall. Mind your hands.");
            h.En_(Talk.Scratch, "Oh, is that a scratch? Please be careful.|A little scratch. Well, these things happen.|Ah, the edge is scuffed. Poor thing.|Let's turn that side to the wall, shall we?|It's only a small mark. But gently, please.|Oh. That's new. Never mind.");
            h.En_(Talk.Dear, "Oh no. That was my grandmother's.|My father made room for that {item} in every house we had.|I had it for twenty years without a mark...|Oh, my {item}. Give me a moment, please.|You couldn't have known what it means to me.|That one hurts. I'm sorry, it really does.");
            h.En_(Talk.Again, "Another one? Oh, please, be gentle.|That's the second. My heart can't take it.|Again... I did ask you to be careful.|First that one, and now this one.|Please. These are all I have from home.|Two of them now. Let's slow down, shall we?");
            h.En_(Talk.FedUp, "Please stop. I can't watch any more of this.|That's enough! These are my memories!|I've been patient, but this is too much.|I never shout, but you're making it very hard!|How many more? Tell me, how many?|No. No more excuses. I'm really upset now.");
            h.En_(Talk.Fall, "Oh! Are you all right?|Goodness! Are you hurt?|Your feet! Are you all right, dear?|Oh my, come here. Are you okay?|Never mind the thing. Are you hurt?|Heavens! Did it hit you?");
            h.En_(Talk.Item, "And the {item}... let me see it.|Oh, thank goodness. It's still whole.|It's a tough old thing. Like me.|My hands are shaking. It's all right, I think.|It has survived worse. I think.|Let me just look at it for a moment.");
            h.En_(Talk.Wreck, "Oh no... there's no fixing that.|Twenty years, and gone in a minute.|I don't know what to say. It's gone.|That was the last thing I had from her.|Leave it. Just leave it there, please.|Oh, my poor {item}.");
            h.En_(Talk.Adjust, "Lovely. Perhaps a little to the {side}?|A touch {side}, like it was before.|Could it go slightly {side}, please?|Almost. Just a breath to the {side}.|If it's no trouble, a bit {side}.|It used to stand a little more to the {side}.");
            h.En_(Talk.Done, "Oh, it looks just like home.|There. Now it feels like my house.|It's beautiful. Thank you, truly.|My mother would have loved it there.|Yes. That's its place.|Oh, I'm getting teary. It's perfect.");
            h.En_(Talk.Serve, "Here, dear, {treat}. You've earned it.|Please, have {treat}.|I kept {treat} for you.|Sit a moment. {treat}, for you.|You must be thirsty. Here, {treat}.|Take {treat}. My mother never let a worker leave without it.");
            h.En_(Talk.Praise, "You carry things as if they were your own.|I was so worried, and you've been so careful.|Not a mark on anything. Bless you.|I can finally relax my shoulders.|You have gentle hands.|I stopped holding my breath an hour ago.");
            h.En_(Talk.Rest, "Your back... please, sit for a while.|Backs are no joke. Rest, dear.|There's no hurry at all. Breathe.|Put it down a moment. It can wait.|You matter more than the furniture.|Sit down. You've gone quite pale.");
            h.En_(Talk.Idle, "I'll put my flowers out on the balcony.|It's an old building, but it has a good heart.|The light is different here. Softer.|My children took their first steps in the old one.|I wonder who lived here before us.|Moving is a strange kind of day, isn't it?");
            h.En_(Talk.Bye, "That's everything. Thank you for being so kind.|All my memories, safe and sound. Thank you.|You've made a hard day easier. Thank you.|It's a home again. Bless you.|Goodbye, dear. Drink something before you go.|I won't forget this. Thank you.");
            h.En_(Talk.Haggle, "I'm sorry to say it, but there were {list}. A small discount, perhaps?|I don't like this part. {list}... would this be fair?|You worked hard, but {list}. Shall we agree on this?|It isn't about the money. But {list}.|I kept thinking about {list}. Could you accept this?|Please don't be cross. With {list}, I can offer this.");
            h.En_(Talk.Fair, "You looked after my whole life today. The full amount, gladly.|Nothing broken, nothing scratched. Take it all, dear.|I wouldn't dream of bargaining. Here you are.|Every bit of it, and my thanks on top.|You earned it, and more.|My grandmother would say: pay good people well. Here.");
        }

        // Titiz: listesi vardır, milim ölçer, hiçbir şeyi kaçırmaz.
        static void Nermin(Hostess h)
        {
            h.En_(Talk.Greet, "Good morning. You're on time, good. Shoes wiped?|Welcome. I have the list here. We can begin.|Hello. Corners, door frames, floors. I check everything.|Good morning. Everything is labelled. Everything.|Welcome. The floor was polished today, just so you know.|You're here. Good. Let's do this properly.");
            h.En_(Talk.Lead, "The {item} goes in the {room}. Follow me, please.|{room}, as planned. This way.|After me. Keep to the middle of the corridor.|I'll show you the exact place in the {room}.|This way. {room}. Watch the door frame.|Item: {item}. Destination: {room}. Come.");
            h.En_(Talk.Where, "Exactly there. Parallel to the wall, please.|On the mark. Not next to it, on it.|There. Straight, please.|That position. I measured it this morning.|Here, flush with the wall. Don't touch the wall.|Between there and there. Precisely.");
            h.En_(Talk.Door, "I'm holding the door. Both edges, please.|Come through. Two fingers of space on each side.|Door is secured. Proceed.|Straight in. Don't turn until you pass the frame.|I've got it. Slowly and level.|Clear. Mind the hinge side.");
            h.En_(Talk.Near, "Stop. Look at your left corner. And the right.|You're too close to the wall.|Distance, please. Distance.|That's a finger's width. I need a hand's width.|Careful. I can see it from here.|Level it. You're drifting into the wall.");
            h.En_(Talk.Wall, "I saw that.|That is a mark. On a white wall.|Take the corner wider next time.|I'll need to repaint that section.|The wall was perfect. Was.|Noted. Please slow down.");
            h.En_(Talk.Scratch, "A scratch. My list says 'no scratches'.|One mark, two centimetres. Please be more careful.|I did say careful, didn't I?|This was flawless when it left the old flat.|I noticed. I always notice.|That will need polishing. First and last time, please.");
            h.En_(Talk.Dear, "Not the {item}. Anything but the {item}.|Do you have any idea how I looked after that {item}?|I dusted that every single day.|That finish cannot be repaired. Do you understand?|The {item} was the one thing I underlined on the list.|Unbelievable. It was immaculate.");
            h.En_(Talk.Again, "That's the second one. I'm writing it down.|Again. Do you see a pattern? I do.|Two. We agreed on zero.|I showed you the first one. And now this.|Please concentrate. That is two.|I'm running out of space on this list.");
            h.En_(Talk.FedUp, "Enough! I have a list, and it's all you!|That's it. Put your hands where I can see them!|No. No, no, no. This is not acceptable!|I have been very, very patient. That's over.|Is there one thing you haven't scratched?|I should have done this myself, with a ruler!");
            h.En_(Talk.Fall, "Are you all right? Don't move yet.|Are you injured? Check your feet.|Stop. Are you okay?|Oh! Are you hurt? Answer me.|Is everyone all right?|Are you okay? Let me see your hands.");
            h.En_(Talk.Item, "Good. Now, the {item}. Turn it to the light.|Let me check every corner.|Four corners, all intact. Remarkable.|No visible damage. Visible.|I'll inspect that again later.|It seems fine. Seems.");
            h.En_(Talk.Wreck, "This is unacceptable. A total loss.|I'm filing this under 'demolition'.|There is no polish for that.|I don't even know which column to put this in.|It was perfect at nine o'clock this morning!|Don't touch it. Don't touch anything.");
            h.En_(Talk.Adjust, "Two centimetres to the {side}, please.|It isn't centred. A little {side}.|{side}. A bit more. I'll tell you when.|Close. But close isn't straight. {side}, please.|My eye says {side}. My eye is never wrong.|Slightly to the {side}. Then it's symmetrical.");
            h.En_(Talk.Done, "Perfectly straight. I'm genuinely happy.|Yes. That is exactly right.|Look at that alignment. Beautiful.|Ticked off, with a star next to it.|Centred, level, clean. Wonderful.|I wouldn't change a millimetre.");
            h.En_(Talk.Serve, "Please, {treat}. Over the napkin.|Here is {treat}. You've earned a break.|{treat}, for precise work.|I prepared {treat}. Clean glass, clean plate.|Take {treat}. Coaster's over there.|A small thank-you: {treat}.");
            h.En_(Talk.Praise, "Not one mark. I checked twice.|You work the way I would. That's a compliment.|My list has nothing on it. Nothing!|Very clean. I'm almost relaxed.|I've stopped following you with a cloth.|Professional. At last, someone professional.");
            h.En_(Talk.Rest, "Take a break. I don't want an accident here.|Your posture is wrong. Sit down for a moment.|Five minutes' rest. It's in the plan.|Straighten your back. Slowly. Now rest.|You're tired, and tired people scratch things.|Stop there. Breathe. Then continue.");
            h.En_(Talk.Idle, "The electrician is coming at three.|That picture is crooked. No, it's the wall.|I labelled the boxes by room, colour and weight.|Is that dust? Already?|I checked the fuse box. All good.|I'll wipe that handle in a minute.");
            h.En_(Talk.Bye, "That is the last item. Excellent work.|List complete. Thank you, sincerely.|Everything in place. I'll sleep well tonight.|Finished, and I have no notes. That never happens.|You did your job well. Thank you.|All ticked. It was a pleasure.");
            h.En_(Talk.Haggle, "My report is ready: {list}. This is my revised offer.|For the record: {list}. I adjusted the fee.|I have it in writing: {list}. So, this amount.|{list}. I calculated the deduction. It's exact.|I don't haggle, I calculate. {list} equals this.|Please check my list: {list}. This is fair.");
            h.En_(Talk.Fair, "Zero defects. The full fee, exactly as agreed.|I checked every corner. Nothing to deduct.|My list is empty. Here is the full amount.|Agreed price, agreed quality. Thank you.|I tried to find a fault. I failed. Full pay.|Correct to the last lira. You deserve it.");
        }

        // Sıcakkanlı: herkes evladıdır, kızsa da beş dakikada yumuşar.
        static void Muzeyyen(Hostess h)
        {
            h.En_(Talk.Greet, "Welcome, my dear, don't stand at the door!|Come in, come in! Look at you, strong as a lion!|There's my helper! Have you eaten?|Welcome, sweetheart. The kettle is on.|Oh, bless you for coming. Come in out of the cold.|Hello, my dear! Come, let me look at you.");
            h.En_(Talk.Lead, "Come, my dear, the {item} goes in the {room}.|Follow your auntie. To the {room}!|This way, sweetheart, I'll show you the {room}.|Come along, the {room} is just here.|I'll go first, you come after me. The {room}, dear.|The {room}, my dear. Mind your head.");
            h.En_(Talk.Where, "Pop it down there, dear.|Right there, my dear. My late husband liked it there too.|See, sweetheart? That spot.|There, there. Gently, mind your back.|Just here, dear, next to the wall.|Over there, bless you.");
            h.En_(Talk.Door, "I've got the door, sweetheart, come on.|Look at the size of that! Come, come, I'm out of the way.|Slowly, my dear, the door isn't going anywhere.|Come through, my lion!|I'm holding it, dear. Breathe.|There's room for you and an elephant. Come on!");
            h.En_(Talk.Near, "Careful, dear, the wall!|Oh, oh, oh, mind the side!|A little this way, sweetheart.|You'll kiss the wall, dear!|Slowly, my dear, slowly!|Oh, I can't look!");
            h.En_(Talk.Wall, "Walls can be painted, dear. Look after yourself.|Slowly, sweetheart, you'll knock the house down!|Never mind, I'll hang a picture over it.|Bang! Good morning, neighbours!|Oh dear. Did you hurt your hand?|That wall had it coming.");
            h.En_(Talk.Scratch, "Oh dear, a scratch. Well, I have wrinkles too.|Did a cat do that? Careful, sweetheart.|Never mind, I'll rub a walnut on it.|It's only a thing, dear. But go gently.|A little scratch. It has character now.|Oh, my dear. Slowly, all right?");
            h.En_(Talk.Dear, "Oh no, dear. That {item} was my mother's.|My late husband carried that {item} home on his back.|Forty years, sweetheart. Forty years without a scratch.|Oh, that one breaks my heart a little.|I gave birth to two children, and I looked after that {item} just as well!|My grandchildren were going to have that, dear.");
            h.En_(Talk.Again, "Again, my dear? Where is your head today?|That's two, sweetheart. Are you hungry? Is that it?|Another one! Slow down, for my sake.|My dear, I love you, but that's two now.|First that, now this. Oh, sweetheart.|I'm starting to get cross, dear. Just a little.");
            h.En_(Talk.FedUp, "Enough! Even an auntie has limits!|Now I'm angry! And I'm never angry!|My dear, are you carrying it or fighting it?|No pastry for you! I mean it!|Put it down and look at me. This has to stop!|I raised three boys, and they broke less than you!");
            h.En_(Talk.Fall, "Oh, sweetheart! Are you all right?|My dear! Are you hurt?|Your poor feet! Are you okay?|Goodness me! Come here, are you hurt?|Forget the furniture, are you all right?|Oh! My heart! Are you okay, dear?");
            h.En_(Talk.Item, "Good, good. And the {item}? Let me see.|It's fine. They made things properly back then.|Well, it bounced. That's something.|No harm done. Now let me sit down.|It has fallen before, dear. So have I.|Let me stroke it a little. There.");
            h.En_(Talk.Wreck, "My dear, you didn't carry it, you beat it up!|Oh no. My mother's keepsake...|Well. That's firewood now.|Oh, sweetheart. What have you done?|I'll need a moment. And a tissue.|God give me patience. Look at it!");
            h.En_(Talk.Adjust, "Lovely! A little to the {side}, dear.|Just a bit {side}, sweetheart.|Push it {side} for your auntie, will you?|A tiny bit {side}. My eyes aren't what they were.|{side}, dear, {side}. That's it, a bit more.|Almost, my dear. A little {side}.");
            h.En_(Talk.Done, "Oh, how beautiful! Come here, you!|Bless your hands, my dear!|You carried it like a feather!|Look at that! My lion!|Oh, it's perfect. Come, let me hug you.|Wonderful, sweetheart, wonderful!");
            h.En_(Talk.Serve, "Eat, eat! {treat}, for you.|Here, sweetheart, {treat}. You're too thin.|Nobody works hungry in my house. {treat}!|Take {treat}, dear. And don't say no.|I have {treat} for my helper.|Come, come, {treat}. Doctor's orders. I'm the doctor.");
            h.En_(Talk.Praise, "Not a scratch! Your mother raised you well.|I want to adopt you, I really do.|You're so careful, dear. God bless you.|I'm not even worried any more!|If only my sons worked like you.|Look how nicely it's going!");
            h.En_(Talk.Rest, "Sit down, dear. There's soup on the stove.|Your back! Come, sit, sit.|Rest, sweetheart, the furniture isn't going anywhere.|You're all red. Drink something.|My husband ruined his back like that. Rest!|Enough for a minute, dear. Breathe.");
            h.En_(Talk.Idle, "The pastry is in the oven. Can you smell it?|My husband was a mover too, in his day.|Are you married, dear? No? Interesting.|I must ask the neighbours in for tea.|These slippers have seen four houses, you know.|You're wearing a warm vest, aren't you?");
            h.En_(Talk.Bye, "Bless you, my dear. Take some pastry with you!|All done! Come and visit your auntie.|You're family now. Don't you forget it.|Thank you, sweetheart. May your back never ache.|Finished already? But I just made tea!|God bless those hands. Thank you, dear.");
            h.En_(Talk.Haggle, "My dear, {list}. My pension only stretches to this.|I love you, sweetheart, but {list}. How about this, plus pastry?|Don't be upset, dear, but {list}. This much, all right?|{list}, my dear. Be fair to an old woman.|I saw it all, you know. {list}. Shall we say this?|Come, sit. {list}. So I can give you this.");
            h.En_(Talk.Fair, "Haggle with you? Shame on me! Take it all, dear.|Not a scratch, my lion. Every last lira is yours.|Full price, and pastry for the road!|You earned it with those good hands. All of it.|I won't take a lira off. Bless you.|Here, dear, all of it. Buy yourself something nice.");
        }
    }
}
