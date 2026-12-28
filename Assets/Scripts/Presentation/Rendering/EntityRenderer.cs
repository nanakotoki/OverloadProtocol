using Overload.Core;
using UnityEngine;
using static Overload.Presentation.ProceduralSprites;
using static UnityEngine.Mathf;

namespace Overload.Presentation
{
    public sealed partial class EntityRenderer
    {
        readonly Color[] pilotColors=new Color[4];
        readonly Color blue, twinRed, gold=Hex("#FFC84B"), red=Hex("#FF4768"), dark=Hex("#081733"),
            violet=Hex("#C788FF"), mint=Hex("#55FFBE"), orange=Hex("#FF994E");
        readonly Color[] colors=new Color[11];
        readonly GameDatabase db;
        readonly ProceduralSprites art;
        // Reuse renderers across kinds; only visit live geometry and the previous tail.
        readonly SpriteRenderer[] pool=new SpriteRenderer[6500];
        int cursor, previous;
        float time;
        Color weapon;
        bool boosted;

        public EntityRenderer(ProceduralSprites art,GameSimulation game)
        {
            db=game.Data;
            this.art=art;
            blue=Hex(db.Pilot.color);
            for(int k=0;k<4;k++) pilotColors[k]=Hex(db.Pilots[k].color);
            twinRed=Hex(db.Enemies[(int)Species.Twins].alternate);
            for(int i=0;i<colors.Length;i++) colors[i]=Hex(db.Enemies[i].color);
            for(int i=0;i<pool.Length;i++) pool[i]=art.New(art.Solid,0);
        }

        internal Sprite ItemSprite(int index)=>art.Items[index];
        SpriteRenderer Take(Sprite sprite,int layer)
        {
            var sr=pool[cursor++];
            if(sr.sprite!=sprite) sr.sprite=sprite;
            if(sr.sortingOrder!=layer) sr.sortingOrder=layer;
            return sr;
        }
        void S(Sprite sprite,Vec2 p,float size,Color color,int layer=2,float angle=0) =>
            Draw(Take(sprite,layer),p,size,size,color,angle);
        void L(Vec2 a,Vec2 b,float width,Color color,int layer=1) =>
            Line(Take(art.Solid,layer),a,b,width,color);
        void Circle(Vec2 p,float radius,Color color,int layer=0) => S(art.Ring,p,2*radius/.95f,color,layer);
        static float Angle(Vec2 d) => Atan2(d.y,d.x)*Rad2Deg;

        public void Render(GameSimulation g,float t)
        {
            cursor=0;
            time=t;
            var p=g.Player;
            boosted=p.Overclock>0;
            weapon=boosted ? gold : pilotColors[g.PilotIndex];
            DrawHazards(g);
            Mounts(g);
            if(g.Count(Gear.Mines)>0)
                foreach(var mine in g.Mines)
                {
                    if(mine.Left<=0) continue;
                    S(art.Halo,mine.Pos,58,Fade(orange,.72f),-2);
                    S(art.Items[(int)Gear.Mines],mine.Pos,24,Color.white,1);
                    Circle(mine.Pos,15+3*Sin(time*9),Fade(orange,.75f),1);
                }
            if(g.ScrapShields>0)
            {
                Circle(p.Pos,46,blue,10);
                if(g.ScrapShields>1) Circle(p.Pos,50,blue,10);
            }
            if(g.MagnetActive) S(art.Rotor,p.Pos,139,mint,8,time*155);
            foreach(var f in g.Fields) if(f.Left>0) FieldView(f);
            foreach(var item in g.Loot)
            {
                if(item.Value<=0) continue;
                S(art.Halo,item.Pos,35,Fade(mint,.7f),-2);
                S(art.Solid,item.Pos,7,mint,-1,45);
            }
            for(int i=0;i<g.Enemies.Length;i++)
            {
                var e=g.Enemies[i];
                if(e.Hp<=0) continue;
                if(!e.Active)
                {
                    if(e.Respawn<=db.Rules.spawnWarning)
                    {
                        Circle(e.Pos,e.Radius+6+e.Respawn*21,Fade(red,.65f+.3f*Sin(19*t)));
                        S(art.Disc,e.Pos,e.Radius*2,Fade(red,.08f));
                    }
                    continue;
                }
                if(e.Vulnerable>0)
                {
                    S(art.Rotor,e.Pos,2*e.Radius+21,red,6,time*180);
                    S(art.Items[(int)Gear.Execution],e.Pos+new Vec2(0,e.Radius+14),22,Color.white,8);
                }
                if(e.Boss) BossView(g,e);
                else EnemyView(g,e);
            }

            S(art.Halo,p.Pos,138+10*Sin(t*4),Fade(weapon,.84f),10);
            S(art.Rotor,p.Pos,65,Fade(weapon,.9f),11,-t*80);
            if(boosted)
            {
                S(art.Rotor,p.Pos,96+5*Sin(time*9),gold,11,135*time);
                for(int i=0;i<6;i++) S(art.Bolt,p.Pos+Vec2.AtAngle(time*2+i*PI/3)*54,12,gold,11,time*110);
            }
            if(g.NanoShield>0) Circle(p.Pos,41,Fade(mint,.83f),12);
            if(p.Invulnerable>0) S(art.Ring,p.Pos,75,Fade(Color.white,.86f),12);
            S(art.Disc,p.Pos,34,p.Flash>0?Color.white:dark,13);
            S(art.Pilots[g.PilotIndex],p.Pos,48,Color.Lerp(weapon,Color.white,.32f),14,g.PilotIndex==2?Angle(p.Facing)-90:t*70);
            S(art.Arrow,p.Pos+p.Facing*23,12,Color.Lerp(weapon,Color.white,.45f),14,Angle(p.Facing));

            if(g.Tags[3]>=4) S(art.Ship,g.DronePos,29,p.Overclock>0?gold:violet,15,-t*86);
            foreach(var b in g.Bullets)
            {
                if(!b.Active) continue;
                Color c=b.Grazed?gold:b.Tracking>0?orange:red;
                if(b.Tracking>0) L(b.Pos,b.Pos-b.Velocity.Unit*22,3,Fade(c,.8f),16);
                S(art.Halo,b.Pos,48,Fade(c,.95f),16);
                S(art.Disc,b.Pos,13,c,17);
                S(art.Disc,b.Pos,7,Color.white,18);
            }
            foreach(var s in g.Shots)
            {
                if(s.Left<=0) continue;
                Color c=p.Overclock>0 ? gold : s.Kind==ShotKind.Mortar?violet:
                    s.Kind==ShotKind.Missile || s.Kind==ShotKind.Flak?orange:mint;
                if(s.Kind==ShotKind.Reflected || s.Kind==ShotKind.Wisp)
                {
                    Color glow=s.Kind==ShotKind.Reflected?new Color(.15f,1,1):violet;
                    S(art.Halo,s.Pos,44,glow,9);
                    L(s.Pos,s.Pos-s.Dir*19,4,glow,10);
                    S(art.Disc,s.Pos,11,glow,11);
                    S(art.Disc,s.Pos,6,Color.white,12);
                    continue;
                }
                if(s.Kind==ShotKind.Wave) S(art.Slash,s.Pos,108,c,8,Angle(s.Dir));
                else
                {
                    var center=ShotView(g,s);
                    L(center,center-s.Dir*15,4,c,8);
                    S(art.Disc,center,2*s.Width,Color.white,9);
                }
            }
            for(int i=cursor;i<previous;i++) pool[i].enabled=false;
            previous=cursor;
        }

        void EnemyView(GameSimulation g,EnemyEntity e)
        {
            var data=db.Enemies[(int)e.Type];
            Vec2 p=e.Pos;
            float r=e.Radius;
            float a=Angle(g.Player.Pos-p);
            Color hue=colors[(int)e.Type];
            if(e.Type==Species.Phaser) hue=Fade(hue,.73f);
            if(e.Type==Species.Drone || e.Type==Species.Bomber || e.Type==Species.Shielder) a=time*55;
            if(e.Warning>0)
            {
                float f=1-e.Warning/data.warning;
                switch(e.Type)
                {
                    case Species.Sniper:
                        Vec2 end=p+e.Aim*g.DistanceToEdge(p,e.Aim);
                        L(p,end,7,Fade(red,.18f));
                        L(p,end,1+2*f,red);
                        break;
                    case Species.Charger:
                        Vec2 target=p+e.Aim*Min(data.distance,g.DistanceToEdge(p,e.Aim));
                        Vec2 side=new Vec2(-e.Aim.y,e.Aim.x)*r;
                        L(p,target,2*r,Fade(red,.14f+.18f*f));
                        L(p+side,target+side,2,red);
                        L(p-side,target-side,2,red);
                        L(target+side,target-side,2,red);
                        a=Angle(e.Aim);
                        break;
                    case Species.Bomber:
                        Circle(p,data.distance,Fade(red,.52f));
                        Circle(p,data.distance*f,red);
                        S(art.Disc,p,data.distance*2*f,Fade(red,.24f),0);
                        break;
                    case Species.Phaser:
                        S(art.Enemies[7],e.Aim,2*r,Fade(mint,.5f+f*.48f));
                        Circle(e.Aim,r+(1-f)*22,mint);
                        break;
                    case Species.Drone: Circle(p,r+10*(1-f),red); break;
                }
            }
            S(art.Halo,p,5.3f*r,Fade(hue,.64f),0);
            S(art.Disc,p,r*1.6f,e.Flash>0?Color.white:dark,2);
            S(art.Enemies[(int)e.Type],p,r*2.24f,e.Flash>0?Color.white:hue,3,a);
            S(art.Disc,p,r*.48f,e.Warning>0?red:Color.white,4);
            if(e.Shock>0) S(art.Rotor,p,3*r,blue,5,-110*time);
            if(e.Mark>0)
            {
                Vec2 aim=p+new Vec2(0,r+24);
                Circle(aim,7,red,8);
                L(aim+new Vec2(-10,0),aim+new Vec2(10,0),2,red,9);
                L(aim+new Vec2(0,-10),aim+new Vec2(0,10),2,red,9);
            }
            if(e.Shield>0)
            {
                Circle(p,r+7,blue,6);
                S(art.Disc,p,r*2.4f,Fade(blue,.23f),5);
            }
            if(e.Hp<e.MaxHp || e.Dummy)
            {
                Vec2 start=p+new Vec2(-r,p.y>590?-r-12:r+12);
                L(start,start+new Vec2(2*r,0),4,dark,6);
                L(start,start+new Vec2(2*r*e.Hp/e.MaxHp,0),3,hue,7);
            }
        }

        void FieldView(Field f)
        {
            Color cold=boosted?gold:blue,hot=boosted?gold:orange,gravity=boosted?gold:violet;
            switch(f.Kind)
            {
                case FieldKind.DashWall:
                    L(f.Pos,f.End,12,Fade(cold,.32f),-2);
                    L(f.Pos,f.End,3,Color.white,0);
                    for(int j=0;j<6;j++)
                        S(art.Bolt,f.Pos+(f.End-f.Pos)*Repeat(j/6f+time,1),20,cold,1);
                    break;
                case FieldKind.Cluster:
                    S(art.Disc,f.Pos+(f.End-f.Pos)*(f.Left/.3f),12,hot,8);
                    Circle(f.Pos,f.Radius,Fade(hot,.65f),0);
                    break;
                case FieldKind.Ion:
                    L(f.Pos,f.End,2*f.Radius,Fade(cold,.28f),-3);
                    L(f.Pos,f.End,3,cold,-2);
                    break;
                case FieldKind.Gravity:
                    S(art.Disc,f.Pos,f.Radius*2,Fade(dark,.82f),-5);
                    S(art.Rotor,f.Pos,f.Radius*2,Fade(gravity,.52f),-4,time*280);
                    S(art.Rotor,f.Pos,f.Radius*1.15f,gravity,-3,-time*350);
                    S(art.Disc,f.Pos,f.Radius*.52f,Color.black,-2);
                    break;
                case FieldKind.Fire:
                    S(art.Disc,f.Pos,f.Radius*2,Fade(hot,.14f),-4);
                    Circle(f.Pos,f.Radius,Fade(hot,.7f),-3);
                    break;
                case FieldKind.Turret:
                    DeployedTurret(f);
                    break;
            }
        }
    }
}
