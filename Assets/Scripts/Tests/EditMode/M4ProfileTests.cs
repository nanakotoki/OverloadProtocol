using System;
using System.IO;
using NUnit.Framework;
using Overload.Core;
using Overload.Presentation;
using UnityEngine;

namespace Overload.Tests
{
    public class M4ProfileTests
    {
        GameDatabase db;
        [OneTimeSetUp] public void Load()=>db=ConfigLoader.Load();

        [Test] public void RoundTripReplacementAndIsolation()
        {
            string folder=Path.Combine(Application.temporaryCachePath,"OP-"+Guid.NewGuid().ToString("N"));
            var io=new SaveManager(folder);
            var p=io.Load();
            p.shards=212;
            p.Buy(db.Meta,0);
            p.progress[6]=14;
            p.guns=5;
            p.modules=3;
            p.enemies=2;
            p.totalKills=19;
            p.Unlock(db);
            io.Write(p);
            Assert.AreEqual(JsonUtility.ToJson(p),JsonUtility.ToJson(new SaveManager(folder).Load()));
            Assert.Zero(Directory.GetFiles(folder,"*.tmp").Length);
            foreach(string bad in new[]{"{bad data}", "{\"schemaVersion\":0}", "{\"schemaVersion\":1,\"levels\":[9]}", "[]", ""})
            {
                File.WriteAllText(io.FilePath,bad);
                Assert.Zero(io.Load().shards);
                Assert.AreEqual(bad,File.ReadAllText(io.Backup));
                Assert.True(io.Backup.EndsWith(".bak"));
                Assert.True(io.Load().Valid());
            }
            Assert.AreEqual(5,Directory.GetFiles(folder,"*.bak").Length);
            foreach(string file in Directory.GetFiles(folder)) File.Delete(file);
            Directory.Delete(folder);
        }

        [Test] public void UpgradeAndResetExcludePilotPurchase()
        {
            var p=new SaveData();
            Assert.False(p.Unlock(db));
            Assert.False(p.Buy(db.Meta,0));
            p.shards=1290;
            Assert.True(p.Unlock(db));
            Assert.False(p.Unlock(db));
            for(int i=0;i<6;i++)
            {
                for(int j=0;j<3;j++) Assert.True(p.Buy(db.Meta,i));
                Assert.False(p.Buy(db.Meta,i));
            }
            Assert.Zero(p.shards);
            var g=new GameSimulation(db,1,profile:p);
            Assert.AreEqual(115,g.MaxHp);
            Assert.AreEqual(50,g.Player.Scrap);
            Assert.That(g.MagnetRadius,Is.EqualTo(252).Within(.01));
            Assert.That(g.ChargeRate,Is.EqualTo(1.4).Within(.001));
            p.Reset(db.Meta);
            p.Reset(db.Meta);
            Assert.AreEqual(1140,p.shards);
            Assert.True(p.Available(3));
        }

        [TestCase(0,80,240,Gun.Arc)]
        [TestCase(1,110,215,Gun.Flak)]
        [TestCase(2,65,265,Gun.Blade)]
        public void StartingKits(int id,int hp,int speed,Gun gun)
        {
            var g=new GameSimulation(db,1,pilot:id);
            Assert.AreEqual(hp,g.Player.Hp);
            Assert.AreEqual(gun,g.Slots[0].Gun);
            g.Step(new PlayerInput { Move=new Vec2(1,0) });
            Assert.That(g.Player.Pos.x,Is.EqualTo(640+speed/60f).Within(.001));
            if(id==0) Assert.AreEqual(1.1f,g.ChargeRate);
        }

        [TestCase(0,10,.60f,20)]
        [TestCase(1,10,.85f,30)]
        [TestCase(3,13,.60f,20)]
        public void DamageProtectionAndWallImpact(int id,int taken,float duration,int impact)
        {
            var g=new GameSimulation(db,1,pilot:id);
            g.Slots[0].Cooldown=100;
            g.Shoot(g.Player.Pos,default,10);
            int i=g.Spawn(Species.Splitter,new Vec2(78,310));
            g.Enemies[i].Respawn=0;
            g.Push(i,new Vec2(-1,0),140,20);
            int hp=g.Enemies[i].Hp;
            g.Step(default);
            Assert.AreEqual(impact,hp-g.Enemies[i].Hp);
            Assert.AreEqual(taken,g.MaxHp-g.Player.Hp);
            Assert.AreEqual(duration,g.Player.Invulnerable);
        }

        [Test] public void PhantomHasTwoSequentialRechargesAndOneHitPerEnemy()
        {
            var g=new GameSimulation(db,1,pilot:2);
            g.Slots[0].Cooldown=100;
            int i=g.Spawn(Species.Splitter,new Vec2(700,340));
            g.Enemies[i].Respawn=0;
            var dash=new PlayerInput { Dash=true,Aim=new Vec2(1,0) };
            g.Step(dash);
            Assert.AreEqual(1,g.DashCharges);
            Assert.That(g.DashCooldown,Is.EqualTo(1.0125f).Within(.001));
            for(int f=0;f<10;f++) g.Step(default);
            Assert.AreEqual(60,g.Enemies[i].Hp);
            g.Step(dash);
            Assert.AreEqual(0,g.DashCharges);
            for(int f=0;f<51;f++) g.Step(default);
            Assert.AreEqual(1,g.DashCharges);
            for(int f=0;f<61;f++) g.Step(default);
            Assert.AreEqual(2,g.DashCharges);
        }

        static void Clear(GameSimulation g)
        {
            for(int f=0;f<4500 && !g.Cleared && g.Player.Hp>0;f++)
                g.Step(new PlayerInput { Move=Vec2.AtAngle(f*.012f), Pulse=true });
            Assert.True(g.Cleared,"W"+g.WaveNumber);
        }
        static void Kit(GameSimulation g)
        {
            g.Equip(0,Gun.Arc,4);
            g.Equip(1,Gun.Prism,4);
            g.Equip(2,Gun.Missile,4);
            g.Equip(3,Gun.Rail,4);
        }

        [Test] public void ExperimentAndMarketStackAndFreeRefreshResets()
        {
            var p=new SaveData();
            var g=new GameSimulation(db,5,pilot:3);
            Assert.AreEqual(5,g.Shop.Length);
            Assert.AreEqual(1,g.Slots[0].Tier);
            Assert.AreEqual(1,Array.FindAll(g.Stacks,x=>x>0).Length);
            Kit(g);
            Clear(g);
            Assert.AreEqual(75,g.BossReward);
            p.levels[2]=3;
            g=new GameSimulation(db,1,pilot:3,profile:p);
            Kit(g);
            for(int wave=1;wave<=2;wave++)
            {
                Clear(g);
                g.ChooseDraft(-1);
                Assert.AreEqual(6,g.Shop.Length);
                Assert.True(g.ToggleLock(5));
                for(int j=0;j<2;j++) { Assert.Zero(g.RefreshCost); Assert.True(g.Refresh()); }
                Assert.AreEqual(10,g.RefreshCost);
                Assert.True(g.ContinueRun());
            }
        }

        [Test] public void QuickCampaignSettlesExactlyOnce()
        {
            var p=new SaveData();
            var g=new GameSimulation(db,1,seed:10,demo:true);
            Kit(g);
            g.AddModule(16);
            g.AddModule(16);
            int n=0;
            foreach(int w in new[]{1,2,4,5,7,10,13,15})
            {
                Assert.AreEqual(w,g.WaveNumber);
                Assert.AreEqual(++n,g.WaveReached);
                if(w==5) Assert.AreEqual(1044,g.BossHp);
                Clear(g);
                g.Achievements.Checkpoint(g,p,w==15);
                if(w==15) break;
                g.ChooseDraft(0);
                if(w==4) g.ChooseProtocol(2);
                g.ContinueRun();
            }
            g.Achievements.Checkpoint(g,p,true);
            Assert.AreEqual(199,p.shards);
            Assert.AreEqual(1,p.progress[0]);
            Assert.AreEqual(1,p.progress[1]);
            Assert.AreEqual(1,p.progress[11]);
            Assert.AreEqual(g.Kills,p.totalKills);
            Assert.True(p.experiment);
            Assert.AreNotEqual(0,p.modules);
            Assert.AreNotEqual(0,p.enemies);
            Assert.AreNotEqual(0,p.guns);
        }

        [TestCase(0,0,20)]
        [TestCase(1,0,17)]
        [TestCase(0,3,25)]
        public void ShockAndBossMultipliers(int pilot,int level,int amount)
        {
            var p=new SaveData();
            p.levels[5]=level;
            var g=new GameSimulation(db,5,pilot:pilot,profile:p);
            g.Equip(0,Gun.Arc,1);
            g.Enemies[0].Respawn=0;
            g.Enemies[0].Pos=new Vec2(840,340);
            g.Enemies[0].Shock=1;
            g.Step(default);
            Assert.AreEqual(amount,g.BossMaxHp-g.BossHp);
        }

        [Test] public void NoHitSetMergeAndPilotAchievements()
        {
            var p=new SaveData();
            for(int id=0;id<4;id++)
            {
                var g=new GameSimulation(db,15,pilot:id);
                Kit(g);
                Clear(g);
                g.Achievements.Checkpoint(g,p,true);
                Assert.AreEqual(1,p.progress[1+id]);
            }
            var run=new GameSimulation(db,5);
            Kit(run);
            Clear(run);
            run.ChooseDraft(-1);
            run.Equip(0,Gun.Arc,3);
            run.Equip(1,Gun.Arc,3);
            Assert.True(run.Merge(0));
            for(int i=0;i<4;i++) run.Equip(i,Gun.Turret,1);
            run.Achievements.Checkpoint(run,p,false);
            Assert.AreEqual(1,p.progress[5]);
            Assert.AreEqual(1,p.progress[8]);
            Assert.AreEqual(1,p.progress[9]);
            Assert.AreEqual(0,p.progress[11]);
        }

        [Test] public void DefeatAndPulseRecord()
        {
            var g=new GameSimulation(db,3);
            var p=new SaveData();
            for(int i=0;i<15;i++) g.Shoot(g.Player.Pos,default);
            g.Player.Energy=100;
            g.Step(new PlayerInput { Pulse=true });
            g.Achievements.Checkpoint(g,p,true);
            Assert.AreEqual(15,p.progress[6]);
            Assert.Zero(p.shards);
            g.Shoot(g.Player.Pos,default,1000);
            g.Step(default);
            g.Achievements.Checkpoint(g,p,true);
            Assert.AreEqual(24,p.shards);
            Assert.False(p.experiment);
        }
    }
}
