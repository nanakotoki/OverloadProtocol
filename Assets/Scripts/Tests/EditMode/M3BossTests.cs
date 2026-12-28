using System;
using NUnit.Framework;
using Overload.Core;
using Overload.Presentation;

namespace Overload.Tests
{
    public class M3BossTests
    {
        GameDatabase db;
        [OneTimeSetUp] public void Init()=>db=ConfigLoader.Load();

        // Isolate the hazard clock from weapon kills and death.
        GameSimulation Observe(int wave)
        {
            var g=new GameSimulation(db,wave);
            g.Player.Hp=50000;
            g.Slots[0].Cooldown=1000;
            return g;
        }

        [TestCase(7,2)]
        [TestCase(13,4)]
        public void ContinuousChargeOnly(int wave,int count)
        {
            var g=Observe(wave);
            Assert.AreEqual(count,g.PadCount);
            g.Player.Pos=g.Pads[0];
            for(int f=0;f<91;f++) g.Step(default);
            g.Player.Pos=new Vec2(640,340);
            g.Step(default);
            Assert.Zero(g.PadProgress);
            g.Player.Pos=g.Pads[1];
            for(int f=0;f<119;f++) g.Step(default);
            g.Player.Energy=0;
            g.Step(default);
            Assert.AreEqual(35,g.Player.Energy);
            Assert.Zero(g.PadProgress);
        }

        [TestCase(9)]
        [TestCase(13)]
        public void FenceLocksForSeventyTwoTicksThenFires(int wave)
        {
            var g=Observe(wave);
            int frames=0;
            for(int f=0;f<390;f++)
            {
                g.Step(default);
                if(g.BeamCount==0) continue;
                if(g.Beams[0].Preview)
                {
                    Assert.AreEqual(340,g.Beams[0].A.y);
                    frames++;
                    g.Player.Pos.y=440;
                    continue;
                }
                Assert.AreEqual(340,g.Beams[0].B.y);
                Assert.AreEqual(72,frames);
                return;
            }
            Assert.Fail("Fence never fired");
        }

        [Test] public void ThreeWarningsThreeImpactsThenFourMinions()
        {
            var g=Observe(5);
            Assert.AreEqual(1450,g.BossHp);
            int warnings=0, impacts=0;
            for(int f=0;f<900 && impacts<3;f++)
            {
                bool wind=g.Enemies[0].Warning>0;
                g.Step(default);
                if(!wind && g.Enemies[0].Warning>0) warnings++;
                while(g.Events.TryPop(out var e)) if(e.Kind==EventKind.DrillImpact)
                {
                    impacts++;
                    int shards=0;
                    foreach(var b in g.Bullets)
                        if(b.Active && (b.Pos-e.Pos).Length<5) shards++;
                    Assert.AreEqual(8,shards);
                }
            }
            Assert.AreEqual(3,impacts);
            Assert.AreEqual(3,warnings);
            Assert.AreEqual(4,Array.FindAll(g.Enemies,e=>e.Hp>0 && e.Type==Species.Swarmer).Length);
        }

        [Test] public void CrossingALinkOnlyChargesOncePerDash()
        {
            var g=Observe(10);
            g.Player.Pos.y=270;
            for(int f=0;f<45;f++) g.Step(default);
            Assert.AreEqual(1,g.BeamCount);
            g.Step(new PlayerInput { Dash=true, Move=new Vec2(0,1) });
            for(int f=0;f<9;f++) g.Step(default);
            Assert.AreEqual(1,g.Crossings);
            Assert.Greater(g.Player.Energy,0);
            Assert.AreEqual(50000,g.Player.Hp);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void TwinDeathOrderDoesNotDuplicateRewards(int first)
        {
            var g=Observe(10);
            Assert.AreEqual(3800,g.BossHp);
            for(int f=0;f<46;f++) g.Step(default);
            foreach(int i in new[]{first,1-first})
            {
                g.Player.Pos=g.Enemies[i].Pos+new Vec2(0,90);
                g.Enemies[i].Hp=1;
                g.Slots[0].Cooldown=0;
                g.Step(default);
                Assert.Zero(g.BeamCount);
                if(i==first)
                {
                    Assert.AreEqual(2,g.BossPhase);
                    Assert.AreEqual(1,g.BossAlive);
                    Assert.Zero(g.Player.Scrap);
                    Assert.False(g.Cleared);
                }
            }
            Assert.AreEqual(RunPhase.Draft,g.PhaseState);
            Assert.AreEqual(1,g.BossesKilled);
            Assert.AreEqual(90,g.Player.Scrap);
            Assert.AreEqual(11,g.NextWave);
        }

        [Test] public void AllFifteenWavesInOneRun()
        {
            var g=new GameSimulation(db,1,seed:10);
            g.Equip(0,Gun.Arc,4);
            g.Equip(1,Gun.Prism,4);
            g.Equip(2,Gun.Missile,4);
            g.Equip(3,Gun.Rail,4);
            g.AddModule(16);
            g.AddModule(16);
            for(int wave=1;wave<=15;wave++)
            {
                Assert.AreEqual(wave,g.WaveNumber);
                Assert.AreEqual((wave-1)/5,g.Zone);
                for(int f=0;f<5000 && !g.Cleared && g.Player.Hp>0;f++)
                    g.Step(new PlayerInput { Move=Vec2.AtAngle(f*.012f), Pulse=true });
                Assert.True(g.Cleared,"Defeat or timeout at W"+wave);
                Assert.AreEqual(wave/5,g.BossesKilled);
                if(wave==15) break;
                Assert.True(g.ChooseDraft(0));
                if(wave%4==0) Assert.True(g.ChooseProtocol(2));
                Assert.True(g.ContinueRun());
            }
            Assert.AreEqual(RunPhase.Complete,g.PhaseState);
            Assert.False(g.ContinueRun());
            TestContext.WriteLine($"HP={g.Player.Hp}, kills={g.Kills}, scrap={g.Player.Scrap}");
        }

        [Test] public void OverseerThresholdsAndHoming()
        {
            var g=Observe(15);
            Assert.AreEqual(5400,g.BossMaxHp);
            for(int f=0;f<470;f++) g.Step(default);
            Assert.AreEqual(1,g.BossPhase);
            Assert.AreEqual(4,Array.FindAll(g.Enemies,e=>e.Hp>0 && !e.Boss).Length);
            g.Enemies[0].Hp=3510;
            g.Step(default);
            Assert.AreEqual(2,g.BossPhase);
            Assert.Less(g.BeamAngle,0);
            Assert.AreEqual(2,g.BeamCount);
            g.Player.Pos=new Vec2(70,58);
            g.Enemies[0].Hp=1620;
            g.Step(default);
            Assert.AreEqual(3,g.BossPhase);
            Assert.AreEqual(40,g.Inset);
            Assert.AreEqual(4,g.BeamCount);
            Assert.AreEqual(110,g.Player.Pos.x);
            Assert.AreEqual(98,g.Player.Pos.y);
            for(int f=0;f<30;f++) g.Step(default);
            Assert.True(Array.Exists(g.Bullets,b=>b.Active && b.Tracking>0));
        }
    }
}
