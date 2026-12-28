using System;

namespace Overload.Core
{
    public sealed partial class GameSimulation
    {
        void UpdateTargets()
        {
            enemies.Clear();
            for(int i=0;i<Capacity;i++)
            {
                ref var e=ref Enemies[i];
                if(e.Hp<=0) continue;
                e.Respawn=Countdown(e.Respawn);
                if(!e.Active) continue;
                e.Flash=Countdown(e.Flash);
                e.Shock=Countdown(e.Shock);
                e.Mark=Countdown(e.Mark);
                e.Vulnerable=Countdown(e.Vulnerable);
                if(e.Shock>0 && Tags[0]>=4 && (e.BurnIn-=Tick)<=TimerEpsilon)
                {
                    e.BurnIn=1;
                    SetEffect(0,e.Pos);
                    Damage(i,Data.Sets[0].burn+Data.Sets[0].burnPerWave*WaveNumber,1);
                }
                if(!e.Active) continue;
                ApplyPush(i);
                if(e.Active) enemies.Insert(i,e.Pos);
            }
            for(int i=0;i<Capacity;i++)
            {
                if(!Enemies[i].Active) continue;
                if(Enemies[i].Boss) ActBoss(i);
                else Act(i);
            }
            // Movement and phase jumps can cross buckets before weapon targeting.
            enemies.Clear();
            for(int i=0;i<Capacity;i++) if(Enemies[i].Active) enemies.Insert(i,Enemies[i].Pos);
            int count=enemies.Query(Player.Pos,maxRadius+C.playerRadius,nearby);
            for(int j=0;j<count;j++)
            {
                var e=Enemies[nearby[j]];
                if(e.Dummy || e.Type==Species.Bomber || e.Type==Species.Sniper || e.Type==Species.Drone) continue;
                float r=e.Radius+C.playerRadius;
                if((e.Pos-Player.Pos).Sqr<=r*r) Hurt(Data.Enemies[(int)e.Type].damage);
            }
        }

        void Act(int i)
        {
            ref var e=ref Enemies[i];
            var d=Data.Enemies[(int)e.Type];
            Vec2 delta=Player.Pos-e.Pos, dir=delta.Unit;
            float dist=delta.Length;
            if(e.Dummy)
            {
                if((e.FireIn-=Tick)<=TimerEpsilon)
                {
                    e.FireIn+=d.interval;
                    Volley(e.Pos,Range.volleyDegrees[i]*MathF.PI/180,d);
                }
                return;
            }
            if(e.Recovery>0) { e.Recovery=Countdown(e.Recovery); return; }
            if(e.Rush>0)
            {
                float step=Math.Min(e.Rush,d.chargeSpeed*Tick);
                Vec2 p=e.Pos+e.Aim*step;
                e.Pos=ClampArena(p,e.Radius);
                e.Rush-=step;
                if((e.Pos-p).Sqr>0 || e.Rush<=0) { e.Rush=0; e.Recovery=d.recovery; }
                return;
            }
            if(e.Warning>0)
            {
                e.Warning=Countdown(e.Warning);
                if(e.Warning>0) return;
                e.FireIn=d.interval-d.warning;
                switch(e.Type)
                {
                    case Species.Sniper: Shoot(e.Pos,e.Aim*d.bulletSpeed,d.damage); break;
                    case Species.Charger: e.Rush=d.distance; break;
                    case Species.Drone: Volley(e.Pos,Time,d); break;
                    case Species.Bomber:
                        Vec2 center=e.Pos;
                        Kill(i);
                        if(dist<=d.distance) Hurt(d.damage);
                        int count=enemies.Query(center,d.distance,nearby);
                        for(int j=0;j<count;j++)
                            if((Enemies[nearby[j]].Pos-center).Sqr<=d.distance*d.distance)
                                Damage(nearby[j],d.damage,friendly:true);
                        Effect(EventKind.Explosion,center,center,d.distance,Gun.Missile);
                        break;
                    case Species.Phaser:
                        e.Pos=e.Aim;
                        Vec2 aim=(Player.Pos-e.Pos).Unit;
                        Vec2 side=new Vec2(-aim.y,aim.x)*e.Radius;
                        for(int k=-1;k<=1;k+=2)
                            Shoot(e.Pos+side*k,(Player.Pos-e.Pos-side*k).Unit*d.bulletSpeed,d.damage);
                        break;
                }
                return;
            }

            e.FireIn=Countdown(e.FireIn);
            float speed=e.Mini ? Data.Enemies[(int)Species.Splitter].miniSpeed : d.speed;
            switch(e.Type)
            {
                case Species.Sniper:
                    if(dist<d.minRange) speed=-speed;
                    else if(dist<=d.maxRange)
                    {
                        speed=0;
                        if(e.FireIn<=0) { e.Warning=d.warning; e.Aim=dir; }
                    }
                    break;
                case Species.Charger:
                    if(dist<=d.distance) { e.Warning=d.warning; e.Aim=dir; return; }
                    break;
                case Species.Bomber:
                    if(dist<=d.distance) { e.Warning=d.warning; return; }
                    break;
                case Species.Drone:
                    if(e.FireIn<=0) { e.Warning=d.warning; return; }
                    break;
                case Species.Phaser:
                    if(e.FireIn<=0)
                    {
                        float sign=Player.Pos.x<640 ? 1:-1;
                        e.Aim=ClampArena(Player.Pos+new Vec2(sign*d.distance,0),e.Radius);
                        e.Warning=d.warning;
                        return;
                    }
                    break;
                case Species.Shielder:
                    if(e.FireIn<=0)
                    {
                        e.FireIn=d.interval;
                        int n=enemies.Query(e.Pos,d.distance,nearby), granted=0;
                        for(int j=0;j<n && granted<d.limit;j++)
                        {
                            ref var ally=ref Enemies[nearby[j]];
                            if(nearby[j]==i || !ally.Active || (ally.Pos-e.Pos).Sqr>d.distance*d.distance) continue;
                            ally.Shield=(int)MathF.Round(ally.MaxHp*d.shield);
                            Effect(EventKind.ShieldLink,e.Pos,ally.Pos,0,Gun.Arc);
                            granted++;
                        }
                    }
                    break;
            }
            if(e.PushLeft<=0) e.Pos=ClampArena(e.Pos+dir*(speed*Tick),e.Radius);
        }

        void Volley(Vec2 pos,float angle,Enemy d)
        {
            for(int j=0;j<d.shots;j++) Shoot(pos,Vec2.AtAngle(angle+j*2*MathF.PI/d.shots)*d.bulletSpeed,d.damage);
        }
    }
}
