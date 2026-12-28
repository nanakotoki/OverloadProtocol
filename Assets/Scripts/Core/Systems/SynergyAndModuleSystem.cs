using System;

namespace Overload.Core
{
    public sealed partial class GameSimulation
    {
        public float DashCooldown => C.dashCooldown*(1-Pilot.dashCut)*(1-Count(Gear.Thruster)*Def(Gear.Thruster).dashCut)*(1-dashReduction-Stacks[9]*Mod(9).b-(Tags[2]>=2?Data.Sets[2].cooldownCut:0));
        public float Reach => 1+Count(Gear.Lens)*Def(Gear.Lens).reach+Stacks[15]*Mod(15).a+(Tags[3]>=2 ? Data.Sets[3].rangeBonus:0);
        public Vec2 DronePos => Player.Pos+Vec2.AtAngle(Time*2)*48;
        float BlastSize => Tags[1]>=2 ? 1+Data.Sets[1].blastBonus : 1;
        float ShockTime => Data.Rifle.shockDuration+(Tags[0]>=2 ? Data.Sets[0].extraShock : 0);
        public void Equip(int slot,Gun gun,int tier)
        {
            if(slot<0 || slot>SlotCount || slot>=4 || tier<1 || tier>4 || (uint)gun>=10)
                throw new ArgumentOutOfRangeException();
            Slots[slot]=new WeaponInstance { Gun=gun, Tier=tier };
            Achievements.Guns|=1<<(int)gun;
            SlotCount=Math.Max(SlotCount,slot+1);
            Recount();
        }
        void Recount()
        {
            Array.Clear(Tags,0,4);
            for(int j=0;j<SlotCount;j++)
                for(int k=0;k<4;k++)
                    if(Data.Weapons[(int)Slots[j].Gun].Has((Style)k)) Tags[k]++;
            for(int k=0;k<4;k++) if(Tags[k]>=4) Achievements.Record(8);
        }
        void SetEffect(int style,Vec2 pos) =>
            Events.Push(new CombatEvent { Kind=EventKind.SetTriggered, Style=style, Pos=pos });

        void Hurt(int amount)
        {
            if(Player.Invulnerable>0 || Player.Hp<=0) return;
            if(ScrapShields>0)
            {
                ScrapShields--;
                Player.Invulnerable=Protection;
                Signal(Gear.Shield,Player.Pos);
                return;
            }
            if(NanoShield>0)
            {
                NanoShield--;
                Player.Invulnerable=Protection;
                Trigger(16,Player.Pos);
                return;
            }
            if(Stacks[18]>0 && emergencyTime<=0)
            {
                Queue(18,Player.Pos);
                emergencyTime=Mod(18).b;
            }
            int previous=Player.Hp;
            int damage=Math.Max(1,DamagePipeline.Compute(amount*(1+Pilot.vulnerability+Count(Gear.Claw)*Def(Gear.Claw).taken))
                -Count(Gear.Plate)*Def(Gear.Plate).armor);
            if(BossWave) bossWounded=true;
            Player.Hp=Math.Max(0,Player.Hp-damage);
            OnHealthLost(previous);
            Player.Invulnerable=Protection;
            Player.Flash=C.hitFlash;
            Events.Push(new CombatEvent { Kind=EventKind.PlayerDamaged, Pos=Player.Pos,
                Amount=damage, RemainingHp=Player.Hp });
        }

        void Damage(int id,float damage,int tags=0,bool wall=false,bool friendly=false,bool unshocked=false,int slot=-1)
        {
            ref var e=ref Enemies[id];
            if(!e.Active) return;
            float tagBonus=0;
            for(int k=0;k<4;k++) if((tags & (1<<k))!=0) tagBonus+=TagDamage[k];
            bool shocked=!unshocked && (tags&1)!=0 && e.Shock>0;
            float chance=(slot>=0 ? CritChance : BaseCritChance)+((tags&1)!=0?Stacks[3]*Mod(3).a:0);
            bool crit=!friendly && !wall && chance>0 &&
                DamagePipeline.Roll(chance,rng.Value(),C.critCap);
            float shock=shocked ? 1+(Pilot.shockBonus>0?Pilot.shockBonus:C.shockBonus) : 1;
            if(!secondary && crit && (tags&1)!=0) Queue(3,e.Pos,damage,id);
            if(Stacks[15]>0 && tags!=0)
            {
                float scale=Math.Min(1,(Player.Pos-e.Pos).Length/(Data.Rifle.range*Reach));
                tagBonus+=Stacks[15]*Mod(15).b*scale;
                Trigger(15,e.Pos,Player.Pos);
            }
            if(e.Mark>0) damage*=1+Stacks[14]*Mod(14).b;
            float bonus=wall || friendly || tags==0 ? 0 : Player.GlobalBonus;
            if(!friendly)
            {
                bonus+=ItemPower;
                if(Count(Gear.Execution)>0)
                {
                    var lens=Def(Gear.Execution);
                    if(e.Boss || e.Elite) damage*=1+lens.power;
                    if(e.Vulnerable>0) damage*=1+lens.extra;
                    if(crit && rng.Value()<lens.chance)
                    {
                        e.Vulnerable=lens.duration;
                        Signal(Gear.Execution,e.Pos);
                    }
                }
            }
            int amount=DamagePipeline.Compute(damage,shock,bonus,tagBonus,
                crit?(slot>=0?CritMultiplier:C.critFactor):1,e.Boss && !friendly?1+bossDamage:1);
            int hpBefore=e.Hp;
            int absorbed=DamagePipeline.Absorb(ref e,amount);
            bool execute=!e.Boss && Stacks[19]>0 && e.Hp>0 && e.Hp<e.MaxHp*Mod(19).a && amount>absorbed;
            if(execute)
            {
                amount+=e.Hp;
                e.Hp=0;
                Trigger(19,e.Pos);
            }
            // Credit effective shield and HP loss, including a finishing execution but never overkill.
            if(slot>=0)
            {
                ref var source=ref Slots[slot];
                source.TotalDamageDealt+=absorbed+hpBefore-Math.Max(0,e.Hp);
                if(e.Hp<=0) source.TotalKills++;
            }
            e.Flash=C.hitFlash;
            if(absorbed>0) Events.Push(new CombatEvent { Kind=EventKind.DamageDealt,
                Pos=e.Pos+new Vec2(-26,13), Shield=true, Amount=absorbed });
            if(amount>absorbed) Events.Push(new CombatEvent { Kind=EventKind.DamageDealt,
                Pos=e.Pos, Critical=crit, Execute=execute, Wall=wall, Shock=shocked, Amount=amount-absorbed });
            if(e.Hp<=0) Kill(id);
        }

        void Kill(int id)
        {
            var e=Enemies[id];
            Enemies[id].Hp=0;
            var d=Data.Enemies[(int)e.Type];
            Kills++;
            float before=Player.Energy;
            Player.Energy=Math.Min(C.maxEnergy,before+(e.Mini || e.Type==Species.Splitter ? C.eliteKill:C.kill)*BaseCharge);
            Events.Push(new CombatEvent { Kind=EventKind.EnemyKilled, Id=d.id, Pos=e.Pos,
                Charge=Player.Energy-before, Style=(int)e.Type });
            if(Tags[2]>=4 && Player.Overclock>0 && extension<Data.Sets[2].cap)
            {
                float bonus=Math.Min(Data.Sets[2].extend,Data.Sets[2].cap-extension);
                extension+=bonus;
                Player.Overclock+=bonus;
                SetEffect(2,Player.Pos);
            }
            if(e.Shock>0) Queue(1,e.Pos,Mod(1).a+Mod(1).c*WaveNumber);
            if(Stacks[6]>0 && rng.Value()<Mod(6).a) Queue(6,e.Pos,e.MaxHp*Mod(6).c);
            if(e.Boss) BossKilled(e);
            else Drop(e.Pos,e.Drop);
            if(e.Dummy) SpawnDummy(id,Range.respawn+C.spawnWarning);
            else if(e.Type==Species.Splitter)
                for(int k=0;k<d.children;k++)
                    Spawn(Species.Swarmer,e.Pos+Vec2.AtAngle(2*MathF.PI*k/d.children)*e.Radius,true);
        }

        public void Push(int id,Vec2 direction,float distance,float wallBase,int slot=-1)
        {
            ref var e=ref Enemies[id];
            distance*=1+Stacks[5]*Mod(5).a;
            e.Push=(direction.Sqr>0 ? direction.Unit:Player.Facing)*(distance/Range.pushDuration);
            e.PushLeft=Range.pushDuration;
            e.WallBase=wallBase;
            e.PushSlot=slot;
            e.WallWindow=C.wallWindow;
        }

        void ApplyPush(int i)
        {
            ref var e=ref Enemies[i];
            e.WallCd=Countdown(e.WallCd);
            if(e.PushLeft<=0) return;
            Vec2 next=e.Pos+e.Push*Math.Min(Tick,e.PushLeft);
            e.Pos=ClampArena(next,e.Radius);
            bool x=next.x!=e.Pos.x, y=next.y!=e.Pos.y;
            float normal=Math.Max(x?Math.Abs(e.Push.x):0,y?Math.Abs(e.Push.y):0);
            if(x) e.Push.x=0;
            if(y) e.Push.y=0;
            e.PushLeft=Countdown(e.PushLeft);
            if(e.WallWindow>0 && e.WallCd<=0 && normal>=C.wallSpeed)
            {
                e.WallCd=C.wallCooldown;
                WallHits++;
                Achievements.Record(7,WallHits);
                Trigger(5,e.Pos);
                float bonus=Player.WallBonus+Stacks[5]*Mod(5).b+(Tags[1]>=2 ? Data.Sets[1].wallBonus:0);
                Events.Push(new CombatEvent { Kind=EventKind.WallImpact, Pos=e.Pos });
                Damage(i,e.WallBase*(1+bonus),wall:true,slot:e.PushSlot);
            }
            e.WallWindow=Countdown(e.WallWindow);
        }
    }
}
