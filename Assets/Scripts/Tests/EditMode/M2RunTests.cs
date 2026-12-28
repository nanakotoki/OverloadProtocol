using System;
using NUnit.Framework;
using Overload.Core;
using Overload.Presentation;

namespace Overload.Tests
{
    public class M2RunTests
    {
        GameDatabase db;
        [OneTimeSetUp] public void Load() => db=ConfigLoader.Load();

        GameSimulation Run(int wave=1,uint seed=10)
        {
            var g=new GameSimulation(db,wave,seed:seed);
            g.Equip(0,Gun.Arc,4);
            g.Equip(1,Gun.Prism,4);
            g.Equip(2,Gun.Missile,4);
            g.Equip(3,Gun.Rail,4);
            return g;
        }
        static void Clear(GameSimulation g)
        {
            for(int f=0;f<4500 && !g.Cleared && g.Player.Hp>0;f++)
                g.Step(new PlayerInput { Move=Vec2.AtAngle(f*.012f), Pulse=true });
            Assert.AreEqual(RunPhase.Draft,g.PhaseState,"W"+g.WaveNumber);
            Assert.AreEqual(3,g.Draft.Length);
            Assert.AreNotEqual(g.Draft[0],g.Draft[1]);
            Assert.AreNotEqual(g.Draft[0],g.Draft[2]);
            Assert.AreNotEqual(g.Draft[1],g.Draft[2]);
        }

        [Test] public void FirstBossRetainsLoadoutScrapModulesAndLocks()
        {
            var g=Run();
            foreach(int wave in new[]{1,2,3,4,5,6})
            {
                Assert.AreEqual(wave,g.WaveNumber);
                Clear(g);
                int id=g.Draft[0], before=g.Stacks[id];
                Assert.True(g.ChooseDraft(0));
                Assert.AreEqual(before+1,g.Stacks[id]);
                Assert.False(g.ChooseDraft(0));
                if(wave==4)
                {
                    Assert.AreEqual(RunPhase.Protocol,g.PhaseState);
                    Assert.True(g.ChooseProtocol(2));
                    Assert.False(g.ChooseProtocol(2));
                }
                Assert.AreEqual(RunPhase.Shop,g.PhaseState);
                if(wave==1) Assert.True(g.ToggleLock(0));
                Assert.IsTrue(g.Shop[0].Locked);
                int scrap=g.Player.Scrap;
                Assert.True(g.ContinueRun());
                Assert.False(g.ContinueRun());
                Assert.AreEqual(scrap,g.Player.Scrap);
                Assert.AreEqual(4,g.SlotCount);
                Assert.AreEqual(4,g.Slots[0].Tier);
                Assert.AreEqual(before+1,g.Stacks[id]);
            }
        }

        [Test] public void FullSlotsCascadeT1ToT4AndRejectSecondPurchase()
        {
            var g=Run();
            Clear(g);
            g.ChooseDraft(0);
            g.Equip(0,Gun.Arc,3);
            g.Equip(1,Gun.Arc,2);
            g.Equip(2,Gun.Arc,1);
            g.Shop[0]=new Offer { Gun=Gun.Arc,Tier=1,Cost=30 };
            g.Shop[1]=new Offer { Gun=Gun.Flak,Tier=1,Cost=30 };
            g.Player.Scrap=30;
            Assert.False(g.Buy(1));
            Assert.True(g.Buy(0,false));
            Assert.AreEqual(0,g.Player.Scrap);
            Assert.False(g.Buy(0));
            Assert.AreEqual(2,g.SlotCount);
            Assert.AreEqual(Gun.Arc,g.Slots[0].Gun);
            Assert.AreEqual(4,g.Slots[0].Tier);
            Assert.AreEqual(2,g.Tags[0]);
            Assert.AreEqual(1,g.Tags[3]);
        }

        [Test] public void LockRefreshSaleManualMergeAndInsufficientFunds()
        {
            var g=Run();
            Clear(g);
            g.ChooseDraft(-1);
            g.Player.Scrap=0;
            Assert.False(g.Refresh());
            Assert.IsTrue(g.Sell(3));
            Assert.IsTrue(g.ToggleLock(0));
            var old=g.Shop[0];
            Assert.AreEqual(10,g.RefreshCost);
            Assert.True(g.Refresh());
            Assert.AreEqual(15,g.RefreshCost);
            Assert.AreEqual(old,g.Shop[0]);
            g.Equip(0,Gun.Saw,2);
            g.Shop[1]=new Offer { Gun=Gun.Saw,Tier=2,Cost=75 };
            Assert.True(g.Buy(1,false));
            Assert.AreEqual(4,g.SlotCount);
            Assert.True(g.Merge(0));
            Assert.AreEqual(3,g.SlotCount);
            Assert.AreEqual(3,g.Slots[0].Tier);
            Assert.False(g.Merge(0));
        }

        [Test] public void AllSixProtocolsHaveThreeExecutableSingleUseChoices()
        {
            var seeds=new uint[6];
            for(uint seed=1;seed<100 && Array.IndexOf(seeds,0u)>=0;seed++)
            {
                var g=Run(4,seed);
                Clear(g);
                g.ChooseDraft(-1);
                seeds[g.ProtocolIndex]=seed;
            }
            for(int n=0;n<6;n++)
            for(int k=0;k<3;k++)
            {
                Assert.AreNotEqual(0,seeds[n]);
                var g=Run(4,seeds[n]);
                Clear(g);
                g.ChooseDraft(-1);
                g.Player.Scrap=100;
                g.Player.Hp=40;
                g.Equip(0,Gun.Arc,2);
                g.AddModule(0);
                Assert.True(g.ChooseProtocol(k),n+"/"+k);
                Assert.AreEqual(RunPhase.Shop,g.PhaseState);
                Assert.False(g.ChooseProtocol(k));
                if(n==0 && k==0) Assert.AreEqual(30,g.Player.Hp);
                if(n==1 && k==0) Assert.AreEqual(3,g.SlotCount);
                if(n==2 && k==1) Assert.AreEqual(15,g.RefreshCost);
                if(n==3 && k==1)
                    foreach(var o in g.Shop)
                        Assert.AreEqual(((o.IsItem?db.Items[(int)o.Item].price:db.Weapons[(int)o.Gun].price[o.Tier-1])+1)/2,o.Cost);
                if(n==4 && k==2) Assert.AreEqual(0,g.RefreshCost);
                if(n==5 && k==1) Assert.AreEqual(340,g.PulseRadius);
                g.ContinueRun();
                if(n==3 && k==0) Assert.That(g.EnemyScale,Is.EqualTo(1.2f));
                if(n==5 && k==0)
                {
                    Assert.That(g.EliteScale,Is.EqualTo(.85f));
                    Assert.AreEqual(1232,g.BossMaxHp);
                }
            }
        }

        [Test] public void ModuleCapsCooldownPulseHealingInvulnerabilityAndMark()
        {
            var g=new GameSimulation(db);
            for(int i=0;i<20;i++)
            {
                for(int n=0;n<db.Modules[i].cap;n++) Assert.True(g.AddModule(i));
                Assert.False(g.AddModule(i));
            }
            Assert.AreEqual(130,g.MaxHp);
            Assert.That(g.DashCooldown,Is.EqualTo(.81f).Within(.001));
            Assert.That(g.Reach,Is.EqualTo(1.5f).Within(.001));
            g.Player.Hp=30;
            g.Player.Energy=100;
            for(int i=0;i<16;i++) g.Shoot(g.Player.Pos,default);
            g.Step(new PlayerInput { Pulse=true });
            Assert.AreEqual(50,g.Player.Hp);
            Assert.AreEqual(8,g.Player.Overclock);
            Assert.That(g.CritChance,Is.EqualTo(.6f).Within(.001));
            for(int i=0;i<120;i++) g.Step(default);
            Assert.Greater(g.Kills,0);
        }

        [Test] public void DashWallAndSlashDamageEnemiesAndNanoShieldBlocksAHit()
        {
            var g=new GameSimulation(db);
            g.Slots[0].Cooldown=100;
            g.AddModule(2);
            g.AddModule(8);
            g.AddModule(16);
            g.Enemies[0].Respawn=0;
            g.Enemies[0].Hp=500;
            g.Step(new PlayerInput { Dash=true, Aim=new Vec2(1,0) });
            for(int i=0;i<15;i++) g.Step(default);
            Assert.AreEqual(442,g.Enemies[0].Hp);
            Array.Clear(g.Enemies,0,g.Enemies.Length);
            Array.Clear(g.Bullets,0,g.Bullets.Length);
            for(int i=0;i<905;i++) g.Step(default);
            Assert.AreEqual(1,g.NanoShield);
            g.Shoot(g.Player.Pos,default);
            g.Step(default);
            Assert.AreEqual(80,g.Player.Hp);
            Assert.AreEqual(0,g.NanoShield);
        }

        [Test] public void MarkAmplifiesFollowupAndSplitHitsSideTarget()
        {
            var g=new GameSimulation(db);
            Array.Clear(g.Enemies,0,g.Enemies.Length);
            g.Equip(0,Gun.Prism,1);
            g.AddModule(12);
            g.AddModule(14);
            int primary=g.Spawn(Species.Drone,new Vec2(600,340));
            int flank=g.Spawn(Species.Drone,new Vec2(687,390));
            g.Enemies[primary].Respawn=g.Enemies[flank].Respawn=0;
            g.Step(default);
            Assert.AreEqual(55,g.Enemies[primary].Hp);
            Assert.AreEqual(3,g.Enemies[primary].Mark);
            Assert.AreEqual(60,g.Enemies[flank].Hp);
            for(int i=0;i<12;i++) g.Step(default);
            Assert.LessOrEqual(g.Enemies[primary].Hp,44);
        }

        [Test] public void PulseClearsTurretAreaAndEmergencyDischargesOnDamage()
        {
            var g=new GameSimulation(db);
            Array.Clear(g.Enemies,0,g.Enemies.Length);
            g.AddModule(13);
            g.AddModule(18);
            g.Fields[0]=new Field { Kind=FieldKind.Turret,Left=2,Pos=new Vec2(960,360) };
            g.Shoot(new Vec2(950,360),default);
            g.Shoot(new Vec2(780,340),default);
            g.Player.Energy=100;
            g.Step(new PlayerInput { Pulse=true });
            Assert.IsFalse(g.Bullets[0].Active);
            Assert.IsTrue(g.Bullets[1].Active);
            g.Shoot(g.Player.Pos,default);
            g.Shoot(g.Player.Pos+new Vec2(0,80),default);
            g.Step(default);
            Assert.IsFalse(g.Bullets[3].Active);
            Assert.AreEqual(69,g.Player.Hp);
        }

        [Test] public void ExplosionChildrenStopAfterOneGeneration()
        {
            var g=new GameSimulation(db);
            g.AddModule(4);
            g.Equip(0,Gun.Missile,1);
            g.Enemies[0].Respawn=0;
            for(int f=0;f<15;f++) g.Step(default);
            Assert.AreEqual(4,Array.FindAll(g.Fields,f=>f.Left>0 && f.Kind==FieldKind.Cluster).Length);
            for(int f=0;f<35;f++) g.Step(default);
            Assert.IsFalse(Array.Exists(g.Fields,f=>f.Left>0));
        }

        [Test] public void ExecuteThenShockNovaChainsAcrossNearbyTargets()
        {
            var g=new GameSimulation(db);
            Array.Clear(g.Enemies,0,g.Enemies.Length);
            g.AddModule(1);
            g.AddModule(19);
            int first=g.Spawn(Species.Drone,new Vec2(600,340));
            int other=g.Spawn(Species.Drone,new Vec2(670,340));
            g.Enemies[first].Respawn=g.Enemies[other].Respawn=0;
            g.Enemies[first].Hp=20;
            g.Step(default);
            // Bounce for 11 plus a shocked nova for 43 leaves 10/64, below the 18% threshold.
            Assert.AreEqual(2,g.Kills);
            int executes=0;
            while(g.Events.TryPop(out var e)) if(e.Execute) executes++;
            Assert.AreEqual(2,executes);
        }
    }
}
