using System;

namespace Overload.Core
{
    public struct LaserSegment
    {
        public Vec2 A,B;
        public bool Preview;
    }

    public sealed partial class GameSimulation
    {
        public readonly LaserSegment[] Beams=new LaserSegment[4];
        public readonly Vec2[] Pads=new Vec2[4];
        public int BeamCount { get; private set; }
        public int PadCount { get; private set; }
        public int ChargingPad { get; private set; }
        public float PadProgress { get; private set; }
        public float FenceProgress { get; private set; }
        readonly int[] lastCrossing=new int[4];
        bool fence;
        float fenceIn,fenceY;
        public int Zone => (WaveNumber-1)/5;

        void ResetHazards()
        {
            var terrain=Data.Waves[WaveNumber-1].terrain;
            PadCount=terrain=="charge2"?2:terrain=="charge4_fence"?4:0;
            fence=terrain=="fence" || terrain=="charge4_fence";
            ChargingPad=-1;
            BeamCount=0;
            PadProgress=FenceProgress=0;
            fenceIn=C.fencePeriod;
            Array.Clear(lastCrossing,0,lastCrossing.Length);
            for(int j=0;j<PadCount;j++)
                Pads[j]=new Vec2(j%2==0?234:1046,PadCount==2?340:j<2?168:512);
        }

        void UpdateHazards(Vec2 from)
        {
            BeamCount=0;
            if(PadCount>0)
            {
                int active=-1;
                for(int i=0;i<PadCount;i++)
                    if((Player.Pos-Pads[i]).Sqr<=C.chargeRadius*C.chargeRadius) active=i;
                if(active!=ChargingPad) PadProgress=0;
                ChargingPad=active;
                if(active>=0)
                {
                    PadProgress+=Tick;
                    if(PadProgress+TimerEpsilon>=C.chargeSeconds)
                    {
                        PadProgress=0;
                        float before=Player.Energy;
                        Player.Energy=Math.Min(C.maxEnergy,Player.Energy+C.chargeAmount);
                        Events.Push(new CombatEvent { Kind=EventKind.ZoneCharged,Pos=Player.Pos,Charge=Player.Energy-before });
                    }
                }
            }
            if(fence)
            {
                float previous=fenceIn;
                fenceIn-=Tick;
                if(previous>C.fenceWarning && fenceIn<=C.fenceWarning) fenceY=Player.Pos.y;
                if(fenceIn<=C.fenceWarning)
                {
                    FenceProgress=Math.Clamp(1-fenceIn/C.fenceWarning,0,1);
                    AddBeam(new Vec2(C.left,fenceY),new Vec2(C.right,fenceY),from,C.fenceDamage,fenceIn>TimerEpsilon);
                    if(fenceIn<=-C.fenceDuration) { fenceIn+=C.fencePeriod; FenceProgress=0; }
                }
            }
            if(!BossWave || BossAlive==0) return;
            if(BossType==Species.Twins)
            {
                twinTimer-=Tick*(BossAlive==1?1+BossData.rageRate:1);
                if(BossAlive==2 && Enemies[0].Active && Enemies[1].Active)
                    AddBeam(Enemies[0].Pos,Enemies[1].Pos,from,BossData.damage);
            }
            if(BossType!=Species.Overseer || BossPhase<2) return;
            Vec2 origin=Enemies[0].Pos;
            int axes=BossPhase==2?2:4;
            for(int i=0;i<axes;i++)
            {
                Vec2 d=Vec2.AtAngle(BeamAngle+i*MathF.PI/axes);
                Vec2 back=d*(-1);
                AddBeam(ClampArena(origin+back*EdgeDistance(origin,back),0),
                    ClampArena(origin+d*EdgeDistance(origin,d),0),from,BossData.shotDamage);
            }
        }

        float EdgeDistance(Vec2 p,Vec2 d)
        {
            float x=d.x==0 ? float.MaxValue : ((d.x>0?C.right-Inset:C.left+Inset)-p.x)/d.x;
            float y=d.y==0 ? float.MaxValue : ((d.y>0?C.top-Inset:C.bottom+Inset)-p.y)/d.y;
            return Math.Min(x,y);
        }

        void AddBeam(Vec2 a,Vec2 b,Vec2 from,int damage,bool preview=false)
        {
            int i=BeamCount++;
            Beams[i]=new LaserSegment { A=a,B=b,Preview=preview };
            if(preview) return;
            float r=C.playerRadius+C.beamRadius;
            float d=Math.Min(Vec2.SegmentDistanceSq(from,a,b),Vec2.SegmentDistanceSq(Player.Pos,a,b));
            if(d>r*r) return;
            if(!Dashing) { Hurt(damage); return; }
            if(lastCrossing[i]==Player.DashId) return;
            lastCrossing[i]=Player.DashId;
            Crossings++;
            float before=Player.Energy;
            Player.Energy=Math.Min(C.maxEnergy,before+C.beamCharge*ChargeRate);
            Events.Push(new CombatEvent { Kind=EventKind.BeamCrossed,Pos=Player.Pos,Charge=Player.Energy-before });
        }
    }
}
