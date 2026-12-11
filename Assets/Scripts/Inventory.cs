using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        List<Holding> cards = new(), deck = new(), fullDeck = new();
        // item pedestals removed (user 2026-12-10): items are item cards (ItemCards.cs, SlotMachine.cs)
        Equipment active;
        int charge, hand, volley;
        float clone, storm;
        object lastGroup;
        int lastTier;
        string modal, result;
        Item selected;
        static readonly string[] editions = {"holo","rain","gold","glass","ruby","sapph"};
        static readonly string[] editionNames = {"홀로그램","무지개","금박","유리","빨간","파란"};
        static readonly string[] tierNames = {"일반","희귀","영웅","전설"};
        static readonly string[] tierColors = {"#d9d9d9","#4da3ff","#b36bff","#ffc93c"};
        static readonly string[] tierDark = {"#5a5a5a","#1d4f8a","#4d2280","#8a5a00"};
        static readonly float[] prices = {.8f,1.1f,1.5f,2.1f};
        static readonly int[,] odds = {{70,25,5,0},{60,28,10,2},{48,32,15,5},{38,34,20,8},{30,34,24,12}};
        static string Rank(Holding c) => c.rank switch { -1=>"뻥",0=>"JK",11=>"J",12=>"Q",13=>"K",14=>"A",_=>c.rank.ToString() };
        static string CardName(Holding c)
        {
            if(c.suit=="X"){var ic=ITEMS.FirstOrDefault(i=>i.id==c.edition);return "저주 카드: "+(ic!=null?ic.name:c.edition);}
            string s=c.suit switch {"J"=>"조커","B"=>"뻥카드","S"=>"스페이드","H"=>"하트","D"=>"다이아",_=>"클로버"};
            if(c.suit!="J" && c.suit!="B") s+=" "+(c.rank switch {11=>"잭",12=>"퀸",13=>"킹",14=>"에이스",_=>Rank(c)});
            if(c.edition!="") s+=" ("+editionNames[Array.IndexOf(editions,c.edition)]+")";
            return s;
        }
        void ResetInventory()
        {
            cards.Clear(); icards.Clear(); rerolls=0; fullDeck.Clear();
            foreach(char s in "SHDC") for(int r=2;r<=14;r++) fullDeck.Add(new Holding(s.ToString(),r));
            fullDeck.Add(new Holding("J",0)); fullDeck.Add(new Holding("J",0));
            deck=shuffle(fullDeck.Select(c=>new Holding(c.suit,c.rank)).ToList());
            active=catalog.First(i=>i.icon=="cups"); charge=2;
            modal=null; lastGroup=null; tr=null; clone=storm=0; volley=0; ResetFx();
        }
        static int Edition(List<Holding> cs,string e) { int n=cs.Count(c=>c.edition==e); return n>=2?n:0; }
        static int HandOf(List<Holding> cs)
        {
            cs=cs.Where(c=>c.suit!="X").ToList(); // curse cards hold a slot but never count toward the hand
            bool rainbow=Edition(cs,"rain")>0;
            var ranks=cs.Where(c=>c.suit!="J").Select(c=>c.rank).ToList();
            var suits=cs.Where(c=>c.suit!="J" && !(rainbow && c.edition=="rain")).Select(c=>c.suit).Distinct().ToList();
            bool flush=cs.Count==5 && suits.Count<=1 && !suits.Contains("B");
            int Evaluate(int jokers)
            {
                if(jokers>0) { int best=0; for(int r=2;r<=14;r++){ranks.Add(r);best=Math.Max(best,Evaluate(jokers-1));ranks.RemoveAt(ranks.Count-1);} return best; }
                var counts=ranks.GroupBy(r=>r).Select(g=>g.Count()).OrderByDescending(n=>n).ToArray();
                int first=counts.ElementAtOrDefault(0), second=counts.ElementAtOrDefault(1);
                var rs=ranks.OrderBy(r=>r).ToArray();
                bool consecutive=cs.Count==5 && first==1 && rs[4]-rs[0]==4;
                bool straight=consecutive || rs.SequenceEqual(new[]{2,3,4,5,14});
                if(first>=5)return 10;
                if(straight && flush)return consecutive && rs[4]==14?9:8;
                if(first==4)return 7;
                if(first==3 && second==2)return 6;
                if(flush)return 5;
                if(straight)return 4;
                if(first==3)return 3;
                if(first==2 && second==2)return 2;
                return first==2?1:0;
            }
            return Evaluate(cs.Count-ranks.Count);
        }
        float Attack(List<Holding> cs,int rank)
        {
            bool glass=Edition(cs,"glass")>0;
            int sum=cs.Sum(c=>c.value*(glass && c.edition=="glass"?2:1));
            return (ATK_BASE+ItemFlat()+sum+3*Edition(cs,"ruby"))*multipliers[rank]*st.dmgMul*(1+.2f*Edition(cs,"holo"));
        }
        // Pack recommendation score (user 2026-12-10): attack, plus credit for editions that Attack() alone ignores.
        // A lone edition card counts half toward its 2-card set; gold / sapphire / rainbow pay in chips, rate or flushes, not attack.
        float PickScore(List<Holding> cs)
        {
            float a = PackAtk(cs), k = 0;
            foreach (var e in editions)
            {
                int n = cs.Count(c => c.edition == e); if (n == 0) continue;
                float w = e switch { "holo" => .2f, "ruby" => .06f, "glass" => .08f, "gold" => .12f, "sapph" => .1f, _ => .08f };
                k += n >= 2 ? (e is "holo" or "ruby" or "glass" ? 0 : w * n) : w * .5f; // sets of holo/ruby/glass are already in PackAtk
            }
            return a * (1 + k);
        }
        // indexes of the best pack picks by PickScore; two when they tie (within 1%)
        List<int> PickRecs(List<Holding> pack)
        {
            bool free = cards.Count < 5;
            var sc = pack.Select(c => { if (free) return PickScore(cards.Append(c).ToList()); float b = float.MinValue; for (int i = 0; i < cards.Count; i++) { var t = cards.ToList(); t[i] = c; b = Mathf.Max(b, PickScore(t)); } return b; }).ToList();
            bool allB = pack.All(c => c.suit == "B"); var ok = Enumerable.Range(0, pack.Count).Where(i => allB || pack[i].suit != "B").OrderByDescending(i => sc[i]).ToList();
            if (ok.Count == 0) return new();
            return ok.Where(i => sc[i] >= sc[ok[0]] * .99f).Take(2).ToList();
        }
        void Calc()
        {
            st=new Stats(); ApplyItems(st); ApplyTarot(st);
            st.chipM*=1+.25f*Edition(cards,"gold"); st.rate*=1+.1f*Edition(cards,"sapph");
            hand=HandOf(cards); st.dmg=Attack(cards,hand)*RelicLvMul;
            if(map!=null) map.rev=Math.Max(map.rev,st.reveal);
        }
        void GlassCheck()
        {
            if(Edition(cards,"glass")==0)return;
            foreach(var c in cards.Where(c=>c.edition=="glass").ToArray()) if(rand<.15f)
            {
                cards.Remove(c); Toast("유리 카드가 깨졌다: "+CardName(c)); Calc();
                for(int i=0;i<10;i++) fx.Add(new Fx{x=px,y=py,vx=rnd(-160,160),vy=rnd(-160,160),t=.5f,c="#bfe8ff"});
            }
        }
        static Item NewItem(string k,float x,float y,int price=0,int v=1)=>new Item{k=k,x=x,y=y,price=price,v=v};
        void InitRoom(Room r)
        {
            r.init=true;
            switch(r.type){
                case "chest":r.items.Add(VaultChest());break; /* Chest.cs: big chest, already closed */
                case "treasure":r.items.Add(new Item{k="pack",pt="item",x=CXM,y=CYM});break;
                case "start":break; /* user 2026-12-11: sacrifice slot removed */ /* user: debt is settled once at the ending, no cashier mid-run */
                case "gamble":r.items.Add(new Item{k="rift",x=CXM,y=CYM-20});break; /* ex-roulette room: heavenly rift (Rift.cs) */
                case "dice":r.items.Add(new Item{k="dicet",x=CXM,y=CYM-20,left=3});break;
                case "shop":r.items.Add(new Item{k="pack",pt="relic",x=CXM-190,y=CYM+40,price=25});r.items.Add(new Item{k="pack",pt="basic",x=CXM+190,y=CYM+40,price=12});break; /* new setting: the heavenly broker sells a relic and a tarot pack */ // user: shops are slot rooms now
            }
        }
        void DropGroup(Item it)
        {
            if(it.group==null)return;
            foreach(var other in items.Where(o=>o!=it && o.group==it.group).ToArray()){items.Remove(other);if(other.card!=null)deck.Add(other.card);}
        }
        void DropCard(Holding c)
        {
            float a=rnd(0,6.28f);items.Add(new Item{k="card",card=c,x=Mathf.Clamp(px+Mathf.Cos(a)*44,L+24,R-24),y=Mathf.Clamp(py+Mathf.Sin(a)*44,T+24,B-24),block=true});Toast(CardName(c)+"을(를) 바닥에 두었다");
        }
        void TakeCard(Item it,int slot=-1)
        {
            if(slot<0)cards.Add(it.card);else{DiscardFx.PlaySlot(cards[slot],slot);if(cards[slot].suit!="X")DropCard(cards[slot]);cards[slot]=it.card;} /* a discarded curse just vanishes; Calc below lifts its effect */
            items.Remove(it);DropGroup(it);Calc();
        }
        int Cost(Item it)=>Mathf.CeilToInt(it.price*st.shop);
        bool Pay(Item it)
        {
            int cost=Cost(it);if(chips<cost){it.block=true;Toast("피가 부족하다 · "+cost+" 필요");return false;}
            chips-=cost;it.price=0;return true;
        }
        string Verb(Item it)=>it.price>0?"구매 "+Cost(it)+"피":it.k switch {"pack"=>it.pt=="relic"?"성물 줍기":"타로 카드팩 열기","cashier"=>debt>0?"빚 갚기 (남은 "+debt+"피)":"빚 청산 완료","stairs"=>"다음 층으로","wheel"=>"룰렛 돌리기","dicet"=>"주사위 굴리기","twheel"=>"휠 돌리기 (무료)","pachi"=>"구슬 쏘기 (1피 · 남은 "+it.left+"회)","rift"=>"성물 강화 (E 꾹)",_=>"줍기"};
        void Touch(Item it)
        {
            Sfx(it.k switch {"chip"=>"coin","key"=>"key","act" or "card" or "item" or "heart" or "soul"=>"chime","stairs"=>"stairs",_=>"click"});
            switch(it.k){
                case "chip":chips+=ChipFee(it.v);items.Remove(it);if(Has("bank"))Calc();break; // bankroll scales with chips
                case "key":if(Pay(it)){keys++;items.Remove(it);PickupFloat("열쇠 +1","#e8c15a");}break;
                case "hell":TakeHell(it);break; /* Relics.cs hell item */
                case "heart":case "soul":
                    if((it.k=="heart"?hp:soul)>=(it.k=="heart"?MaxHp:6)){it.block=true;break;}if(!Pay(it))break;
                    if(it.k=="heart")hp=Math.Min(MaxHp,hp+it.v);else soul=Math.Min(6,soul+it.v);items.Remove(it);break;
                case "stairs":if(!TransitionFx.Busy)TransitionFx.Play(floorN>=5?TransitionFx.Kind.Suits:TransitionFx.Kind.Chip,NextFloor);break; /* floor 5 stairs lead to the ending or the hidden stage */
                case "card":if(cards.Count<5){if(Pay(it))TakeCard(it);}else BeginDiscardPick(it);break;
                case "chest":ChestOpen(it);break; /* Chest.cs */
                case "pack":if(Pay(it)){items.Remove(it);if(it.pt=="relic"){if(it.rel!=null)SwapRelic(it.rel,it.x,it.y);else OpenRelicPick();}else OpenTarotPick();}break; /* relic orb (boss / shop / a dropped one) or tarot pack */
                
                case "cashier":PayDebt(it);break;
                case "dicet":OpenTable(it);break;
                case "twheel":items.Remove(it);it.ob.spin=true;it.ob.speed=rnd(27,33);Sfx("spin");break;
                case "pachi":if(it.anim>=0)break;if(chips<1){Toast("피가 부족하다");break;}chips--;float x=rand;it.reward=x<.45f?0:x<.72f?1:x<.9f?2:5;it.anim=0;break;
            }
        }
        void UseActive()
        {
            if(charge<active.charge)return;
            switch(active.icon){
                case "cups":eb.Clear();foreach(var e in en)e.stun=2;flash=.3f;break;
                case "chips":int s=chips/2;chips-=s;int d=Mathf.FloorToInt(st.dmg*3+s*3+.5f);foreach(var e in en.ToArray())HitE(e,d,false);flash=.3f;Toast("올인! 피해 "+d);break;
                case "crystal":map.rev=2;Toast("지도가 드러났다");break;
                case "storm":storm=4;break;
                case "box":float bx=px,by=py;for(int step=10;step<=170;step+=10){float x=px+Mathf.Cos(aim)*step,y=py+Mathf.Sin(aim)*step;if(x<L+pr||x>R-pr||y<T+pr||y>B-pr||HitObs(x,y,pr))break;bx=x;by=y;}for(int i=0;i<10;i++)fx.Add(new Fx{x=px,y=py,vx=rnd(-90,90),vy=rnd(-90,90),t=.4f,c="#b57cff"});px=bx;py=by;inv=Mathf.Max(inv,.6f);break;
                case "lock":inv=1.5f;Toast("탈출 마술!");break;
                case "clone":clone=6;Toast("분신술!");break;
                case "dove":for(int i=0;i<8;i++)Dove(px,py,i*Mathf.PI/4,st.dmg);break;
            }
            charge=0;
        }
    }
}
