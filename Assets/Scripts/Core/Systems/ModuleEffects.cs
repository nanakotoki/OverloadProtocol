using System;

namespace Overload.Core
{
    public sealed partial class GameSimulation
    {
        // Resolve secondary hits after primary queries so cascades cannot overwrite a query buffer.
        struct Proc
        {
            public int Id, Target;
            public Vec2 Pos, Dir;
            public float Damage;
        }
        readonly Proc[] pending=new Proc[2048];
        readonly int[] scratch=new int[Capacity], cleanBullets=new int[512];
        int pendingCount, salvos;
        float nanoTime, emergencyTime;
        bool secondary;
        public float CritChance=>BaseCritChance+Count(Gear.Lens)*Def(Gear.Lens).crit;
        float BaseCritChance => Player.CritChance+(Player.Overclock>0 ? Stacks[11]*Mod(11).b : 0);
        public float BlastRate => 1/(1-Stacks[7]*Mod(7).a);
        public float ChargeRate => BaseCharge*(1+Stacks[9]*Mod(9).a+
            (Tags[2]>=2 ? Data.Sets[2].chargeBonus:0));

        void Trigger(int id,Vec2 pos,Vec2 end=default)
        {
            if(Stacks[id]>0) Events.Push(new CombatEvent { Kind=EventKind.ModuleTriggered,
                Style=id, Pos=pos, To=end, Id=Mod(id).id });
        }

        void Queue(int id,Vec2 pos,float damage=0,int target=-1,Vec2 dir=default)
        {
            if(Stacks[id]==0 || pendingCount>=pending.Length) return;
            pending[pendingCount++]=new Proc { Id=id, Pos=pos, Damage=damage, Target=target, Dir=dir };
        }

        void ModuleTimers()
        {
            emergencyTime=Countdown(emergencyTime);
            if(Stacks[16]>0 && (nanoTime+=Tick)>=Mod(16).c-TimerEpsilon)
            {
                nanoTime-=Mod(16).c;
                NanoShield++;
                Trigger(16,Player.Pos);
            }
        }

        int Dispel(Vec2 pos,float radius,bool knock)
        {
            int count=bullets.Query(pos,radius,cleanBullets), cleared=0;
            for(int j=0;j<count;j++)
            {
                ref var b=ref Bullets[cleanBullets[j]];
                if(!b.Active || (b.Pos-pos).Sqr>radius*radius) continue;
                b.Active=false;
                cleared++;
            }
            if(knock)
            {
                count=enemies.Query(pos,radius,scratch);
                for(int j=0;j<count;j++)
                {
                    var e=Enemies[scratch[j]];
                    if(e.Active && (e.Pos-pos).Sqr<=radius*radius) Push(scratch[j],e.Pos-pos,C.knockback,C.wallBase);
                }
            }
            return cleared;
        }

        void FlushModules()
        {
            secondary=true;
            for(int i=0;i<pendingCount;i++)
            {
                var p=pending[i];
                var m=Mod(p.Id);
                switch(p.Id)
                {
                    case 1:
                    case 6:
                    case 8:
                        bool nova=p.Id==1, blast=p.Id==6;
                        float r=m.b*(blast?BlastSize:1);
                        int n=enemies.Query(p.Pos,r,scratch);
                        for(int j=0;j<n;j++)
                        {
                            int id=scratch[j];
                            ref var e=ref Enemies[id];
                            if(!e.Active || (e.Pos-p.Pos).Sqr>r*r) continue;
                            bool spread=nova && e.Shock<=0;
                            if(spread) { e.Shock=ShockTime; e.BurnIn=1; }
                            if(blast && Tags[1]>=4) Push(id,e.Pos-p.Pos,Data.Sets[1].push,C.wallBase);
                            Damage(id,p.Damage,nova?1:blast?2:4,unshocked:spread);
                        }
                        if(blast) ClusterBombs(p.Pos,r,p.Damage);
                        Trigger(p.Id,p.Pos);
                        Effect(EventKind.Explosion,p.Pos,p.Pos,r,nova?Gun.Arc:blast?Gun.Missile:Gun.Blade);
                        break;
                    case 3:
                        float reach=Data.Weapons[(int)Gun.Tesla].range;
                        int count=enemies.Query(p.Pos,reach,scratch), choice=-1,seen=0;
                        for(int j=0;j<count;j++)
                        {
                            int id=scratch[j];
                            if(id!=p.Target && Enemies[id].Active && (Enemies[id].Pos-p.Pos).Sqr<=reach*reach &&
                                Pick(++seen)==0) choice=id;
                        }
                        if(choice>=0)
                        {
                            Trigger(3,p.Pos,Enemies[choice].Pos);
                            Damage(choice,p.Damage,1);
                        }
                        break;
                    case 12:
                        float a=MathF.Atan2(p.Dir.y,p.Dir.x);
                        for(int k=-1;k<=1;k+=2)
                        {
                            Vec2 d=Vec2.AtAngle(a+k*m.a*MathF.PI/180);
                            Vec2 end=p.Pos+d*Math.Min(DistanceToEdge(p.Pos,d),Data.Weapons[(int)Gun.Prism].range*Reach);
                            Ray(p.Pos,end,p.Damage*m.b,4,Gun.Prism,p.Target);
                        }
                        Trigger(12,p.Pos);
                        break;
                    case 18:
                        Dispel(p.Pos,m.a,true);
                        Trigger(18,p.Pos);
                        break;
                }
            }
            pendingCount=0;
            secondary=false;
        }
        void ClusterBombs(Vec2 pos,float radius,float damage)
        {
            if(Stacks[4]<=0) return;
            var m=Mod(4);
            for(int i=0;i<(int)m.a;i++)
            {
                Vec2 point=C.Clamp(pos+Vec2.AtAngle(2*MathF.PI*i/m.a)*radius,0);
                AddField(FieldKind.Cluster,point,pos,radius*.5f,.3f,damage*m.b,1);
            }
            Trigger(4,pos);
        }
        void AfterPulse(int hits,int cleared)
        {
            if(Stacks[13]>0)
            {
                foreach(var f in Fields)
                    if(f.Kind==FieldKind.Turret && f.Left>0)
                    {
                        cleared+=Dispel(f.Pos,Mod(13).a,false);
                        Trigger(13,f.Pos);
                    }
            }
            if(Stacks[10]>0 && hits+cleared>0)
            {
                Heal((int)Math.Min(Mod(10).b,(hits+cleared)*Mod(10).a));
                Trigger(10,Player.Pos);
            }
            Trigger(11,Player.Pos);
        }
        void Mark(int id)
        {
            ref var e=ref Enemies[id];
            if(!e.Active || Stacks[14]==0) return;
            e.Mark=Mod(14).a;
            Trigger(14,e.Pos);
        }
    }
}
