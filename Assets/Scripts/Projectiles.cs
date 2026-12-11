using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        class Zap { public Vector2 from,to; public float t=.15f; }
        readonly List<Zap> zaps=new();
        void FloatText(string s,float x,float y,float t,float vy=0)=>texts.Add(new Txt{s=s,x=x,y=y,t=t,vy=vy,c="#ffd166"});
        Card PCard(float x,float y,float a,float speed,float damage)
        {
            var b=new Card{x=x,y=y,vx=Mathf.Cos(a)*speed,vy=Mathf.Sin(a)*speed,d=damage,life=st.range/speed,ml=st.range/speed,
                p=st.pierce,b=st.bounce,h=st.homing,rot=a,red=rand<.5f,orb=true /* every player shot is light now (Relics.cs) */,sz=st.size,spectral=st.spectral!=0,bm=st.boom!=0,tr=st.trail!=0?.12f:0};
            pb.Add(b);return b;
        }
        void Dove(float x,float y,float a,float damage)
        {
            var b=PCard(x,y,a,st.shot*.6f,damage*1.5f);b.dove=true;b.h=2;b.p=b.b=0;b.bm=false;b.tr=0;b.sz=1;b.spectral=true;
        }
        void Fire(float a)
        {
            if(!ItemThrow())return; // 백만장자 (ItemCards.cs)
            float baseDamage = st.dmg;
            bool omen = hellItems.Contains("die13") && ++omenShots % 13 == 0;
            if (omen) { st.dmg *= 4; PickupFloat("XIII", "#ffd166"); }
            if (hellItems.Contains("chalice") && hp * 2 <= MaxHp) st.dmg *= 1.45f;
            try { FireVolley(a); } finally { st.dmg = baseDamage; }
        }
        void FireVolley(float a)
        {
            if(RelicFire(a)){volley++;return;} /* relic weapon styles (Relics.cs); "light" falls through to the orb volley */
            Sfx("throw");volley++;int k=1+st.spread+st.extra;
            void From(float x,float y)
            {
                for(int j=0;j<=(st.rear!=0?1:0);j++)
                    for(int i=0;i<k;i++){float an=a+j*Mathf.PI+(i-(k-1)/2f)*.17f;PCard(x+Mathf.Cos(an)*14,y+Mathf.Sin(an)*14,an,st.shot,missShot?0:st.dmg); /* 미신 curse */}
                if(st.dove!=0 && volley%Math.Max(1,5-st.dove)==0)Dove(x,y,a,st.dmg);
            }
            From(px,py);if(clone>0)From(px-Mathf.Sin(a)*34,py+Mathf.Cos(a)*34);
        }
        void OnHit(Ent e,Card b,float damage)
        {
            if(st.chain>0 && rand<st.chain)
            {
                Ent other=null;float nearest=160;
                foreach(var x in en){if(x==e||x.dead)continue;float dd=dist(x.x,x.y,e.x,e.y);if(dd<nearest){nearest=dd;other=x;}}
                if(other!=null){zaps.Add(new Zap{from=new Vector2(e.x,e.y),to=new Vector2(other.x,other.y)});HitE(other,damage*.6f,false);}
            }
            float a=Mathf.Atan2(b.vy,b.vx);
            if(st.split!=0 && !b.mini)for(int i=-1;i<=1;i++)
            {
                var m=PCard(e.x,e.y,a+i*.7f+rnd(-.15f,.15f),st.shot*.8f,damage*.4f);
                m.mini=true;m.sz=st.size*.55f;m.hit.Add(e);m.p=m.b=0;m.bm=false;m.tr=m.h=0;m.life=m.ml=.45f;
            }
            if(e.dead)return;
            if(st.knock!=0 && !e.boss)MvE(e,Mathf.Cos(a)*st.knock,Mathf.Sin(a)*st.knock,1);
            if(st.burn!=0){e.burn=3;e.bd=st.dmg*st.burn;}
            if(st.stunP!=0 && !e.boss && rand<st.stunP)e.stun=Mathf.Max(e.stun,1);
        }
        void Steer(Card b,float dt)
        {
            float cur=Mathf.Atan2(b.vy,b.vx),angle=cur,speed=dist(b.vx,b.vy,0,0);
            if(b.back)angle=Mathf.Atan2(py-b.y,px-b.x);
            else
            {
                bool assist=b.h==0;
                if(assist && (b.spark||b.dove||b.ml==0||b.life>=b.ml*.35f))return;
                float nearest=assist?110:b.dove?400:260,delta=0;
                foreach(var e in en)
                {
                    if(e.dead||b.hit.Contains(e)||(assist&&e.spawn>0))continue;
                    float d=dist(e.x,e.y,b.x,b.y)-(assist?e.r:0);
                    float df=wrap(Mathf.Atan2(e.y-b.y,e.x-b.x)-cur);
                    if(d<nearest && (!assist || Mathf.Abs(df)<.61f)){nearest=d;delta=df;}
                }
                float turn=(assist?2.5f:6*b.h)*dt;angle+=Mathf.Clamp(delta,-turn,turn);
            }
            b.vx=Mathf.Cos(angle)*speed;b.vy=Mathf.Sin(angle)*speed;
        }
        void ProjectileStep(float dt)
        {
            if(clone>0)clone-=dt; 
            zaps.RemoveAll(z=>(z.t-=dt)<=0);
            for(int i=pb.Count(b=>b.orbit&&b.life>0);i<st.orbit;i++)pb.Add(new Card{orb=true,orbit=true,oi=i,x=px,y=py,life=1e9f,p=1000000000,red=i%2==0,sz=.9f});
            foreach(var e in en.ToArray())if(e.burn>0&&!e.dead){e.burn-=dt;HitE(e,e.bd*dt,false);}
            foreach(var b in pb.ToArray())
            {
                if(b.life<=0)continue;
                if(b.orbit) /* fired shots are orb-looking too; only circling orbs take this path */
                {
                    if(b.oi>=st.orbit){b.life=0;continue;}
                    float angle=time*3+b.oi*Mathf.PI*2/st.orbit;b.x=px+Mathf.Cos(angle)*46;b.y=py+Mathf.Sin(angle)*46;b.rot=angle+Mathf.PI/2;b.d=st.dmg*.5f;
                    if((b.hcd-=dt)<=0){b.hit.Clear();b.hcd=.4f;}
                    foreach(var e in en.ToArray())if(!e.dead&&e.spawn<=0&&dist(e.x,e.y,b.x,b.y)<e.r+8&&b.hit.Add(e))HitE(e,b.d,true);
                    continue;
                }
                b.life-=dt;b.rot+=dt*18;
                if(b.bm&&!b.back&&b.life<b.ml*.5f){b.back=true;b.p=99;b.hit.Clear();b.life=b.ml;}
                Steer(b,dt);
                if(b.back&&dist(px,py,b.x,b.y)<16){b.life=0;continue;}
                float ox=b.x,oy=b.y;b.x+=b.vx*dt;b.y+=b.vy*dt;
                if(b.tr>0 && (b.tt-=dt)<=0){b.tt=b.tr;pb.Add(new Card{spark=true,x=b.x,y=b.y,d=b.d*.25f,life=.6f,p=99,sz=.6f});}
                if(!b.spark&&!b.back && (b.x<L||b.x>R||b.y<T||b.y>B||(!b.spectral&&HitObs(b.x,b.y,3))))
                {
                    if(b.b>0){
                        b.b--;bool hx=b.x<L||b.x>R||(!b.spectral&&HitObs(b.x,oy,3)),hy=b.y<T||b.y>B||(!b.spectral&&HitObs(ox,b.y,3));
                        if(hx)b.vx*=-1;if(hy)b.vy*=-1;b.x=ox;b.y=oy;
                    }else if(b.bm){b.back=true;b.p=99;b.hit.Clear();b.x=ox;b.y=oy;}
                    else{b.life=0;b.x=ox;b.y=oy;fx.Add(new Fx{x=b.x,y=b.y,t=.15f,c="#fff"});}
                }
                foreach(var e in en.ToArray())
                {
                    if(b.life<=0)break;
                    if(e.dead||e.spawn>0||b.hit.Contains(e)||dist(e.x,e.y,b.x,b.y)>=e.r+6*b.sz)continue;
                    float d=b.d;if(rand<st.crit){d*=2;FloatText("치명타",e.x,e.y-e.r,.5f);}
                    b.hit.Add(e);hitDir=Mathf.Atan2(b.vy,b.vx);HitE(e,d,!b.spark);hitDir=null;if(!b.spark&&!b.dove)OnHit(e,b,d);
                    if(b.p>0)b.p--;else{b.life=0;}
                }
            }
            foreach(var b in pb)if(b.life<0)ThrownCard3D.Expire(b);
            pb.RemoveAll(b=>b.life<=0);
        }
        void DrawProjectiles()
        {
            
            foreach(var b in pb){
                if(b.spark){cx.globalAlpha=Mathf.Min(1,b.life*2);cx.fillStyle="#ffb347";cx.beginPath();cx.arc(b.x,b.y,3+b.life*6,0,7);cx.fill();}
                else if(b.dove){cx.save();cx.translate(b.x,b.y);cx.rotate(Mathf.Atan2(b.vy,b.vx));float f=Mathf.Sin(time*25)*5;cx.fillStyle="#fff";cx.beginPath();cx.ellipse(0,0,8,4.5f,0,0,7);cx.fill();cx.beginPath();cx.moveTo(-2,0);cx.lineTo(-6,-6-f);cx.lineTo(3,-1);cx.moveTo(-2,0);cx.lineTo(-6,6+f);cx.lineTo(3,1);cx.fill();cx.fillStyle="#ffb347";cx.fillRect(7,-1,3,2);cx.restore();}
                else if(!b.orb)ThrownCard3D.Touch(b); /* 3D spinning card (ThrownCard3D.cs) */
                else DrawLightOrb(b); /* Relics.cs */
                cx.globalAlpha=1;
            }
            foreach(var z in zaps){cx.strokeStyle="#9be7ff";cx.lineWidth=2.5f;cx.beginPath();cx.moveTo(z.from.x,z.from.y);cx.lineTo((z.from.x+z.to.x)/2+rnd(-10,10),(z.from.y+z.to.y)/2+rnd(-10,10));cx.lineTo(z.to.x,z.to.y);cx.stroke();}
            foreach(var e in en)if(e.burn>0){cx.fillStyle="#ff7a1a";cx.beginPath();cx.arc(e.x+rnd(-e.r*.5f,e.r*.5f),e.y-e.r*.6f+rnd(-3,3),3,0,7);cx.fill();}
            if(clone>0){cx.globalAlpha=.45f;cx.fillStyle="#b57cff";cx.beginPath();cx.arc(px-Mathf.Sin(aim)*34,py+Mathf.Cos(aim)*34,10,0,7);cx.fill();cx.globalAlpha=1;}
        }
    }
}
