using System;

namespace Overload.Core
{
    public sealed partial class GameSimulation
    {
        void AdvanceWave()
        {
            if(Remaining<=0) return;
            var w=Data.Waves[WaveNumber-1];
            Remaining=Countdown(Remaining);
            if((nextSpawn-=Tick)>TimerEpsilon) return;
            nextSpawn+=w.interval;
            int amount=w.min+(int)(rng.Next()%(uint)(1+w.max-w.min));
            int total=0;
            foreach(int weight in w.weights) total+=weight;
            for(int n=0;n<amount;n++)
            {
                int type=Practice;
                if(type<0)
                {
                    int roll=(int)(rng.Next()%(uint)total);
                    type=0;
                    while((roll-=w.weights[type])>=0) type++;
                }
                float r=regularRadius;
                float x=C.left+r+rng.Value()*(C.right-C.left-2*r);
                float y=C.bottom+r+rng.Value()*(C.top-C.bottom-2*r);
                switch(rng.Next()%4)
                {
                    case 0: x=C.left+r; break;
                    case 1: x=C.right-r; break;
                    case 2: y=C.top-r; break;
                    default: y=C.bottom+r; break;
                }
                Spawn((Species)type,new Vec2(x,y));
            }
        }

        public int Spawn(Species type,Vec2 pos,bool mini=false)
        {
            var d=Data.Enemies[(int)type];
            var parent=Data.Enemies[(int)Species.Splitter];
            // Keep the original boss indices stable even if summoned splitters die later.
            int reserved=BossWave && type<Species.Drill ? (BossType==Species.Twins?2:1):0;
            for(int i=reserved;i<Capacity;i++)
            {
                if(Enemies[i].Hp>0) continue;
                float radius=mini ? d.radius*.65f : d.radius;
                Achievements.Enemies|=1<<(int)type;
                bool boss=type>=Species.Drill;
                float raw=boss?d.hp*EnemyScale*EliteScale:mini?parent.miniHp:d.hp*(1+Data.HpGrowth*(WaveNumber-1))*EnemyScale;
                int hp=(int)MathF.Round(raw*(Demo?Data.Meta.demoHp:1));
                Enemies[i]=new EnemyEntity { Type=type, Serial=++serial, Pos=ClampArena(pos,radius),
                    Hp=hp, MaxHp=hp, Mini=mini, Radius=radius, Respawn=C.spawnWarning,
                    FireIn=Math.Max(0,d.interval-d.warning), Drop=mini ? parent.miniScrap : d.scrap };
                for(int j=0;j<4;j++) sawTimers[j,i]=0;
                return i;
            }
            return -1;
        }

        void Drop(Vec2 pos,int value)
        {
            if(value<=0) return;
            float exact=value*(1+Pilot.scrapBonus)*(1+Data.Waves[WaveNumber-1].scrapBonus)*(1+Stacks[17]*Mod(17).b)*(1+Count(Gear.Claw)*Def(Gear.Claw).scrap);
            value=(int)exact+(rng.Value()<exact-(int)exact?1:0);
            for(int i=0;i<Loot.Length;i++)
            {
                if(Loot[i].Value!=0) continue;
                Loot[i]=new Scrap { Pos=pos, Value=value };
                return;
            }
            Loot[0].Value+=value;
        }

        void Collect()
        {
            for(int i=0;i<Loot.Length;i++)
            {
                ref var item=ref Loot[i];
                if(item.Value==0) continue;
                Vec2 delta=Player.Pos-item.Pos;
                float reach=MagnetRadius;
                if(!item.Attracted && (MagnetActive || delta.Sqr<=reach*reach))
                {
                    item.Attracted=true;
                    Trigger(17,item.Pos,Player.Pos);
                }
                if(!item.Attracted) continue;
                if(delta.Length>C.playerRadius)
                {
                    item.Pos+=delta.Unit*(C.magnetSpeed*Tick);
                    continue;
                }
                PickupScrap(item.Value);
                Events.Push(new CombatEvent { Kind=EventKind.ScrapPickedUp, Pos=item.Pos, Amount=item.Value });
                item=default;
            }
        }
    }
}
