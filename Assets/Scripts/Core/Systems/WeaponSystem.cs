using System;

namespace Overload.Core
{
    public sealed partial class GameSimulation
    {
        void Effect(EventKind kind,Vec2 pos,Vec2 end,float radius,Gun gun,int tier=1,int emitter=0)
        {
            Events.Push(new CombatEvent { Kind=kind, Pos=pos, To=end, Radius=radius, Gun=gun,
                Id=Data.Weapons[(int)gun].id, Tier=tier, Emitter=emitter });
        }

        int Nearest(Vec2 origin,float range,int skip=-1,int ignoreStamp=-1,bool weakest=false)
        {
            int count=enemies.Query(origin,range,candidates), best=-1;
            float score=float.MaxValue;
            for(int j=0;j<count;j++)
            {
                int id=candidates[j];
                ref var e=ref Enemies[id];
                if(id==skip || !e.Active || hitStamps[id]==ignoreStamp) continue;
                float dist=(e.Pos-origin).Sqr;
                if(dist>range*range) continue;
                float value=weakest ? (float)e.Hp/e.MaxHp : dist;
                if(value>=score) continue;
                score=value;
                best=id;
            }
            return best;
        }

        void FireWeapons()
        {
            if(Tags[3]>=4 && (droneTime-=Tick)<=TimerEpsilon)
            {
                var set=Data.Sets[3];
                int victim=Nearest(DronePos,C.width,weakest:true);
                if(victim>=0)
                {
                    Launch(ShotKind.Drone,DronePos,Enemies[victim].Pos,victim,1,
                        set.damage+WaveNumber*set.perWave,C.droneSpeed,C.width,4);
                    SetEffect(3,DronePos);
                    droneTime=set.interval;
                }
            }
            for(int slot=0;slot<SlotCount;slot++) Fire(slot);
        }

        static float Heading(Vec2 dir) => MathF.Atan2(dir.y,dir.x)*(180f/MathF.PI);

        void Fire(int slot)
        {
            ref var s=ref Slots[slot];
            Gun gun=s.Gun;
            var w=Data.Weapons[(int)gun];
            int t=s.Tier-1;
            float reach=w.range*Reach, damage=w.damage[t];
            Vec2 p=Player.Pos;
            float elapsed=Tick*AttackRate/(Player.Overclock>0 ? C.weaponCooldownFactor:1);
            if(w.Has(Style.Blast)) elapsed*=BlastRate;
            if(gun==Gun.Saw) { Saw(slot,elapsed); return; }
            if(s.AimTime>0)
            {
                s.AimTime=Countdown(s.AimTime);
                if(s.AimTime<=0)
                {
                    s.Fired(Time);
                    Ray(s.Origin,s.Aim,damage,w.width,gun,slot:slot);
                    if(t==3) AddField(FieldKind.Ion,s.Origin,s.Aim,w.width,w.duration,damage*w.dot,s.Tier,slot);
                }
            }
            s.Cooldown-=elapsed;
            if(gun==Gun.Prism)
            {
                Laser(slot,reach,damage);
                return;
            }
            if(s.AimTime>0) return;
            int id=Nearest(p,reach);
            s.AimAngle=Heading(id<0?Player.Facing:Enemies[id].Pos-p);
            if(s.Cooldown>TimerEpsilon) return;
            if(id<0 && gun!=Gun.Turret && gun!=Gun.Blade) { s.Cooldown=0; return; }
            Vec2 end=id<0 ? p+Player.Facing*reach : Enemies[id].Pos;
            Vec2 dir=(end-p).Unit;
            if(dir.Sqr==0) dir=Player.Facing;
            if(gun==Gun.Blade && id<0)
            {
                float min=reach*reach;
                int count=bullets.Query(p,reach,projectiles);
                bool found=false;
                for(int j=0;j<count;j++)
                {
                    var b=Bullets[projectiles[j]];
                    if(!b.Active || (b.Pos-p).Sqr>min) continue;
                    min=(b.Pos-p).Sqr;
                    dir=(b.Pos-p).Unit;
                    found=true;
                }
                if(!found) { s.Cooldown=0; return; }
            }
            s.AimAngle=Heading(dir);
            if(gun!=Gun.Rail) s.Fired(Time);
            s.Cooldown=Math.Max(-elapsed,s.Cooldown)+w.cooldown[t];
            if(w.Has(Style.Blast) && Stacks[7]>0 && ++salvos%(int)Mod(7).b==0)
            {
                var bonus=Data.Weapons[(int)Gun.Missile];
                Launch(ShotKind.Missile,p,end,id,1,bonus.damage[0],bonus.speed,bonus.range*2*Reach,5);
                Trigger(7,p,end);
            }
            if(gun==Gun.Flak || gun==Gun.Missile || gun==Gun.Mortar || gun==Gun.Tesla)
                Effect(EventKind.WeaponFired,p,end,0,gun,s.Tier);
            switch(gun)
            {
                case Gun.Arc:
                    int chain=++stamp, jumps=w.count[t]+Stacks[0]*(int)Mod(0).a+(Tags[0]>=2?Data.Sets[0].extraJumps:0);
                    Vec2 a=p;
                    for(int n=0;n<=jumps && id>=0;n++)
                    {
                        hitStamps[id]=chain;
                        a=Enemies[id].Pos;
                        Effect(EventKind.WeaponFired,p,a,0,gun,s.Tier,n==0?slot+1:0);
                        if(n>0) Trigger(0,a);
                        bool apply=Enemies[id].Shock<=0;
                        if(apply) { Enemies[id].BurnIn=1; Enemies[id].Shock=ShockTime; }
                        Damage(id,damage*(n==0?1:w.bounceFactor),w.tags,unshocked:apply,slot:slot);
                        if(Enemies[id].Active)
                        {
                            if(Enemies[id].Shock<=0) Enemies[id].BurnIn=1;
                            Enemies[id].Shock=ShockTime;
                        }
                        p=a;
                        if(n<jumps) id=Nearest(p,reach+Stacks[0]*Mod(0).b,ignoreStamp:chain);
                    }
                    if(t==3)
                    {
                        Effect(EventKind.Lightning,a,new Vec2(a.x,C.top),w.radius[t],gun,4);
                        Area(a,w.radius[t],damage,gun,slot:slot);
                    }
                    break;
                case Gun.Tesla:
                    Area(p,reach,damage,gun,slot:slot);
                    if(t==3) AddField(FieldKind.SecondRing,p,p,reach,w.cooldown[t]*.25f,damage,4,slot);
                    break;
                case Gun.Rail:
                    s.Origin=p;
                    s.Aim=p+dir*DistanceToEdge(p,dir);
                    s.AimTime=w.aim;
                    break;
                case Gun.Flak:
                    float angle=MathF.Atan2(dir.y,dir.x);
                    for(int j=0;j<w.count[t];j++)
                    {
                        float theta=angle+w.angle*(j/(w.count[t]-1f)-.5f)*MathF.PI/180;
                        Launch(ShotKind.Flak,p,p+Vec2.AtAngle(theta)*reach,-1,s.Tier,damage,w.speed,reach,3,slot);
                    }
                    break;
                case Gun.Missile:
                    int group=++stamp;
                    for(int j=0;j<w.count[t];j++)
                    {
                        int aim=Nearest(p,reach,ignoreStamp:group);
                        if(aim<0) aim=id;
                        hitStamps[aim]=group;
                        Vec2 offset=new Vec2(-dir.y,dir.x)*((j-(w.count[t]-1)*.5f)*10);
                        Launch(ShotKind.Missile,p+offset,Enemies[aim].Pos,aim,s.Tier,damage,w.speed,reach*2,5,slot);
                    }
                    break;
                case Gun.Mortar:
                    Vec2 center=Cluster(p,reach,w.radius[t]*BlastSize);
                    s.FireAngle=s.AimAngle=Heading(center-p);
                    Launch(ShotKind.Mortar,p,center,-1,s.Tier,damage,w.speed,(center-p).Length,7,slot);
                    break;
                case Gun.Blade:
                    Slash(p,dir,reach,damage,w,slot);
                    if(t==3) Launch(ShotKind.Wave,p,p+dir*w.distance,-1,4,damage,w.speed,w.distance,w.width,slot);
                    break;
                case Gun.Turret:
                    int deployed=0, oldest=-1;
                    for(int j=0;j<Fields.Length;j++)
                    {
                        var f=Fields[j];
                        if(f.Kind!=FieldKind.Turret || f.Left<=0 || f.Slot!=slot) continue;
                        deployed++;
                        if(oldest<0 || f.Left<Fields[oldest].Left) oldest=j;
                    }
                    if(deployed>=w.count[t]) Fields[oldest]=default;
                    AddField(FieldKind.Turret,p,p,reach,w.duration,damage,s.Tier,slot);
                    break;
            }
        }

        public float DistanceToEdge(Vec2 p,Vec2 d) => EdgeDistance(p,d);

        void Slash(Vec2 p,Vec2 dir,float reach,float damage,Weapon w,int slot)
        {
            float threshold=MathF.Cos(w.angle*MathF.PI/360);
            bool Inside(Vec2 point)
            {
                Vec2 delta=point-p;
                return delta.Sqr<=reach*reach && Vec2.Dot(delta,dir)>=threshold*delta.Length;
            }
            int n=bullets.Query(p,reach,projectiles);
            for(int j=0;j<n;j++)
            {
                ref var b=ref Bullets[projectiles[j]];
                if(b.Active && Inside(b.Pos))
                {
                    b.Active=false;
                    Effect(EventKind.Burn,b.Pos,b.Pos,0,Gun.Blade);
                }
            }
            n=enemies.Query(p,reach,area);
            for(int j=0;j<n;j++) if(Inside(Enemies[area[j]].Pos)) Damage(area[j],damage,w.tags,slot:slot);
            Effect(EventKind.Slash,p,dir,reach,Gun.Blade);
        }

        public Vec2 SawPosition(int slot,int index)
        {
            var s=Slots[slot];
            var w=Data.Weapons[(int)Gun.Saw];
            int count=w.count[s.Tier-1];
            bool outer=index>=count;
            float radius=(Dashing?w.distance:w.range)*Reach*(outer?w.outer:1);
            return Player.Pos+Vec2.AtAngle((outer?-s.Spin:s.Spin)+2*MathF.PI*index/count)*radius;
        }

        void Saw(int slot,float elapsed)
        {
            ref var s=ref Slots[slot];
            var w=Data.Weapons[(int)Gun.Saw];
            int t=s.Tier-1;
            s.Spin+=Tick*w.speed;
            s.AimAngle=s.Spin*(180f/MathF.PI);
            for(int i=0;i<Capacity;i++) sawTimers[slot,i]-=elapsed;
            int total=w.count[t]*(t==3?2:1);
            for(int k=0;k<total;k++)
            {
                Vec2 pos=SawPosition(slot,k);
                int n=enemies.Query(pos,w.width+maxRadius,area);
                for(int j=0;j<n;j++)
                {
                    int id=area[j];
                    var e=Enemies[id];
                    float r=e.Radius+w.width;
                    if(!e.Active || sawTimers[slot,id]>TimerEpsilon || (e.Pos-pos).Sqr>r*r) continue;
                    sawTimers[slot,id]=w.cooldown[t];
                    Effect(EventKind.WeaponFired,pos,e.Pos,0,Gun.Saw,s.Tier);
                    s.Fired(Time);
                    Damage(id,w.damage[t]*(Dashing?1+w.bonus:1),w.tags,slot:slot);
                }
            }
        }

        void Laser(int slot,float reach,float damage)
        {
            ref var s=ref Slots[slot];
            s.AimAngle=Heading(Player.Facing);
            var w=Data.Weapons[(int)Gun.Prism];
            bool tick=s.Cooldown<=TimerEpsilon;
            int first=-1;
            for(int ray=0;ray<(s.Tier==4?2:1);ray++)
            {
                int id=Nearest(Player.Pos,reach,first);
                ref int target=ref (ray==0 ? ref s.Lock : ref s.Lock2);
                ref float focus=ref (ray==0 ? ref s.Focus : ref s.Focus2);
                if(id<0) { target=0; focus=0; continue; }
                int uid=Enemies[id].Serial;
                if(target!=uid)
                {
                    target=uid; focus=0;
                    Queue(12,Enemies[id].Pos,damage,id,Enemies[id].Pos-Player.Pos);
                }
                if(ray==0)
                {
                    first=id;
                    s.AimAngle=Heading(Enemies[id].Pos-Player.Pos);
                    if(tick) s.Fired(Time);
                }
                focus+=Tick;
                if(!tick) continue;
                Vec2 end=Enemies[id].Pos;
                if(ray==0) Effect(EventKind.WeaponFired,Player.Pos,end,0,Gun.Prism,s.Tier);
                Damage(id,damage*(1+Math.Min(w.bonus,w.ramp*focus)),w.tags,slot:slot);
                Mark(id);
                if(!Enemies[id].Active)
                {
                    int next=Nearest(end,reach,id);
                    if(next>=0) Effect(EventKind.Beam,end,Enemies[next].Pos,0,Gun.Prism);
                }
                if(Tags[3]>=2)
                {
                    Vec2 dir=(end-Player.Pos).Unit;
                    Ray(end,end+dir*Math.Max(0,reach-(end-Player.Pos).Length),damage,4,Gun.Prism,id,Data.Sets[3].pierce,slot:slot);
                }
            }
            if(first<0) s.Cooldown=0;
            else if(tick) s.Cooldown+=w.cooldown[s.Tier-1];
        }
    }
}
