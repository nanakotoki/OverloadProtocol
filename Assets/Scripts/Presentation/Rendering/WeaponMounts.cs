using Overload.Core;
using UnityEngine;
using static Overload.Presentation.ProceduralSprites;
using static UnityEngine.Mathf;

namespace Overload.Presentation
{
    public sealed partial class EntityRenderer
    {
        internal readonly WeaponSpriteFactory Armoury=new WeaponSpriteFactory();
        readonly float[] headings=new float[4];
        readonly Color[] fireColors={Hex("#62DBFF"),Hex("#FFA462"),Hex("#FFD35C"),Hex("#CBA4FF")};
        GameSimulation lastGame;
        float lastTick;

        public static Vec2 MountOffset(int count,int slot,float t)
        {
            float degrees=(count==3?90:count==4?45:0)+360f*slot/count;
            return Vec2.AtAngle(degrees*Deg2Rad)*30+new Vec2(0,2.5f*Sin(3.8f*t+slot*1.76f));
        }

        public static float Recoil(float age)
        {
            if(age>=.12f) return 0;
            float u=age/.12f;
            return 7*(1-u)*(1-u)*Cos(5*u);
        }

        static float Barrel(Gun gun)=>gun==Gun.Tesla?8:gun==Gun.Mortar?12:gun==Gun.Rail?19:16;
        public static Vec2 FiringPoint(GameSimulation g,int slot)
        {
            ref var s=ref g.Slots[slot];
            return g.Player.Pos+MountOffset(g.SlotCount,slot,g.Time)
                +Vec2.AtAngle(s.FireAngle*Deg2Rad)*(Barrel(s.Gun)-Recoil(0));
        }

        // Let projectiles leave the visible muzzle and converge on the simulated trajectory.
        // The hit sweep and effective range always use the original simulation coordinates.
        static Vec2 ShotView(GameSimulation g,in Shot shot)
        {
            if(shot.Age>=.1f || shot.SourceSlot<0 || shot.Kind==ShotKind.MachineGun) return shot.Pos;
            if(shot.Kind==ShotKind.Wave) return shot.Pos;
            ref var s=ref g.Slots[shot.SourceSlot];
            var offset=MountOffset(g.SlotCount,shot.SourceSlot,s.LastFireTime)
                +Vec2.AtAngle(s.FireAngle*Deg2Rad)*(Barrel(s.Gun)-7);
            return shot.Pos+offset*(1-SmoothStep(0,1,shot.Age*10));
        }

        void Mounts(GameSimulation g)
        {
            bool reset=lastGame!=g || g.Time<lastTick;
            float ease=reset?1:1-Exp(-24*(g.Time-lastTick));
            lastGame=g;
            lastTick=g.Time;
            for(int slot=0;slot<g.SlotCount;slot++)
            {
                ref var s=ref g.Slots[slot];
                Gun gun=s.Gun;
                var w=db.Weapons[(int)gun];
                Sprite body=Armoury.Get(gun,s.Tier);
                Color rim=WeaponSpriteFactory.Tier(s.Tier);
                Color glow=fireColors[w.Has(Style.Arc)?0:w.Has(Style.Blast)?1:w.Has(Style.Overload)?2:3];
                if(gun==Gun.Saw)
                {
                    Saws(g,slot,body,rim,w.count[s.Tier-1]);
                    continue;
                }
                float age=s.FireCount==0?10:g.Time-s.LastFireTime;
                bool blade=gun==Gun.Blade;
                float angle=headings[slot]=LerpAngle(headings[slot],s.AimAngle,ease);
                if(age<.06f) angle=headings[slot]=s.FireAngle;
                Vec2 dir=Vec2.AtAngle(angle*Deg2Rad);
                Vec2 anchor=g.Player.Pos+MountOffset(g.SlotCount,slot,g.Time);
                Vec2 pos=anchor-dir*Recoil(age);
                float size=gun==Gun.Rail?44:blade?45:38;
                if(blade && age<.22f)
                {
                    float u=Clamp01(age/.18f);
                    for(int k=3;k>=0;k--)
                    {
                        float phase=Clamp01(u-.075f*k);
                        float a=s.FireAngle+w.angle*(SmoothStep(0,1,phase)-.5f);
                        var normal=Vec2.AtAngle(a*Deg2Rad);
                        float sweep=Sin(PI*phase);
                        float span=45+61*sweep;
                        var point=g.Player.Pos+normal*(34+45*sweep);
                        float follow=SmoothStep(0,1,(age-.18f)/.04f);
                        if(k>0)
                        {
                            S(body,point,span,Fade(glow,(4-k)*.14f*(1-follow)),11,a);
                            continue;
                        }
                        angle=LerpAngle(a,angle,follow);
                        pos=point+(anchor-point)*follow;
                        size=Lerp(span,45,follow);
                    }
                }

                Vec2 muzzle=pos+dir*Barrel(gun);
                S(art.Halo,pos,size*1.6f,Fade(rim,.52f),10);
                if(s.Tier==4) Mythic(body,pos,size,angle,slot,11);
                S(body,pos,size,Color.white,12,angle);

                if(gun==Gun.Rail && s.AimTime>0)
                {
                    float charge=Clamp01(1-s.AimTime/w.aim);
                    L(s.Origin,s.Aim,2,Fade(glow,.56f),6);
                    L(pos,pos+dir*(charge*19),2.2f,Color.white,13);
                    S(art.Halo,muzzle,12+charge*29,glow,13);
                }
                else if(gun==Gun.Mortar)
                {
                    float u=Clamp01(1-s.Cooldown/w.cooldown[s.Tier-1]);
                    S(art.Halo,muzzle,20+u*20,violet,13);
                    S(art.Disc,muzzle,5+u*7,violet,13);
                    S(art.Disc,muzzle,2+u*4,Color.white,14);
                }
                else if(gun==Gun.Prism)
                {
                    foreach(var enemy in g.Enemies)
                    {
                        if(!enemy.Active || (enemy.Serial!=s.Lock && enemy.Serial!=s.Lock2)) continue;
                        S(art.Halo,muzzle,44+12*Sin(28*time),glow,13);
                        L(muzzle,enemy.Pos,9,Fade(glow,.34f),7);
                        L(muzzle,enemy.Pos,4,boosted?gold:glow,8);
                        L(muzzle,enemy.Pos,1.5f,Color.white,9);
                    }
                }
                else if(gun==Gun.Tesla && s.Tier==4)
                {
                    for(int k=0;k<2;k++)
                    {
                        float a=k*PI+.8f*Floor(time*21);
                        Vec2 joint=muzzle+Vec2.AtAngle(a+.52f)*10;
                        L(muzzle,joint,1.6f,Color.white,13);
                        L(joint,muzzle+Vec2.AtAngle(a)*17,1.4f,glow,13);
                    }
                }
                if(!blade) Flash(gun,muzzle,dir,glow,age);
            }
        }

        void Flash(Gun gun,Vec2 p,Vec2 dir,Color color,float age)
        {
            if(age<.06f)
            {
                float u=1-age/.06f;
                var side=new Vec2(-dir.y,dir.x)*u;
                S(art.Halo,p,64*u,color,13);
                L(p-side*9,p+side*9,2,color,13);
                L(p,p+dir*(20*u),5*u,color,13);
                L(p,p+dir*(13*u),2.5f,Color.white,14);
                S(art.Disc,p,8*u,Color.white,14);
            }
            if(age>=.18f) return;
            float fade=1-age/.18f;
            if(gun==Gun.Flak)
            {
                for(int i=-2;i<=2;i++)
                {
                    var v=Vec2.AtAngle(Atan2(dir.y,dir.x)+.24f*i);
                    var end=p+v*(9+age*(200+36*Abs(i)));
                    L(end-v*(10*fade),end,2,Fade(orange,fade),13);
                }
            }
            if(gun==Gun.Missile)
                for(int j=0;j<3;j++)
                {
                    var at=p-dir*(10+j*6+age*72)+new Vec2(0,age*62+j*2);
                    S(art.Halo,at,16+age*92,Fade(Color.white,fade*.88f),12);
                }
        }

        void Mythic(Sprite body,Vec2 p,float size,float a,int phase,int layer)
        {
            float spin=time*4+phase;
            float pulse=.5f+.5f*Sin(2*spin);
            S(body,p,size*(1.05f+.08f*pulse),Fade(orange,.45f+.4f*pulse),layer,a);
            for(int j=0;j<3;j++)
            {
                var offset=Vec2.AtAngle(spin+2*PI*j/3)*(.51f*size);
                S(art.Solid,p+offset,2+pulse,gold,layer,45);
            }
        }

        void Saws(GameSimulation g,int slot,Sprite blade,Color rim,int count)
        {
            ref var s=ref g.Slots[slot];
            for(int k=0;k<count*(s.Tier==4?2:1);k++)
            {
                Vec2 pos=g.SawPosition(slot,k);
                Vec2 r=pos-g.Player.Pos;
                Vec2 tail=new Vec2(-r.y,r.x)*(k<count?1:-1);
                float a=(k<count?1:-1)*time*630;
                for(int j=1;j<=2;j++)
                    S(blade,pos-tail*(j*.08f),32,Fade(rim,.39f/j),6,a-j*21);
                S(art.Halo,pos,59,rim,6);
                if(s.Tier==4) Mythic(blade,pos,34,a,k,7);
                S(blade,pos,34,Color.white,8,a);
            }
        }

        void DeployedTurret(Field f)
        {
            var dir=(f.End-f.Pos).Unit;
            if(dir.Sqr==0) dir=new Vec2(1,0);
            var body=Armoury.Get(Gun.Turret,f.Tier);
            Color ring=WeaponSpriteFactory.Tier(f.Tier);
            float age=f.LastFireTime>0?lastTick-f.LastFireTime:10;
            Vec2 p=f.Pos-dir*Recoil(age);
            S(art.Rotor,f.Pos,47,ring,4,time*52);
            if(f.Tier==4) Mythic(body,p,40,Angle(dir),f.Slot,5);
            S(body,p,40,Color.white,6,Angle(dir));
            Flash(Gun.Turret,p+dir*16,dir,fireColors[2],age);
        }
    }
}
