using System;
using NUnit.Framework;
using Overload.Core;
using Overload.Presentation;

namespace Overload.Tests
{
    public class M1CombatTests
    {
        GameSimulation sim;
        GameDatabase db;

        [OneTimeSetUp] public void Load() => db=ConfigLoader.Load();
        [SetUp] public void Empty()
        {
            sim=new GameSimulation(db);
            Array.Clear(sim.Enemies,0,sim.Enemies.Length);
            sim.Equip(0,Gun.Turret,1);
            sim.Slots[0].Cooldown=100;
        }

        int Target(Species type,float x,float y=340,int hp=1000)
        {
            int id=sim.Spawn(type,new Vec2(x,y));
            sim.Enemies[id].Respawn=0;
            sim.Enemies[id].Hp=sim.Enemies[id].MaxHp=hp;
            return id;
        }
        void Step(int n=1)
        {
            for(int i=0;i<n;i++) sim.Step(default);
        }

        [Test] public void DamageZonesCritCapAndShieldOverflow()
        {
            Assert.AreEqual(706,DamagePipeline.Compute(100,1.4f,.2f,.2f,1.8f,2));
            Assert.IsFalse(DamagePipeline.Roll(2,.85f,.85f));
            Assert.IsTrue(DamagePipeline.Roll(2,.849f,.85f));
            Assert.IsFalse(DamagePipeline.Roll(-1,0,.85f));
            var e=new EnemyEntity { Hp=50,Shield=20 };
            Assert.AreEqual(15,DamagePipeline.Absorb(ref e,15));
            Assert.AreEqual(50,e.Hp);
            Assert.AreEqual(5,DamagePipeline.Absorb(ref e,14));
            Assert.AreEqual(41,e.Hp);
        }

        [Test] public void WallUsesNormalSpeedBonusAndCooldown()
        {
            int id=Target(Species.Swarmer,1209);
            sim.Equip(0,Gun.Flak,1);
            sim.Equip(1,Gun.Mortar,1);
            sim.Push(id,new Vec2(1,0),45,20);
            Step();
            Assert.AreEqual(974,sim.Enemies[id].Hp);
            sim.Push(id,new Vec2(1,0),45,20);
            Step(23);
            Assert.AreEqual(1,sim.WallHits);
            sim.Enemies[id].Pos=new Vec2(1211,340); // isolate impact speed after pursuit
            sim.Push(id,new Vec2(1,0),30,20);
            Step();
            Assert.AreEqual(1,sim.WallHits);
            sim.Push(id,new Vec2(1,0),45,20);
            Step();
            Assert.AreEqual(2,sim.WallHits);
        }

        [Test] public void BladeOnlyClearsFrontArcAndT4LaunchesWave()
        {
            sim.Equip(0,Gun.Blade,4);
            int id=Target(Species.Swarmer,560);
            sim.Shoot(new Vec2(560,350),default);
            sim.Shoot(new Vec2(400,340),default);
            sim.Shoot(new Vec2(630,340),default);
            Step();
            Assert.AreEqual(880,sim.Enemies[id].Hp);
            Assert.IsFalse(sim.Bullets[0].Active);
            Assert.IsTrue(sim.Bullets[1].Active && sim.Bullets[2].Active);
            Assert.IsTrue(Array.Exists(sim.Shots,s=>s.Kind==ShotKind.Wave && s.Left>0));
        }

        [Test] public void MortarPullsBeforeTimedExplosion()
        {
            sim.Equip(0,Gun.Mortar,4);
            int a=Target(Species.Drone,650,300);
            int b=Target(Species.Drone,650,380);
            Step(24);
            float gap=(sim.Enemies[a].Pos-sim.Enemies[b].Pos).Length;
            Assert.Less(gap,50);
            Assert.That(sim.Enemies[a].Hp,Is.InRange(960,999));
            Step(37);
            Assert.Less(sim.Enemies[a].Hp,850);
        }

        [Test] public void ShieldGeneratorProtectsAtMostThreeAllies()
        {
            int id=Target(Species.Shielder,650);
            sim.Enemies[id].FireIn=0;
            for(int i=0;i<5;i++) Target(Species.Swarmer,660+i*15);
            Step();
            Assert.AreEqual(3,Array.FindAll(sim.Enemies,e=>e.Shield==400).Length);
            Assert.Zero(sim.Enemies[id].Shield);
        }

        [Test] public void BomberCanBePushedBackIntoAllies()
        {
            int id=Target(Species.Bomber,570);
            int other=Target(Species.Drone,725);
            Step();
            Assert.AreEqual(.9f,sim.Enemies[id].Warning);
            sim.Push(id,new Vec2(1,0),140,20);
            Step(54);
            Assert.IsFalse(sim.Enemies[id].Active);
            Assert.AreEqual(978,sim.Enemies[other].Hp);
            Assert.AreEqual(80,sim.Player.Hp);
        }

        [Test] public void SplitterMakesThreeTelegraphedChildrenAndMagneticScrap()
        {
            sim.Equip(0,Gun.Arc,1);
            Target(Species.Splitter,540,340,1);
            Step();
            Assert.AreEqual(3,Array.FindAll(sim.Enemies,e=>e.Mini && e.Hp==14 && e.Respawn>0).Length);
            Step(10);
            Assert.AreEqual(10,sim.Player.Scrap);
        }

        [Test] public void DualTagsActivateBothFourSetsAndCompanion()
        {
            for(int i=0;i<4;i++) sim.Equip(i,Gun.Turret,1);
            Assert.AreEqual(4,sim.Tags[2]);
            Assert.AreEqual(4,sim.Tags[3]);
            Assert.AreEqual(1.2f,sim.Reach);
            Assert.That(sim.DashCooldown,Is.EqualTo(1.215).Within(.0001));
            sim.Player.Overclock=2;
            Target(Species.Drone,660,340,1);
            Step();
            Assert.IsTrue(Array.Exists(sim.Shots,s=>s.Left>0 && s.Kind==ShotKind.Drone));
            Step(21);
            Assert.AreEqual(1,sim.Kills);
            Assert.That(sim.Player.Overclock,Is.EqualTo(2.25-22.0/60).Within(.001));
        }

        [Test] public void ArcSetBurnsAndAddsOneJump()
        {
            for(int i=0;i<4;i++)
            {
                sim.Equip(i,Gun.Arc,1);
                if(i>0) sim.Slots[i].Cooldown=100;
                Target(Species.Drone,600+i*45);
            }
            Step();
            Assert.AreEqual(3,Array.FindAll(sim.Enemies,e=>e.Shock==4.5f).Length);
            sim.Slots[0].Cooldown=100;
            Step(60);
            Assert.AreEqual(964,sim.Enemies[0].Hp);
        }

        [Test] public void RailWaitsQuarterSecondThenPiercesAndLeavesIonTrail()
        {
            sim.Equip(0,Gun.Rail,4);
            Target(Species.Drone,590);
            Target(Species.Drone,810);
            Step(15);
            Assert.AreEqual(1000,sim.Enemies[0].Hp);
            Step();
            Assert.AreEqual(815,sim.Enemies[0].Hp);
            Assert.AreEqual(815,sim.Enemies[1].Hp);
            Assert.IsTrue(Array.Exists(sim.Fields,f=>f.Kind==FieldKind.Ion && f.Left==1.5f));
        }

        [Test] public void AllFortyWeaponTiersDamageAndAllSpeciesSurviveSimulation()
        {
            for(int gun=0;gun<10;gun++)
            for(int tier=1;tier<=4;tier++)
            {
                Empty();
                sim.Equip(0,(Gun)gun,tier);
                int drone=Target(Species.Drone,570);
                Step(80);
                Assert.Less(sim.Enemies[drone].Hp,1000,((Gun)gun)+" T"+tier);
            }
            for(int type=0;type<8;type++)
            {
                sim=new GameSimulation(db,4,type,123);
                sim.Player.Hp=100000;
                Step(600);
                Assert.Greater(sim.Enemies[0].Serial,0);
                Assert.IsTrue(Array.Exists(sim.Enemies,e=>e.Active && (int)e.Type==type));
            }
        }

        [Test] public void RegularWavesHaveCorrectCountsAndFinishAfterCleanup()
        {
            foreach(var w in db.Waves)
            {
                if(!w.Regular) continue;
                sim=new GameSimulation(db,w.wave);
                Step();
                int n=Array.FindAll(sim.Enemies,e=>e.Hp>0).Length;
                Assert.That(n,Is.InRange(w.min,w.max));
                Assert.IsFalse(sim.Enemies[0].Active);
            }
            sim=new GameSimulation(db,1);
            sim.Player.Hp=10000;
            sim.Equip(0,Gun.Arc,4);
            Step(60*35);
            Assert.IsTrue(sim.Cleared);
        }
    }
}
