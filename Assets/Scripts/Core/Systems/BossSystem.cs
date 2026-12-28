using System;

namespace Overload.Core
{
    public sealed partial class GameSimulation
    {
        public bool BossWave => !Data.Waves[WaveNumber-1].Regular;
        public Species BossType { get; private set; }
        public int BossAlive { get; private set; }
        public int BossMaxHp { get; private set; }
        public int BossHp => !BossWave ? 0 : Math.Max(0,Enemies[0].Hp)+
            (BossType==Species.Twins ? Math.Max(0,Enemies[1].Hp):0);
        public int BossPhase { get; private set; }
        public int BossesKilled { get; private set; }
        public float BeamAngle { get; private set; }
        public float Inset { get; private set; }
        public Vec2 LastBossPos { get; private set; }
        public int DrillImpacts { get; private set; }
        public int Crossings { get; private set; }
        public int BossReward { get; private set; }
        public Enemy BossData => Data.Enemies[(int)BossType];
        int twinTurn;
        float twinTimer;
        Vec2 ClampArena(Vec2 p,float radius) => C.Clamp(p,radius+Inset);

        void PrepareArena()
        {
            ResetHazards();
            bossWounded=false;
            BossAlive=BossMaxHp=BossPhase=BossReward=DrillImpacts=0;
            Inset=BeamAngle=0;
            if(!BossWave) return;
            string key=Data.Waves[WaveNumber-1].boss;
            BossType=(Species)Array.FindIndex(Data.Enemies,d=>d.id==key);
            var d=BossData;
            BossPhase=1;
            BossAlive=BossType==Species.Twins?2:1;
            twinTurn=0;
            twinTimer=0;
            for(int i=0;i<BossAlive;i++)
            {
                Vec2 pos=BossType==Species.Twins ? new Vec2(i==0?265:1015,i==0?245:435)
                    : BossType==Species.Drill ? new Vec2(200,340):new Vec2(940,340);
                int id=Spawn(BossType,pos);
                ref var e=ref Enemies[id];
                e.Twin=i;
                e.FireIn=d.interval;
                e.Special=d.snipeInterval;
                e.Summon=d.summonInterval;
                BossMaxHp+=e.MaxHp;
            }
        }

        void ChangePhase(int phase,Vec2 pos)
        {
            BossPhase=phase;
            Events.Push(new CombatEvent { Kind=EventKind.BossPhaseChanged, Id=BossData.id, Amount=phase, Pos=pos });
        }

        void BossKilled(EnemyEntity e)
        {
            BossAlive--;
            BeamCount=0;
            if(BossAlive>0)
            {
                twinTurn=1-e.Twin;
                twinTimer=0;
                ChangePhase(2,Enemies[twinTurn].Pos);
                return;
            }
            LastBossPos=e.Pos;
            BossesKilled++;
            if(!bossWounded) Achievements.Record(9);
            BossReward=Income(BossData.scrap);
            Player.Scrap+=BossReward;
            Events.Push(new CombatEvent { Kind=EventKind.BossDefeated, Id=BossData.id,
                Pos=e.Pos, Amount=BossReward, Style=(int)e.Type });
        }

        void ActBoss(int id)
        {
            ref var e=ref Enemies[id];
            Vec2 dir=(Player.Pos-e.Pos).Unit;
            if(dir.Sqr==0) dir=Player.Facing;
            if(e.Type==Species.Drill) Drill(ref e,dir);
            else if(e.Type==Species.Twins) Prism(ref e,dir);
            else Overseer(ref e,dir);
        }

        void Summon(Vec2 pos,int count)
        {
            for(int i=0;i<count;i++)
                Spawn(Species.Swarmer,pos+Vec2.AtAngle(2*MathF.PI*i/count+Time)*96);
        }

        void Drill(ref EnemyEntity e,Vec2 dir)
        {
            var d=BossData;
            if(e.Rush>0)
            {
                Vec2 next=e.Pos+e.Aim*(d.chargeSpeed*Tick);
                e.Pos=ClampArena(next,e.Radius);
                if((next-e.Pos).Sqr==0) return;
                e.Rush=0;
                DrillImpacts++;
                Events.Push(new CombatEvent { Kind=EventKind.DrillImpact, Pos=e.Pos, To=e.Aim });
                Vec2 inward=default;
                if(e.Pos.x<=C.left+e.Radius) inward.x=1;
                if(e.Pos.x>=C.right-e.Radius) inward.x=-1;
                if(e.Pos.y<=C.bottom+e.Radius) inward.y=1;
                if(e.Pos.y>=C.top-e.Radius) inward.y=-1;
                float angle=MathF.Atan2(inward.y,inward.x);
                float spread=inward.Sqr>1?MathF.PI*.5f:MathF.PI;
                for(int k=0;k<d.shots;k++)
                    Shoot(e.Pos,Vec2.AtAngle(angle+spread*((k+.5f)/d.shots-.5f))*d.bulletSpeed,d.damage);
                if(++e.Cycle==d.limit)
                {
                    e.Cycle=0;
                    e.FireIn=d.recovery;
                    Summon(e.Pos,d.children);
                }
                else e.FireIn=d.interval;
                return;
            }
            if(e.Warning>0)
            {
                e.Warning=Countdown(e.Warning);
                if(e.Warning<=0) e.Rush=1;
                return;
            }
            e.FireIn=Countdown(e.FireIn);
            if(e.FireIn<=0)
            {
                e.Warning=d.warning;
                e.Aim=dir;
            }
            else if(e.PushLeft<=0) e.Pos=ClampArena(e.Pos+dir*(d.speed*Tick),e.Radius);
        }

        void Prism(ref EnemyEntity e,Vec2 dir)
        {
            var d=BossData;
            bool rage=BossAlive==1;
            float step=Tick*(rage?1+d.rageRate:1);
            if(e.Warning>0)
            {
                e.Warning=Math.Max(0,e.Warning-step);
                if(e.Warning>TimerEpsilon) return;
                e.Warning=0;
                if(e.Cycle%2==0) Shoot(e.Pos,e.Aim*d.snipeSpeed,d.damage);
                else Volley(e.Pos,MathF.Atan2(e.Aim.y,e.Aim.x),d);
                e.Cycle++;
                return;
            }
            if(e.Twin==twinTurn && twinTimer<=0)
            {
                e.Warning=d.warning;
                e.Aim=dir;
                twinTimer=d.interval;
                if(!rage) twinTurn=1-e.Twin;
            }
            else if(e.PushLeft<=0)
            {
                float speed=d.speed*(rage?1+d.rageSpeed:1);
                Vec2 goal=Player.Pos+Vec2.AtAngle(Time*.55f+(e.Twin==0?MathF.PI:0))*d.distance;
                Vec2 move=rage?dir:(goal-e.Pos).Unit;
                e.Pos=ClampArena(e.Pos+move*(speed*Tick),e.Radius);
            }
        }

        void Overseer(ref EnemyEntity e,Vec2 dir)
        {
            var d=BossData;
            float ratio=(float)e.Hp/e.MaxHp;
            if(BossPhase==1 && ratio<=d.phase2)
            {
                ChangePhase(2,e.Pos);
                e.Warning=0;
                e.FireIn=d.interval;
            }
            if(BossPhase==2 && ratio<=d.phase3)
            {
                ChangePhase(3,e.Pos);
                e.FireIn=d.trackingInterval;
                Inset=d.inset;
                Player.Pos=ClampArena(Player.Pos,C.playerRadius);
                for(int i=0;i<Capacity;i++)
                    if(Enemies[i].Hp>0)
                        Enemies[i].Pos=ClampArena(Enemies[i].Pos,Enemies[i].Radius);
            }
            if(BossPhase>=2) BeamAngle-=Tick*(BossPhase==2?d.rotation:d.slowRotation);
            if(e.PushLeft<=0)
            {
                float speed=BossPhase==3?d.chargeSpeed:d.speed;
                e.Pos=ClampArena(e.Pos+dir*(speed*Tick),e.Radius);
            }
            e.FireIn=Countdown(e.FireIn);
            if(e.FireIn<=0)
            {
                if(BossPhase==3)
                {
                    Shoot(e.Pos,dir*d.bulletSpeed,d.shotDamage,d.trackingTurn,d.trackingTime);
                    e.FireIn=d.trackingInterval;
                }
                else
                {
                    for(int j=0;j<d.shots;j++)
                        Shoot(e.Pos,Vec2.AtAngle(Time+j*2*MathF.PI/d.shots)*d.bulletSpeed,d.shotDamage);
                    e.FireIn=d.interval;
                }
            }
            if(BossPhase!=1) return;
            if((e.Summon-=Tick)<=0)
            {
                Summon(e.Pos,d.children);
                e.Summon+=d.summonInterval;
            }
            if(e.Warning>0)
            {
                e.Warning=Countdown(e.Warning);
                if(e.Warning<=0)
                    for(int k=-1;k<=1;k++) Shoot(e.Pos,FanDirection(e.Aim,k)*d.snipeSpeed,d.shotDamage);
            }
            else if((e.Special-=Tick)<=0)
            {
                e.Warning=d.warning;
                e.Special=d.snipeInterval-d.warning;
                e.Aim=dir;
            }
        }

        public Vec2 FanDirection(Vec2 aim,int k) =>
            Vec2.AtAngle(MathF.Atan2(aim.y,aim.x)+k*BossData.snipeAngle*MathF.PI/180);
    }
}
