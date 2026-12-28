using UnityEngine;
using UnityEngine.UI;
using Overload.Core;
using static Overload.Presentation.ProceduralSprites;
using static UnityEngine.Mathf;

namespace Overload.Presentation
{
    public sealed class VfxPool
    {
        struct Particle
        {
            public SpriteRenderer Renderer;
            public Vec2 Pos, Speed;
            public float Width, Height, Angle, Age, Life, Scale;
            public Color Color;
        }
        struct Number
        {
            public Text Label;
            public Vec2 Pos;
            public Color Color;
            public float Left,Drift;
        }

        public int PilotIndex;
        readonly ProceduralSprites art;
        readonly GameDatabase data;
        readonly Particle[] fx=new Particle[720];
        readonly Number[] numbers=new Number[96];
        readonly Color[] sets=new Color[4], types=new Color[11];
        readonly Color cyan=Hex("#64EFFF"), gold=Hex("#FFD25C"), red=Hex("#FF5373");
        SeededRng rng=new SeededRng(628);
        int cursor, count;

        public VfxPool(ProceduralSprites art,UiFactory ui,GameDatabase db)
        {
            this.art=art;
            data=db;
            for(int i=0;i<4;i++) sets[i]=Hex(db.Sets[i].color);
            for(int i=0;i<types.Length;i++) types[i]=Hex(db.Enemies[i].color);
            for(int i=0;i<fx.Length;i++) fx[i].Renderer=art.New(art.Solid,24);
            for(int i=0;i<numbers.Length;i++)
            {
                var label=ui.Label("",0,0,212,52,19,Color.white);
                label.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-2);
                numbers[i].Label=label;
                label.enabled=false;
            }
        }

        void Add(Sprite sprite, Vec2 pos, Color tint, float width, float height, float life,
            float angle=0, Vec2 speed=default, float scale=0,int layer=24)
        {
            ref var p=ref fx[cursor];
            cursor=(cursor+1)%fx.Length;
            if(p.Renderer.sortingOrder!=layer) p.Renderer.sortingOrder=layer;
            p.Renderer.sprite=sprite;
            p.Pos=pos;
            p.Width=width;
            p.Height=height;
            p.Angle=angle;
            p.Color=tint;
            p.Life=life;
            p.Age=0;
            p.Speed=speed;
            p.Scale=scale;
        }

        void Sparks(Vec2 pos, Color tint, int amount)
        {
            for(int i=0;i<amount;i++)
            {
                float a=rng.Value()*2*PI;
                Add(art.Solid,pos,tint,4+rng.Value()*11,2,.16f+.21f*rng.Value(),a*Rad2Deg,
                    Vec2.AtAngle(a)*(75+250*rng.Value()));
            }
        }

        void Float(Vec2 point, string value, Color color, int size=20,bool emphatic=false)
        {
            ref var n=ref numbers[count];
            count=(count+1)%numbers.Length;
            n.Pos=new Vec2(Clamp(point.x+26,90,1190),Clamp(point.y+40,85,590));
            n.Drift=emphatic?(count%2==0?68:-68):(count%3-1)*32;
            n.Pos.x+=n.Drift*.4f;
            n.Pos.y+=count%3*9;
            n.Label.enabled=true;
            n.Label.text=value;
            n.Label.fontSize=size;
            n.Color=color;
            n.Left=.63f;
        }

        void Arc(Vec2 from, Vec2 to, Color color)
        {
            Vec2 delta=to-from, a=from;
            Vec2 normal=new Vec2(-delta.y,delta.x).Unit;
            int steps=Clamp(CeilToInt(delta.Length/21),3,22);
            for(int i=1;i<=steps;i++)
            {
                Vec2 b=i==steps?to:from+delta*((float)i/steps)+normal*((rng.Value()-.5f)*22);
                Vec2 d=b-a;
                float angle=Atan2(d.y,d.x)*Rad2Deg;
                Add(art.Solid,(a+b)*.5f,Fade(color,.35f),d.Length+3,8,.16f,angle);
                Add(art.Solid,(a+b)*.5f,color,d.Length+2,3,.15f,angle);
                Add(art.Solid,(a+b)*.5f,Color.white,d.Length+1,1.4f,.105f,angle);
                a=b;
            }
        }

        public void Feed(CombatEvent e,bool boosted)
        {
            Color weapon=boosted?gold:cyan;
            switch(e.Kind)
            {
                case EventKind.ZoneCharged:
                case EventKind.BeamCrossed:
                    Sparks(e.Pos,gold,23);
                    Add(art.Ring,e.Pos,cyan,46,46,.48f,scale:2);
                    Float(e.Pos,"充能  +"+e.Charge.ToString("0.#"),gold,20);
                    break;
                case EventKind.DrillImpact:
                    Sparks(e.Pos,sets[1],38);
                    Add(art.Ring,e.Pos,sets[1],80,80,.32f,scale:2);
                    break;
                case EventKind.BossPhaseChanged:
                    Add(art.Solid,new Vec2(640,360),Fade(red,.32f),1280,720,.3f);
                    Add(art.Ring,e.Pos,red,110,110,.75f,scale:15);
                    Sparks(e.Pos,red,55);
                    break;
                case EventKind.BossDefeated:
                    Add(art.Halo,e.Pos,Color.white,460,460,.25f);
                    Add(art.Ring,e.Pos,gold,96,96,.48f,scale:9);
                    for(int k=0;k<100;k++)
                    {
                        float angle=rng.Value()*360;
                        Vec2 dir=Vec2.AtAngle(angle*Deg2Rad);
                        Color shard=k%3==0?Color.white:k%3==1?gold:types[e.Style];
                        Add(art.Solid,e.Pos+dir*(40*rng.Value()),shard,10+24*rng.Value(),
                            3+6*rng.Value(),.22f+.32f*rng.Value(),angle,dir*(160+780*rng.Value()));
                    }
                    break;
                case EventKind.ItemTriggered:
                    var gear=(Gear)e.Style;
                    Color hue=gear==Gear.Magnet || gear==Gear.Med ? new Color(.2f,1,.67f):
                        gear==Gear.Mines?sets[1]:gear==Gear.Deflect || gear==Gear.Shield?cyan:gear==Gear.Execution?red:gold;
                    float diameter=gear==Gear.Magnet?780:e.Radius>0?e.Radius*2:65;
                    Add(art.Ring,e.Pos,hue,24,24,gear==Gear.Magnet?.6f:.35f,scale:diameter/24-1);
                    if(gear==Gear.Mines || gear==Gear.Med || gear==Gear.Deflect) Sparks(e.Pos,hue,15);
                    if(gear==Gear.Med || gear==Gear.Shield || gear==Gear.Combo)
                        Add(art.Items[e.Style],e.Pos+new Vec2(0,51),Color.white,30,30,.68f,speed:new Vec2(0,22));
                    break;
                case EventKind.ModuleTriggered:
                    var color=e.Style>=16?Hex("#4EF4BB"):sets[e.Style/4];
                    if(e.Style==3 || e.Style==2) Arc(e.Pos,e.To,color);
                    if(e.Style==8 || e.Style==13 || e.Style==18)
                    {
                        float r=e.Style==8?data.Modules[8].b:data.Modules[e.Style].a;
                        Add(art.Ring,e.Pos,color,r,r,.35f,scale:1.1f);
                    }
                    else if(e.Style==10 || e.Style==16)
                        Add(art.Rotor,e.Pos,color,42,42,.5f,scale:1.7f);
                    else if(e.Style==17)
                    {
                        Vec2 v=e.To-e.Pos;
                        Add(art.Solid,e.Pos+v*.5f,Fade(color,.47f),v.Length,2,.15f,Atan2(v.y,v.x)*Rad2Deg);
                    }
                    Sparks(e.Pos,e.Style==19?red:color,e.Style==19?28:6);
                    break;
                case EventKind.Explosion:
                    Color blast=boosted?gold:e.Gun==Gun.Mortar?sets[3]:e.Gun==Gun.Tesla||e.Gun==Gun.Arc?cyan:sets[1];
                    Add(art.Ring,e.Pos,blast,e.Radius,e.Radius,.29f,scale:1.1f,layer:-7);
                    Add(art.Halo,e.Pos,Fade(blast,.82f),e.Radius*2,e.Radius*2,.28f,layer:-8);
                    Sparks(e.Pos,blast,13);
                    break;
                case EventKind.Slash:
                    Add(art.Slash,e.Pos,boosted?gold:Hex("#66FFE3"),2.14f*e.Radius,2.14f*e.Radius,.22f,
                        Atan2(e.To.y,e.To.x)*Rad2Deg);
                    break;
                case EventKind.Beam:
                case EventKind.ShieldLink:
                    bool shield=e.Kind==EventKind.ShieldLink;
                    Vec2 d=e.To-e.Pos;
                    float rot=Atan2(d.y,d.x)*Rad2Deg;
                    Color beam=shield?Hex("#60A5FA"):boosted?gold:e.Gun==Gun.Prism?sets[3]:cyan;
                    Add(art.Solid,(e.Pos+e.To)*.5f,Fade(beam,.5f),d.Length,shield?6:13,shield?.85f:.23f,rot);
                    Add(art.Solid,(e.Pos+e.To)*.5f,shield?beam:Color.white,d.Length,3,shield?1:.17f,rot);
                    break;
                case EventKind.Lightning: Arc(e.To,e.Pos,weapon); break;
                case EventKind.WallImpact: Sparks(e.Pos,sets[1],18); break;
                case EventKind.ScrapPickedUp: Sparks(e.Pos,Hex("#55FFBE"),5); break;
                case EventKind.Burn: Sparks(e.Pos,weapon,6); break;
                case EventKind.SetTriggered:
                    Sparks(e.Pos,sets[e.Style],10);
                    Add(art.Rotor,e.Pos,sets[e.Style],40,40,.25f,scale:1.4f);
                    break;
                case EventKind.WeaponFired:
                    if(e.Gun==Gun.Arc) Arc(e.Pos,e.To,weapon);
                    break;
                case EventKind.DamageDealt:
                    Color text=e.Shield?Hex("#69ACFF"):e.Wall?sets[1]:e.Critical?gold:e.Shock?cyan:Color.white;
                    if(e.Execute) Float(e.Pos,"斩杀",red,27,true);
                    else if(e.Shield) Float(e.Pos,e.Amount.ToString(),text);
                    else if(e.Wall) Float(e.Pos,"撞墙 "+e.Amount,sets[1],25,true);
                    else if(e.Critical) Float(e.Pos,(e.Shock?"感电暴击 ":"暴击 ")+e.Amount,gold,26,true);
                    else if(e.Shock) Float(e.Pos,"感电 "+e.Amount,cyan,20);
                    else Float(e.Pos,e.Amount.ToString(),text,18);
                    Sparks(e.Pos,weapon,6);
                    break;
                case EventKind.EnemyKilled:
                    Sparks(e.Pos,types[e.Style],18);
                    Add(art.Ring,e.Pos,Color.white,30,30,.26f,scale:2.5f);
                    break;
                case EventKind.Afterimage:
                    Add(art.Pilots[PilotIndex],e.Pos,Fade(weapon,.8f),48,48,.25f);
                    break;
                case EventKind.PlayerDashed:
                    Add(art.Ring,e.Pos,weapon,25,25,.24f,scale:2);
                    break;
                case EventKind.GrazeTriggered:
                case EventKind.PhaseThroughTriggered:
                    bool phase=e.Kind==EventKind.PhaseThroughTriggered;
                    Sparks(e.Pos,phase?gold:cyan,phase?22:10);
                    Add(art.Halo,e.Pos,gold,phase?170:72,phase?170:72,.17f);
                    Float(e.Pos-new Vec2(26,78),(phase?"穿敌  +":"擦弹  +")+e.Charge.ToString("0.#"),gold,17);
                    break;
                case EventKind.OverloadTriggered:
                    Add(art.Ring,e.Pos,gold,35,35,.38f,scale:e.Radius*2/.95f/35-1);
                    Add(art.Halo,e.Pos,Fade(gold,.68f),e.Radius*2,e.Radius*2,.4f);
                    Sparks(e.Pos,gold,40);
                    Float(e.Pos,"超频",gold,24);
                    break;
                case EventKind.PlayerDamaged:
                    for(int j=-1;j<=1;j+=2)
                    {
                        Add(art.Solid,new Vec2(640+j*632,360),Fade(red,.62f),16,720,.18f);
                        Add(art.Solid,new Vec2(640,360+j*354),Fade(red,.62f),1280,12,.18f);
                    }
                    Float(e.Pos,"-"+e.Amount,red,24);
                    Sparks(e.Pos,red,12);
                    break;
            }
        }

        public void Render(float dt)
        {
            for(int i=0;i<fx.Length;i++)
            {
                ref var p=ref fx[i];
                if (p.Life<=0) continue;
                if (p.Age>=p.Life) { p.Renderer.enabled=false; p.Life=0; continue; }
                float t=p.Age/p.Life;
                float s=1+p.Scale*(1-(1-t)*(1-t));
                Draw(p.Renderer,p.Pos,p.Width*s,p.Height*s,Fade(p.Color,(1-t)*p.Color.a),p.Angle);
                p.Pos+=p.Speed*dt;
                p.Age+=dt;
            }
            for(int i=0;i<numbers.Length;i++)
            {
                ref var n=ref numbers[i];
                if (n.Left<=0) continue;
                n.Label.rectTransform.anchoredPosition=new Vector2(n.Pos.x-640,n.Pos.y-360);
                n.Label.color=Fade(n.Color,n.Left*4);
                n.Pos.x+=dt*n.Drift;
                n.Pos.y+=dt*(214*n.Left+20);
                n.Left-=dt;
                if (n.Left<=0) n.Label.enabled=false;
            }
        }
        public void Clear()
        {
            for(int i=0;i<fx.Length;i++) { fx[i].Renderer.enabled=false; fx[i].Life=0; }
            for(int i=0;i<numbers.Length;i++) { numbers[i].Label.enabled=false; numbers[i].Left=0; }
        }
    }
}
