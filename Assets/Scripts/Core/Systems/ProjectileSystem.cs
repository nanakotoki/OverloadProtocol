using System;

namespace Overload.Core
{
    public sealed partial class GameSimulation
    {
        readonly int[,] shotHistory=new int[512,Capacity];
        int shotSerial;

        void Launch(ShotKind kind,Vec2 p,Vec2 end,int target,int tier,float damage,float speed,float distance,float width,int slot=-1)
        {
            for(int i=0;i<Shots.Length;i++)
            {
                if(Shots[i].Left>0) continue;
                Shots[i]=new Shot { Kind=kind, Pos=p, Dir=(end-p).Unit, Destination=end, Tier=tier,
                    Speed=speed, Left=Math.Max(distance,.01f), Width=width, Damage=damage,
                    SourceSlot=slot, Target=target, Serial=++shotSerial, Bounce=kind==ShotKind.Flak && tier==4,
                    Pierce=kind==ShotKind.Reflected || kind==ShotKind.Wisp?0:kind==ShotKind.Wave?Capacity:Tags[3]>=2?Data.Sets[3].pierce:0 };
                return;
            }
        }

        void FlyShots()
        {
            var flak=Data.Weapons[(int)Gun.Flak];
            for(int i=0;i<Shots.Length;i++)
            {
                ref var s=ref Shots[i];
                if(s.Left<=0) continue;
                s.Age+=Tick;
                int t=s.Tier-1;
                if(s.Kind==ShotKind.Missile || s.Kind==ShotKind.Drone)
                {
                    if(s.Target<0 || !Enemies[s.Target].Active) s.Target=Nearest(s.Pos,s.Left);
                    if(s.Target>=0) s.Destination=Enemies[s.Target].Pos;
                    s.Dir=(s.Destination-s.Pos).Unit;
                }
                if(s.Kind==ShotKind.Wisp)
                {
                    if(s.Target<0 || !Enemies[s.Target].Active) s.Target=Nearest(s.Pos,s.Left);
                    if(s.Target>=0)
                    {
                        var toward=(Enemies[s.Target].Pos-s.Pos).Unit;
                        float angle=MathF.Atan2(s.Dir.y,s.Dir.x);
                        float diff=MathF.Atan2(toward.y,toward.x)-angle;
                        // Reuse the overseer's tracking rate for radial homing sparks.
                        float turn=Data.Enemies[(int)Species.Overseer].trackingTurn*Tick;
                        s.Dir=Vec2.AtAngle(angle+Math.Clamp(MathF.Atan2(MathF.Sin(diff),MathF.Cos(diff)),-turn,turn));
                    }
                }
                float step=Math.Min(s.Speed*Tick,s.Left);
                Vec2 a=s.Pos, b=a+s.Dir*step;
                s.Left-=step;
                s.Pos=ClampArena(b,0);
                if(s.Kind==ShotKind.Mortar)
                {
                    if(s.Left<=0)
                    {
                        var w=Data.Weapons[(int)Gun.Mortar];
                        AddField(FieldKind.Gravity,s.Destination,s.Destination,w.radius[t]*BlastSize,w.duration,s.Damage,s.Tier,s.SourceSlot);
                    }
                    continue;
                }
                if((b-s.Pos).Sqr>0)
                {
                    if(s.Bounce)
                    {
                        if(b.x!=s.Pos.x) s.Dir.x=-s.Dir.x;
                        if(b.y!=s.Pos.y) s.Dir.y=-s.Dir.y;
                        s.Bounce=false;
                    }
                    else s.Left=0;
                }
                int count=enemies.Query(a,step+maxRadius+s.Width,nearby);
                for(int j=0;j<count;j++)
                {
                    int id=nearby[j];
                    var e=Enemies[id];
                    float r=s.Width+e.Radius;
                    if(!e.Active || shotHistory[i,id]==s.Serial || Vec2.SegmentDistanceSq(e.Pos,a,s.Pos)>r*r) continue;
                    shotHistory[i,id]=s.Serial;
                    if(s.Kind==ShotKind.Flak)
                    {
                        Push(id,s.Dir,flak.knock,flak.wall[t],s.SourceSlot);
                        Damage(id,s.Damage,flak.tags,slot:s.SourceSlot);
                    }
                    else if(s.Kind==ShotKind.Missile)
                    {
                        var w=Data.Weapons[(int)Gun.Missile];
                        float radius=w.radius[t]*BlastSize;
                        Area(s.Pos,radius,s.Damage,Gun.Missile,slot:s.SourceSlot);
                        if(t==3) AddField(FieldKind.Fire,s.Pos,s.Pos,radius,w.duration,s.Damage*w.dot,4,s.SourceSlot);
                    }
                    else if(s.Kind==ShotKind.Wisp || s.Kind==ShotKind.Reflected) Damage(id,s.Damage);
                    else Damage(id,s.Damage,s.Kind==ShotKind.Wave?4:s.Kind==ShotKind.MachineGun?12:8,slot:s.SourceSlot);
                    if(s.Kind==ShotKind.MachineGun && s.Pierce==(Tags[3]>=2?Data.Sets[3].pierce:0))
                        Queue(12,e.Pos,s.Damage,id,s.Dir);
                    if(s.Kind==ShotKind.Wave || s.Pierce>0) Mark(id);
                    if(s.Pierce--<=0) { s.Left=0; break; }
                    if(s.Kind==ShotKind.Missile || s.Kind==ShotKind.Drone)
                    {
                        s.Target=Nearest(s.Pos,s.Left,id);
                        if(s.Target<0) { s.Left=0; break; }
                    }
                }
            }
        }

        Vec2 Cluster(Vec2 origin,float range,float radius)
        {
            int n=enemies.Query(origin,range,candidates), max=0;
            Vec2 center=origin;
            for(int i=0;i<n;i++)
            {
                var e=Enemies[candidates[i]];
                if(!e.Active || (e.Pos-origin).Sqr>range*range) continue;
                int count=enemies.Query(e.Pos,radius,nearby), hits=0;
                Vec2 sum=default;
                for(int j=0;j<count;j++)
                {
                    var other=Enemies[nearby[j]];
                    if(!other.Active || (e.Pos-other.Pos).Sqr>radius*radius) continue;
                    sum+=other.Pos;
                    hits++;
                }
                if(hits<=max) continue;
                max=hits;
                center=sum*(1f/hits);
            }
            return center;
        }

        void Area(Vec2 p,float radius,float damage,Gun gun,bool dot=false,bool child=false,int slot=-1)
        {
            var w=Data.Weapons[(int)gun];
            bool blast=!dot && w.Has(Style.Blast);
            int n=enemies.Query(p,radius,area);
            for(int j=0;j<n;j++)
            {
                int id=area[j];
                var e=Enemies[id];
                if(!e.Active || (e.Pos-p).Sqr>radius*radius) continue;
                if(blast && Tags[1]>=4) Push(id,e.Pos-p,Data.Sets[1].push,C.wallBase,slot);
                Damage(id,damage*(gun==Gun.Tesla && e.Shock>0?1+w.bonus:1),w.tags,slot:slot);
            }
            if(dot) return;
            Effect(EventKind.Explosion,p,p,radius,gun);
            if(blast && !child) ClusterBombs(p,radius,damage);
            if(blast && Tags[1]>=2) SetEffect(1,p);
        }

        void Ray(Vec2 a,Vec2 b,float damage,float width,Gun gun,int exclude=-1,int limit=Capacity,bool dot=false,int slot=-1)
        {
            Vec2 d=b-a;
            int count=enemies.Query((a+b)*.5f,d.Length*.5f+maxRadius+width,area);
            int first=-1;
            float distance=float.MaxValue;
            Vec2 contact=default;
            int closest=-1;
            float best=float.MaxValue;
            for(int j=0;j<count;j++)
            {
                int id=area[j];
                var e=Enemies[id];
                float r=e.Radius+width;
                if(id==exclude || !e.Active || Vec2.SegmentDistanceSq(e.Pos,a,b)>r*r) continue;
                if(limit==1)
                {
                    float dist=(e.Pos-a).Sqr;
                    if(dist<best) { closest=id; best=dist; }
                }
                else
                {
                    float dist=(e.Pos-a).Sqr;
                    if(dist<distance) { first=id; contact=e.Pos; distance=dist; }
                    Damage(id,damage,Data.Weapons[(int)gun].tags,slot:slot);
                    if(!dot) Mark(id);
                }
            }
            if(first>=0 && !secondary && !dot) Queue(12,contact,damage,first,d);
            if(limit==1)
            {
                if(closest<0) return;
                b=Enemies[closest].Pos;
                Damage(closest,damage,Data.Weapons[(int)gun].tags,slot:slot);
            }
            if(!dot) Effect(EventKind.Beam,a,b,width,gun);
        }

        void AddField(FieldKind kind,Vec2 pos,Vec2 end,float radius,float duration,float damage,int tier,int slot=-1)
        {
            for(int i=0;i<Fields.Length;i++)
            {
                if(Fields[i].Left>0) continue;
                Fields[i]=new Field { Kind=kind, Pos=pos, End=end, Radius=radius, Left=duration,
                    Tier=tier, Damage=damage, Slot=slot };
                return;
            }
        }

        void UpdateFields()
        {
            for(int i=0;i<Fields.Length;i++)
            {
                ref var f=ref Fields[i];
                if(f.Left<=0) continue;
                float delta=Math.Min(f.Left,Tick);
                f.Left=Countdown(f.Left);
                if(f.Kind==FieldKind.DashWall)
                {
                    if((f.Timer-=Tick)<=TimerEpsilon)
                    {
                        f.Timer+=Mod(2).c;
                        Ray(f.Pos,f.End,f.Damage,f.Radius,Gun.Arc,dot:true);
                    }
                }
                else if(f.Kind==FieldKind.Cluster)
                {
                    if(f.Left<=0) Area(f.Pos,f.Radius,f.Damage,Gun.Missile,child:true);
                }
                else if(f.Kind==FieldKind.Gravity)
                {
                    var w=Data.Weapons[(int)Gun.Mortar];
                    int count=enemies.Query(f.Pos,f.Radius,area);
                    for(int j=0;j<count;j++)
                    {
                        ref var e=ref Enemies[area[j]];
                        Vec2 offset=f.Pos-e.Pos;
                        if(!e.Active || offset.Sqr>f.Radius*f.Radius) continue;
                        e.Pos=ClampArena(e.Pos+offset.Unit*Math.Min(offset.Length,w.pull*delta),e.Radius);
                    }
                    if(f.Tier==4 && (f.Timer-=Tick)<=TimerEpsilon)
                    {
                        const float period=.35f;
                        Area(f.Pos,f.Radius,f.Damage*w.dot*period,Gun.Mortar,true,slot:f.Slot);
                        f.Timer+=period;
                    }
                    if(f.Left<=0) Area(f.Pos,f.Radius,f.Damage,Gun.Mortar,slot:f.Slot);
                }
                else if(f.Kind==FieldKind.SecondRing)
                {
                    if(f.Left<=0) Area(f.Pos,f.Radius,f.Damage,Gun.Tesla,slot:f.Slot);
                }
                else if(f.Kind==FieldKind.Turret)
                {
                    var w=Data.Weapons[(int)Gun.Turret];
                    bool fast=Player.Overclock>0;
                    f.Timer-=Tick*AttackRate*(fast?2:1);
                    if(f.Timer>TimerEpsilon) continue;
                    int id=Nearest(f.Pos,f.Radius);
                    if(id<0) { f.Timer=0; continue; }
                    Vec2 end=Enemies[id].Pos;
                    f.End=end;
                    f.LastFireTime=Time;
                    f.Timer+=w.interval;
                    if(f.Tier<4) Effect(EventKind.WeaponFired,f.Pos,end,0,Gun.Turret,f.Tier);
                    for(int k=0;k<(fast?2:1);k++)
                    {
                        Vec2 p=f.Pos+new Vec2(0,fast?(k==0?-4:4):0);
                        if(f.Tier==4) Ray(p,p+(end-p).Unit*f.Radius,f.Damage,w.width,Gun.Turret,slot:f.Slot);
                        else Launch(ShotKind.MachineGun,p,end,-1,f.Tier,f.Damage,w.speed,f.Radius,3,f.Slot);
                    }
                }
                else if((f.Timer-=Tick)<=TimerEpsilon)
                {
                    const float period=.25f;
                    if(f.Kind==FieldKind.Ion) Ray(f.Pos,f.End,f.Damage*period,f.Radius,Gun.Rail,dot:true,slot:f.Slot);
                    else Area(f.Pos,f.Radius,f.Damage*period,Gun.Missile,true,slot:f.Slot);
                    f.Timer+=period;
                }
            }
        }
    }
}
