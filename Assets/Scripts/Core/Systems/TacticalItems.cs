using System;

namespace Overload.Core
{
    public struct Mine
    {
        public Vec2 Pos;
        public float Left;
    }

    public sealed partial class GameSimulation
    {
        public readonly int[] Items=new int[16];
        public readonly Mine[] Mines=new Mine[64];
        public int ScrapShields { get; private set; }
        public int Combo { get; private set; }
        public int LastInterest { get; private set; }
        public int ShieldProgress { get; private set; }
        public bool MagnetActive=>magnetLeft>0;
        public bool InjectorUsed { get; private set; }
        bool medicalWave;
        int comboTicks, magnetTicks;
        float mineTravel, magnetLeft;
        ItemDef Def(Gear g)=>Data.Items[(int)g];
        public int Count(Gear g)=>Items[(int)g];
        public float AttackRate=>1+Count(Gear.Coolant)*Def(Gear.Coolant).attack;
        public float MoveRate=>1+Count(Gear.Coolant)*Def(Gear.Coolant).move+Count(Gear.Plate)*Def(Gear.Plate).move+
            Count(Gear.Thruster)*Def(Gear.Thruster).move;
        public float ItemPower=>Count(Gear.Glass)*Def(Gear.Glass).power+Combo*Count(Gear.Combo)*Def(Gear.Combo).power;
        public float CritMultiplier=>Player.Overclock>0 && Count(Gear.Battery)>0 ? Def(Gear.Battery).multiplier:C.critFactor;
        public bool CanAddItem(Gear g)=> (uint)g<Items.Length && Count(g)<Def(g).cap && MaxHp+Def(g).hp>0;

        public bool AddItem(Gear g)
        {
            if(!CanAddItem(g)) return false;
            Items[(int)g]++;
            MaxHp+=Def(g).hp;
            Player.Hp=Math.Min(Player.Hp,MaxHp);
            return true;
        }

        void Signal(Gear g,Vec2 pos,float radius=0)
        {
            Events.Push(new CombatEvent { Kind=EventKind.ItemTriggered,Style=(int)g,Pos=pos,Radius=radius });
        }

        void EnterShop()
        {
            var chip=Def(Gear.Interest);
            LastInterest=Count(Gear.Interest)>0 ? Math.Min(chip.limit,(int)MathF.Floor(Player.Scrap*chip.fraction)) : 0;
            Player.Scrap+=LastInterest;
        }

        void PickupScrap(int value)
        {
            Player.Scrap+=value;
            if(Count(Gear.Shield)==0 || ++ShieldProgress<Def(Gear.Shield).threshold) return;
            ShieldProgress=0;
            ScrapShields=Math.Min(Def(Gear.Shield).limit,ScrapShields+Count(Gear.Shield));
            Signal(Gear.Shield,Player.Pos);
        }

        void OnHealthLost(int previous)
        {
            Combo=comboTicks=0;
            var med=Def(Gear.Med);
            if(Count(Gear.Med)==0 || InjectorUsed || (float)previous/MaxHp<med.fraction ||
                (float)Player.Hp/MaxHp>=med.fraction || Player.Hp<=0) return;
            InjectorUsed=medicalWave=true;
            Heal(med.heal*Count(Gear.Med));
        }

        void MedicalPulse()
        {
            if(!medicalWave) return;
            medicalWave=false;
            float radius=Def(Gear.Med).radius;
            Dispel(Player.Pos,radius,true);
            Signal(Gear.Med,Player.Pos,radius);
        }

        void ItemTimers()
        {
            var combo=Def(Gear.Combo);
            if(Count(Gear.Combo)>0 && Combo<combo.limit && ++comboTicks>=combo.period*60)
            {
                comboTicks=0;
                Combo++;
                Signal(Gear.Combo,Player.Pos);
            }
            magnetLeft=Countdown(magnetLeft);
            var magnetItem=Def(Gear.Magnet);
            if(Count(Gear.Magnet)>0 && ++magnetTicks>=magnetItem.period*60)
            {
                magnetTicks=0;
                magnetLeft=magnetItem.duration;
                Signal(Gear.Magnet,Player.Pos);
            }
        }

        void PlaceMines(Vec2 from)
        {
            var belt=Def(Gear.Mines);
            Vec2 delta=Player.Pos-from;
            mineTravel+=delta.Length;
            if(mineTravel>=belt.distance)
            {
                mineTravel-=belt.distance;
                for(int i=0;i<Mines.Length;i++)
                    if(Mines[i].Left<=0)
                    {
                        Mines[i]=new Mine { Pos=ClampArena(Player.Pos-delta.Unit*(C.playerRadius+mineTravel),0),Left=belt.duration };
                        break;
                    }
            }
            for(int i=0;i<Mines.Length;i++)
            {
                ref var mine=ref Mines[i];
                if(mine.Left<=0) continue;
                int n=enemies.Query(mine.Pos,maxRadius+Range.bulletRadius,scratch);
                bool hit=false;
                for(int j=0;j<n;j++)
                {
                    ref var e=ref Enemies[scratch[j]];
                    float range=e.Radius+Range.bulletRadius;
                    if(e.Active && (e.Pos-mine.Pos).Sqr<=range*range) { hit=true; break; }
                }
                mine.Left=Countdown(mine.Left);
                if(!hit) continue;
                mine.Left=0;
                float damage=(belt.damage+belt.perWave*WaveNumber)*(1+(Count(Gear.Mines)-1)*belt.extra);
                int targets=enemies.Query(mine.Pos,belt.radius,scratch);
                for(int j=0;j<targets;j++)
                {
                    int id=scratch[j];
                    if((Enemies[id].Pos-mine.Pos).Sqr<=belt.radius*belt.radius) Damage(id,damage);
                }
                Signal(Gear.Mines,mine.Pos,belt.radius);
            }
        }

        bool Deflect(in BulletEntity b)
        {
            var item=Def(Gear.Deflect);
            if(b.Guided || Count(Gear.Deflect)==0 || rng.Value()>=Count(Gear.Deflect)*item.chance) return false;
            int id=Nearest(b.Pos,C.width+C.height);
            Vec2 end=id>=0?Enemies[id].Pos:b.Pos-b.Velocity;
            Launch(ShotKind.Reflected,b.Pos,end,id,1,b.Damage*item.multiplier,
                b.Velocity.Sqr>0?b.Velocity.Length:C.droneSpeed,C.width+C.height,Range.bulletRadius);
            Signal(Gear.Deflect,b.Pos);
            return true;
        }

        void CloakBurst()
        {
            var cloak=Def(Gear.Cloak);
            for(int i=0;i<cloak.count;i++)
            {
                Vec2 dir=Vec2.AtAngle(i*2*MathF.PI/cloak.count);
                Launch(ShotKind.Wisp,Player.Pos,Player.Pos+dir*C.width,-1,1,cloak.damage+WaveNumber*cloak.perWave,
                    C.droneSpeed,C.width+C.height,Range.bulletRadius);
            }
            Signal(Gear.Cloak,Player.Pos);
        }
    }
}
