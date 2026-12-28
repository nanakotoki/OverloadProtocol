using System;

namespace Overload.Core
{
    public sealed partial class GameSimulation
    {
        public RunPhase PhaseState { get; private set; }
        public readonly int[] Stacks=new int[20];
        public readonly int[] Draft=new int[3];
        public readonly Offer[] Shop;
        public int ProtocolIndex { get; private set; }
        public int MaxHp { get; private set; }
        public int NanoShield { get; private set; }
        public int NextWave => Demo && WaveReached<WaveCount ? Data.Meta.route[WaveReached]:WaveNumber+1;
        public bool LastWave => NextWave>Data.Waves.Length;
        public float EnemyScale { get; private set; }=1;
        public float EliteScale { get; private set; }=1;
        public float PulseRadius => C.pulseRadius+extraRadius;
        public int RefreshCost => free>0 ? 0 : C.refreshBase+extraFee+paid*C.refreshStep;
        int free,paid,extraFee;
        float extraRadius, dashReduction, nextEnemy=1,nextElite=1;
        ModuleDef Mod(int id) => Data.Modules[id];
        int Pick(int length) => (int)(rng.Next()%(uint)length);
        void Heal(int amount) => Player.Hp=Math.Min(MaxHp,Player.Hp+amount);

        public bool AddModule(int id)
        {
            if((uint)id>=Stacks.Length || Stacks[id]>=Mod(id).cap) return false;
            Stacks[id]++;
            Achievements.Modules|=1<<id;
            if(id==16) MaxHp+=(int)Mod(id).a;
            return true;
        }

        bool Matches(int id) => Mod(id).style<4 && Tags[Mod(id).style]>0;
        int RandomModule(int mode=0,int exclude=-1,int second=-1,bool preview=false)
        {
            // 0 unrestricted, 1 on-tag, 2 copy, 3 sell. Preview must not consume RNG.
            int found=-1,count=0;
            for(int i=0;i<Stacks.Length;i++)
            {
                if(i==exclude || i==second) continue;
                if(mode!=3 && Stacks[i]>=Mod(i).cap) continue;
                if(mode==1 && !Matches(i) || mode>=2 && Stacks[i]==0) continue;
                if(mode==3 && i==16 && MaxHp<=Mod(16).a) continue;
                if(preview) return i;
                if(Pick(++count)==0) found=i;
            }
            return found;
        }

        void FinishWave()
        {
            Heal((int)Mod(16).b*Stacks[16]);
            for(int i=0;i<Loot.Length;i++)
            {
                if(Loot[i].Attracted && Loot[i].Value>0) PickupScrap(Loot[i].Value);
                Loot[i]=default;
            }
            if(LastWave) { PhaseState=RunPhase.Complete; return; }
            Draft[0]=RandomModule();
            Draft[1]=RandomModule(exclude:Draft[0]);
            Draft[2]=RandomModule(exclude:Draft[0],second:Draft[1]);
            PhaseState=RunPhase.Draft;
            if(Draft[0]<0) ChooseDraft(-1);
        }

        public bool ChooseDraft(int index)
        {
            if(PhaseState!=RunPhase.Draft || index< -1 || index>=3) return false;
            if(index>=0 && !AddModule(Draft[index])) return false;
            if(WaveNumber==4 || WaveNumber==8 || WaveNumber==12)
            {
                PhaseState=RunPhase.Protocol;
                ProtocolIndex=Pick(Data.Protocols.Length);
            }
            else OpenShop();
            return true;
        }

        int Candidate(int mode,bool preview)
        {
            int found=-1,count=0;
            for(int i=0;i<SlotCount;i++)
            {
                if(mode==0 && Slots[i].Tier!=2 || mode==1 && Slots[i].Tier>=4) continue;
                if(preview) return i;
                if(Pick(++count)==0) found=i;
            }
            return found;
        }

        public bool CanChoose(int choice)
        {
            if(PhaseState!=RunPhase.Protocol || (uint)choice>2) return false;
            if(choice==2) return true;
            var v=Data.Protocols[ProtocolIndex].values;
            bool a=choice==0;
            switch(ProtocolIndex)
            {
                case 0: return a ? SlotCount<4 || Candidate(0,true)>=0 :
                    Player.Scrap>=v[1] && RandomModule(1,preview:true)>=0;
                case 1:
                    int spare=0;
                    for(int i=0;i<Stacks.Length;i++) spare+=Mod(i).cap-Stacks[i];
                    return a ? (SlotCount>1 || SlotCount==1 && Player.Scrap>=Data.Rifle.price[0]) && spare>=v[0] : Player.Scrap>=v[1] && Candidate(1,true)>=0;
                case 2: return !a || MaxHp>v[0];
                case 4: return (!a || Player.Scrap>=v[0]) && RandomModule(a?2:3,preview:true)>=0;
                case 5: return !a || Player.Scrap>=v[0];
                default: return true;
            }
        }

        public bool ChooseProtocol(int choice)
        {
            if(!CanChoose(choice)) return false;
            var v=Data.Protocols[ProtocolIndex].values;
            int a=(int)v[0], b=(int)v[1], c=(int)v[2];
            float factor=1;
            switch(ProtocolIndex*3+choice)
            {
                case 0:
                    var gun=SlotCount==4 ? Slots[Candidate(0,false)].Gun : (Gun)Pick(Data.Weapons.Length);
                    Player.Hp=Math.Max(1,Player.Hp-(int)MathF.Ceiling(Player.Hp*v[0]));
                    Receive(gun,2,true);
                    break;
                case 1: Player.Scrap-=b; AddModule(RandomModule(1)); break;
                case 2: Heal(c); break;
                case 3:
                    int lowest=0;
                    for(int j=1;j<SlotCount;j++) if(Slots[j].Tier<Slots[lowest].Tier) lowest=j;
                    RemoveSlot(lowest);
                    for(int j=0;j<a;j++) AddModule(RandomModule());
                    break;
                case 4:
                    Player.Scrap-=b;
                    Upgrade(Candidate(1,false),false);
                    break;
                case 5: Player.Scrap+=Income(c); break;
                case 6:
                    MaxHp-=a;
                    Player.Hp=Math.Min(Player.Hp,MaxHp);
                    Player.GlobalBonus+=v[3];
                    break;
                case 7: dashReduction+=v[1]; extraFee+=(int)v[4]; break;
                case 8: NanoShield++; Heal(c); break;
                case 9: Player.Scrap+=Income(a); nextEnemy=1+v[3]; break;
                case 10: factor=v[1]; break;
                case 11: Heal((int)MathF.Round(MaxHp*v[2])); break;
                case 12: Player.Scrap-=a; AddModule(RandomModule(2)); break;
                case 13:
                    int id=RandomModule(3);
                    Stacks[id]--;
                    if(id==16)
                    {
                        MaxHp-=(int)Mod(id).a;
                        Player.Hp=Math.Min(MaxHp,Player.Hp);
                    }
                    Player.Scrap+=Income(b);
                    break;
                case 14: Player.Scrap+=Income(c); free++; break;
                case 15: Player.Scrap-=a; nextElite=1-v[3]; break;
                case 16: extraRadius+=b; break;
                case 17: MaxHp+=c; Heal(c); break;
            }
            OpenShop(factor);
            return true;
        }

        void OpenShop(float factor=1)
        {
            EnterShop();
            PhaseState=RunPhase.Shop;
            paid=0;
            free+=freeRefresh;
            RollShop(factor);
            if(SlotCount==0 && !AffordableAfter(0))
            {
                // A voluntary sacrifice may remove the last weapon. Keep the shop recoverable.
                int fallback=0;
                for(int i=0;i<Shop.Length-1;i++) if(!Shop[i].Locked) { fallback=i; break; }
                Shop[fallback]=new Offer { Gun=Gun.Arc,Tier=1,Cost=Data.Rifle.price[0] };
            }
        }
        public int BaseCost(Offer o)=>o.IsItem?Def(o.Item).price:Data.Weapons[(int)o.Gun].price[o.Tier-1];
        SeededRng itemRng;
        Gear RollItem()
        {
            int count=0;
            for(int i=0;i<Items.Length;i++) if(CanAddItem((Gear)i)) count++;
            if(count==0) return (Gear)(itemRng.Next()%(uint)Items.Length);
            int choice=(int)(itemRng.Next()%(uint)count);
            for(int i=0;i<Items.Length;i++) if(CanAddItem((Gear)i) && choice--==0) return (Gear)i;
            throw new InvalidOperationException("Item pool");
        }
        void RollShop(float factor)
        {
            var weights=C.tierWeights;
            for(int i=0;i<Shop.Length;i++)
            {
                if(Shop[i].Locked)
                {
                    if(factor<1) Shop[i].Cost=(int)MathF.Ceiling(BaseCost(Shop[i])*factor);
                    continue;
                }
                // Preserve the original gun rolls, even in the slot replaced by a tactical offer.
                // Browsing items must not perturb the campaign RNG for identical inputs.
                var gun=(Gun)Pick(Data.Weapons.Length);
                int roll=Pick(weights[0]+weights[1]+weights[2]);
                if(i==Shop.Length-1)
                {
                    Gear item=RollItem();
                    Shop[i]=new Offer { IsItem=true,Item=item,Cost=(int)MathF.Ceiling(Def(item).price*factor) };
                    continue;
                }
                int tier=roll<weights[0]?1:roll<weights[0]+weights[1]?2:3;
                Shop[i]=new Offer { Gun=gun,Tier=tier,
                    Cost=(int)MathF.Ceiling(Data.Weapons[(int)gun].price[tier-1]*factor) };
            }
        }
        public bool Refresh()
        {
            if(PhaseState!=RunPhase.Shop || SlotCount==0 || Player.Scrap<RefreshCost) return false;
            Player.Scrap-=RefreshCost;
            if(free>0) free--; else paid++;
            RollShop(1);
            return true;
        }
        public bool ToggleLock(int index)
        {
            if(PhaseState!=RunPhase.Shop || (uint)index>=Shop.Length || !Shop[index].Available) return false;
            Shop[index].Locked=!Shop[index].Locked;
            return true;
        }
        public int Match(Gun gun,int tier,int except=-1)
        {
            if(tier>=4) return -1;
            for(int i=0;i<SlotCount;i++)
                if(i!=except && Slots[i].Gun==gun && Slots[i].Tier==tier) return i;
            return -1;
        }
        public int SalePrice(int slot)
        {
            var s=Slots[slot];
            var prices=Data.Weapons[(int)s.Gun].price;
            return (int)((s.Tier==4?prices[2]*2:prices[s.Tier-1])*C.sellFraction);
        }
        void RemoveSlot(int slot)
        {
            for(int i=slot;i<SlotCount-1;i++) Slots[i]=Slots[i+1];
            Slots[--SlotCount]=default;
            Recount();
        }
        bool AffordableAfter(int amount)
        {
            foreach(var o in Shop) if(o.Available && !o.IsItem && o.Cost<=Player.Scrap+amount) return true;
            return false;
        }
        public bool Sell(int slot)
        {
            if(PhaseState!=RunPhase.Shop || (uint)slot>=SlotCount) return false;
            if(SlotCount==1 && !AffordableAfter(SalePrice(slot))) return false;
            Player.Scrap+=SalePrice(slot);
            RemoveSlot(slot);
            return true;
        }
        void Upgrade(int slot,bool merged=true,int other=-1)
        {
            var s=Slots[slot];
            if(other>=0)
            {
                s.TotalDamageDealt+=Slots[other].TotalDamageDealt;
                s.TotalKills+=Slots[other].TotalKills;
            }
            Slots[slot]=s.ResetTimers(s.Tier+1);
            if(merged && s.Tier==3) Achievements.Record(5);
            Events.Push(new CombatEvent { Kind=EventKind.WeaponMerged, Gun=s.Gun, Tier=s.Tier+1, Pos=Player.Pos });
        }
        public bool Merge(int slot)
        {
            if(PhaseState!=RunPhase.Shop || (uint)slot>=SlotCount) return false;
            var s=Slots[slot];
            int other=Match(s.Gun,s.Tier,slot);
            if(other<0) return false;
            Upgrade(slot,other:other);
            RemoveSlot(other);
            return true;
        }
        void Receive(Gun gun,int tier,bool auto)
        {
            int match=Match(gun,tier);
            if(match<0 || (!auto && SlotCount<4)) { Equip(SlotCount,gun,tier); return; }
            Upgrade(match);
            while(++tier<4)
            {
                int other=Match(gun,tier,match);
                if(other<0) break;
                Upgrade(match,other:other);
                RemoveSlot(other);
                if(other<match) match--;
            }
        }
        public bool CanBuy(int index)
        {
            if(PhaseState!=RunPhase.Shop || (uint)index>=Shop.Length) return false;
            var offer=Shop[index];
            if(!offer.Available || Player.Scrap<offer.Cost) return false;
            if(offer.IsItem) return CanAddItem(offer.Item) && (SlotCount>0 || AffordableAfter(-offer.Cost));
            return SlotCount<4 || Match(offer.Gun,offer.Tier)>=0;
        }
        public bool Buy(int index,bool auto=true)
        {
            if(!CanBuy(index)) return false;
            var offer=Shop[index];
            if(offer.IsItem)
            {
                if(!AddItem(offer.Item)) return false;
                Signal(offer.Item,Player.Pos);
            }
            else Receive(offer.Gun,offer.Tier,auto);
            Player.Scrap-=offer.Cost;
            Shop[index]=default;
            return true;
        }

        public bool ContinueRun()
        {
            if(PhaseState!=RunPhase.Shop || LastWave || SlotCount==0) return false;
            WaveNumber=NextWave;
            free=0;
            DashCharges=Pilot.dashes;
            EnemyScale=nextEnemy; EliteScale=nextElite;
            nextEnemy=nextElite=1;
            Remaining=Data.Waves[WaveNumber-1].duration;
            nextSpawn=Time=extension=droneTime=0;
            Array.Clear(Mines,0,Mines.Length);
            InjectorUsed=medicalWave=false;
            magnetLeft=0;
            Array.Clear(Enemies,0,Capacity);
            Array.Clear(Bullets,0,Bullets.Length);
            Array.Clear(Shots,0,Shots.Length);
            Array.Clear(Fields,0,Fields.Length);
            for(int i=0;i<SlotCount;i++) Slots[i]=Slots[i].ResetTimers(Slots[i].Tier);
            Player.Pos=new Vec2(640,340);
            Player.DashLeft=Player.Cooldown=Player.Invulnerable=Player.Overclock=Player.Flash=0;
            Cleared=false;
            PrepareArena();
            PhaseState=RunPhase.Playing;
            return true;
        }
    }
}
