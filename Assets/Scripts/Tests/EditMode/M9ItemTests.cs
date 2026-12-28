using System;
using NUnit.Framework;
using Overload.Core;
using Overload.Presentation;

namespace Overload.Tests
{
    public class M9ItemTests
    {
        GameDatabase db;
        [OneTimeSetUp] public void Load()=>db=ConfigLoader.Load();

        GameSimulation Empty(uint seed=1)
        {
            var g=new GameSimulation(db,seed:seed);
            Array.Clear(g.Enemies,0,g.Enemies.Length);
            g.Slots[0].Cooldown=500;
            return g;
        }
        static void Wait(GameSimulation g,int ticks)
        {
            for(int i=0;i<ticks;i++) g.Step(default);
        }
        static void Target(GameSimulation g,Vec2 pos)
        {
            g.Enemies[0]=new EnemyEntity { Pos=pos, Type=Species.Drone,Dummy=true,FireIn=120,
                Hp=1000,MaxHp=1000,Radius=18,Serial=1 };
        }
        GameSimulation Shop(int scrap=200,int pilot=0)
        {
            var g=new GameSimulation(db,1,pilot:pilot,seed:10);
            g.Equip(0,Gun.Arc,4); g.Equip(1,Gun.Prism,4);
            g.Equip(2,Gun.Missile,4); g.Equip(3,Gun.Rail,4);
            for(int i=0;i<4000 && !g.Cleared;i++) g.Step(new PlayerInput{Move=Vec2.AtAngle(i*.012f),Pulse=true});
            Assert.AreEqual(RunPhase.Draft,g.PhaseState);
            g.Player.Scrap=scrap;
            return g;
        }
        [Test] public void TableAndCaps()
        {
            int[] prices={22,22,24,22,38,40,38,40,58,60,56,55,85,85,85,88};
            int[] caps={5,4,5,4,4,3,3,2,2,2,2,1,1,1,1,1};
            Assert.AreEqual(16,db.Items.Length);
            for(int i=0;i<16;i++)
            {
                var g=Empty();
                Assert.AreEqual(prices[i],db.Items[i].price);
                Assert.AreEqual(caps[i],db.Items[i].cap);
                for(int k=0;k<caps[i];k++) Assert.True(g.AddItem((Gear)i));
                Assert.False(g.AddItem((Gear)i));
                Assert.AreEqual(1,g.SlotCount);
            }
        }
        [TestCase(0,4)]
        [TestCase(3,5)]
        public void LockedOffersAndPurchasesWithFullRack(int pilot,int slots)
        {
            var g=Shop(5000,pilot);
            Assert.True(g.ChooseDraft(-1));
            Assert.AreEqual(slots,g.Shop.Length);
            int index=slots-1;
            var offer=g.Shop[index];
            Assert.True(offer.IsItem && g.ToggleLock(index));
            for(int n=0;n<20;n++)
            {
                Assert.True(g.Refresh());
                Assert.AreEqual(offer.Item,g.Shop[index].Item);
                Assert.AreEqual(offer.Cost,g.Shop[index].Cost);
                Assert.GreaterOrEqual(Array.FindAll(g.Shop,o=>o.Available && !o.IsItem).Length,2);
            }
            int before=g.Player.Scrap;
            Assert.True(g.Buy(index));
            Assert.False(g.Buy(index));
            Assert.AreEqual(before-offer.Cost,g.Player.Scrap);
            Assert.AreEqual(4,g.SlotCount);
            Assert.True(g.ContinueRun());
            Assert.AreEqual(1,g.Count(offer.Item));
        }
        [Test] public void LastGunCannotBeSoldToBuyOnlyAnItem()
        {
            var g=Shop(0);
            g.ChooseDraft(-1);
            for(int i=3;i>0;i--) Assert.True(g.Sell(i));
            g.Equip(0,Gun.Arc,1);
            g.Player.Scrap=10;
            for(int i=0;i<3;i++) g.Shop[i]=new Offer { Gun=Gun.Flak,Tier=1,Cost=30 };
            g.Shop[3]=new Offer { IsItem=true,Item=Gear.Coolant,Cost=22 };
            Assert.False(g.Sell(0));
            g.Player.Scrap=30;
            Assert.True(g.Sell(0));
            Assert.False(g.CanBuy(3));
            Assert.True(g.Buy(0));
        }
        [TestCase(200,30)]
        [TestCase(500,60)]
        [TestCase(37,5)]
        public void InterestOncePerShop(int scrap,int interest)
        {
            var g=Shop(scrap);
            g.AddItem(Gear.Interest);
            g.ChooseDraft(-1);
            Assert.AreEqual(scrap+interest,g.Player.Scrap);
            int cost=g.RefreshCost;
            Assert.True(g.Refresh());
            Assert.AreEqual(scrap+interest-cost,g.Player.Scrap);
        }

        [Test] public void TradeoffsAndArmourFloor()
        {
            var g=Empty();
            g.AddItem(Gear.Glass); g.AddItem(Gear.Glass);
            Assert.AreEqual(52,g.MaxHp);
            Assert.AreEqual(52,g.Player.Hp);
            Assert.AreEqual(.50f,g.ItemPower,.0001);
            g.AddItem(Gear.Thruster); g.AddItem(Gear.Coolant); g.AddItem(Gear.Plate);
            g.AddItem(Gear.Lens); g.AddItem(Gear.Claw);
            Assert.AreEqual(64,g.MaxHp);
            Assert.AreEqual(46,g.Player.Hp); // Thruster clamps current HP. Plate raises only the maximum.
            Assert.AreEqual(1.05f,g.MoveRate,.0001);
            Assert.AreEqual(1.14f,g.AttackRate,.0001);
            Assert.AreEqual(.92f*db.Rules.dashCooldown,g.DashCooldown,.0001);
            Assert.AreEqual(1.12f,g.Reach,.0001);
            Assert.AreEqual(.10f,g.CritChance,.0001);
            Assert.AreEqual(1.30f*db.Rules.magnetRadius,g.MagnetRadius,.0001);
            g.Shoot(g.Player.Pos,default,1);
            g.Step(default);
            Assert.AreEqual(45,g.Player.Hp);
            g.Player.Invulnerable=0;
            g.Shoot(g.Player.Pos,default,25);
            g.Step(default);
            Assert.AreEqual(20,g.Player.Hp);
        }

        [Test] public void TravelPlantsMineAndContactDetonatesOnlyOnce()
        {
            var g=Empty();
            g.AddItem(Gear.Mines); g.AddItem(Gear.Mines);
            for(int i=0;i<64;i++) g.Step(new PlayerInput{Move=new Vec2(1,0)});
            Assert.Zero(g.Mines[0].Left);
            g.Step(new PlayerInput{Move=new Vec2(1,0)});
            Assert.Greater(g.Mines[0].Left,9.9f);
            Target(g,g.Mines[0].Pos);
            Wait(g,2);
            Assert.Zero(g.Mines[0].Left);
            Assert.AreEqual(946,g.Enemies[0].Hp);
        }
        [Test] public void ReflectedBulletsProtectAndReturnTripleDamage()
        {
            int reflected=0;
            for(uint seed=1;seed<=100;seed++)
            {
                var g=Empty(seed);
                g.AddItem(Gear.Deflect);
                Target(g,g.Player.Pos+new Vec2(75,0));
                g.Shoot(g.Player.Pos,new Vec2(-400,0),9);
                g.Step(default);
                if(g.Player.Hp<g.MaxHp) continue;
                reflected++;
                Assert.AreEqual(ShotKind.Reflected,g.Shots[0].Kind);
                Assert.Greater(g.Shots[0].Dir.x,0);
                Wait(g,20);
                Assert.AreEqual(973,g.Enemies[0].Hp);
            }
            Assert.That(reflected,Is.InRange(5,35));
        }
        [Test] public void ScrapCountsPiecesAndShieldProtectsCombo()
        {
            var g=Empty(); g.AddItem(Gear.Shield); g.AddItem(Gear.Combo);
            Wait(g,1200);
            Assert.AreEqual(5,g.Combo);
            for(int i=0;i<24;i++) g.Loot[i]=new Scrap {Value=10,Pos=g.Player.Pos};
            g.Step(default);
            Assert.Zero(g.ScrapShields);
            g.Loot[0]=new Scrap {Value=1,Pos=g.Player.Pos};
            g.Step(default);
            Assert.AreEqual(1,g.ScrapShields);
            g.Shoot(g.Player.Pos,default,10);
            g.Step(default);
            Assert.AreEqual(5,g.Combo);
            Assert.Zero(g.ScrapShields);
            g.Player.Invulnerable=0;
            g.Shoot(g.Player.Pos,default,10);
            g.Step(default);
            Assert.Zero(g.Combo);
        }
        [Test] public void FirstCrossingHealsAndDispelsOnce()
        {
            var g=Empty();
            g.AddItem(Gear.Med);
            g.Shoot(g.Player.Pos,default,60);
            g.Shoot(g.Player.Pos+new Vec2(120,0),default,10);
            g.Step(default);
            Assert.AreEqual(55,g.Player.Hp);
            Assert.True(g.InjectorUsed);
            Assert.False(g.Bullets[1].Active);
            g.Player.Invulnerable=0;
            g.Shoot(g.Player.Pos,default,35);
            g.Step(default);
            Assert.AreEqual(20,g.Player.Hp);
        }

        [Test] public void MagnetAndOverclockRespectTheirTimers()
        {
            var g=Empty();
            g.AddItem(Gear.Magnet); g.AddItem(Gear.Battery);
            g.Loot[0]=new Scrap {Pos=new Vec2(1130,400),Value=4};
            Wait(g,719);
            Assert.False(g.Loot[0].Attracted);
            g.Step(default);
            Assert.True(g.MagnetActive && g.Loot[0].Attracted);
            Wait(g,36);
            Assert.False(g.MagnetActive);
            g.Player.Energy=100;
            g.Step(new PlayerInput{Pulse=true});
            Assert.AreEqual(25,g.Player.Energy);
            Assert.AreEqual(2.3f,g.CritMultiplier,.0001);
        }
        [Test] public void CloakLaunchesSixWispsAtEndOfDash()
        {
            var g=Empty();
            g.AddItem(Gear.Cloak);
            g.Step(new PlayerInput{Dash=true});
            Assert.AreEqual(.34f,g.Player.Invulnerable,.001);
            Assert.Zero(g.Shots[0].Left);
            Wait(g,9);
            Assert.AreEqual(6,Array.FindAll(g.Shots,s=>s.Kind==ShotKind.Wisp && s.Left>0 && s.Damage==32).Length);
        }
        [Test] public void ExecutionBonusAppliesToEliteAndWeaknessExpires()
        {
            var g=Empty();
            g.AddItem(Gear.Execution);
            Target(g,g.Player.Pos+new Vec2(88,0));
            g.Enemies[0].Elite=true;
            g.Enemies[0].Vulnerable=1.5f;
            g.Player.Energy=100;
            g.Step(new PlayerInput{Pulse=true});
            Assert.AreEqual(906,g.Enemies[0].Hp);
            Wait(g,91);
            Assert.Zero(g.Enemies[0].Vulnerable);
        }
    }
}
