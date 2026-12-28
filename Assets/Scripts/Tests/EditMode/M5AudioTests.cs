using System;
using System.IO;
using NUnit.Framework;
using Overload.Core;
using Overload.Presentation;
using UnityEngine;

namespace Overload.Tests
{
    public class M5AudioTests
    {
        [Test] public void TwelveDistinctCuesHaveHeadroomAndCleanEdges()
        {
            var ids=(Cue[])Enum.GetValues(typeof(Cue));
            Assert.AreEqual(12,ids.Length);
            double maximum=0;
            var fingerprints=new System.Collections.Generic.HashSet<double>();
            foreach(var cue in ids)
            {
                float[] pcm=ProceduralSfx.Samples(cue);
                Assert.AreEqual(0,pcm[0]);
                Assert.AreEqual(0,pcm[pcm.Length-1]);
                double sum=0,peak=0;
                foreach(float x in pcm)
                {
                    sum+=x*x;
                    peak=Math.Max(peak,Math.Abs(x));
                }
                Assert.Greater(sum,.01, cue.ToString());
                Assert.True(fingerprints.Add(sum));
                maximum+=peak*(cue==Cue.Pickup?3:cue==Cue.Hit || cue==Cue.Blast?2:1);
            }
            Assert.Less(maximum+.218,1,"All voices plus one full-volume music mix");
        }

        [TestCase(false,118)]
        [TestCase(true,138)]
        public void MusicIsEightSecondsWithContinuousLoopEdges(bool boss,int tempo)
        {
            var pcm=ProceduralBgm.Samples(boss);
            Assert.AreEqual(8*ProceduralSfx.Rate,pcm.Length);
            Assert.AreEqual(tempo,ProceduralBgm.Bpm(boss));
            Assert.Less(Math.Abs(pcm[0]-pcm[pcm.Length-1]),.002);
            double level=0;
            foreach(float x in pcm)
            {
                if(Math.Abs(x)>.219f) Assert.Fail("Unexpected peak "+x);
                level+=x*x;
            }
            Assert.Greater(level/pcm.Length,.0001);
        }

        [Test] public void PentatonicComboIsInclusiveAndResetsAfterFourTenths()
        {
            int step=ProceduralSfx.PickupStep(0,1);
            foreach(int semitones in new[]{0,2,4,7,9,12,14,16})
            {
                Assert.That(ProceduralSfx.PickupPitch(step),Is.EqualTo(Math.Pow(2,semitones/12.0)).Within(.00001));
                step=ProceduralSfx.PickupStep(step,.4);
            }
            Assert.AreEqual(7,step);
            Assert.Zero(ProceduralSfx.PickupStep(step,.40001));
        }

        [Test] public void LegacyProgressSurvivesAndZeroVolumeRemainsSilent()
        {
            string folder=Path.Combine(Application.temporaryCachePath,"OP5-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var io=new SaveManager(folder);
            File.WriteAllText(io.FilePath,"{\"schemaVersion\":1,\"shards\":173,\"totalKills\":2645,\"experiment\":true,\"levels\":[0,0,2,0,0,0],\"progress\":[1,1,0,0,0,0,1,1,0,1,1000,0],\"guns\":341,\"modules\":96759,\"enemies\":2047}");
            var profile=io.Load();
            Assert.IsNull(io.Backup);
            Assert.AreEqual(173,profile.shards);
            Assert.AreEqual(2645,profile.totalKills);
            Assert.AreEqual(2,profile.levels[2]);
            Assert.True(profile.experiment);
            Assert.True(profile.shake);
            Assert.False(profile.autoPulse);
            Assert.AreEqual(25,profile.musicPercent);
            Assert.AreEqual(75,profile.sfxPercent);
            profile.musicPercent=profile.sfxPercent=0;
            profile.autoPulse=profile.muted=true;
            profile.shake=false;
            io.Write(profile);
            var restored=new SaveManager(folder).Load();
            Assert.AreEqual(JsonUtility.ToJson(profile),JsonUtility.ToJson(restored));
            File.Delete(io.FilePath);
            Directory.Delete(folder);
        }

        [TestCase(Gun.Arc,EventKind.WeaponFired)]
        [TestCase(Gun.Flak,EventKind.WeaponFired)]
        [TestCase(Gun.Tesla,EventKind.WeaponFired)]
        [TestCase(Gun.Missile,EventKind.WeaponFired)]
        [TestCase(Gun.Rail,EventKind.Beam)]
        [TestCase(Gun.Mortar,EventKind.WeaponFired)]
        [TestCase(Gun.Prism,EventKind.WeaponFired)]
        [TestCase(Gun.Turret,EventKind.WeaponFired)]
        [TestCase(Gun.Blade,EventKind.Slash)]
        [TestCase(Gun.Saw,EventKind.WeaponFired)]
        public void ActualWeaponUseReachesAudioEventBus(Gun gun,EventKind kind)
        {
            var sim=new GameSimulation(ConfigLoader.Load());
            Array.Clear(sim.Enemies,0,sim.Enemies.Length);
            sim.Equip(0,gun,1);
            int id=sim.Spawn(Species.Drone,sim.Player.Pos+new Vec2(88,0));
            sim.Enemies[id].Respawn=0;
            sim.Enemies[id].Dummy=true;
            sim.Enemies[id].FireIn=100;
            sim.Enemies[id].Hp=10000;
            for(int i=0;i<60;i++)
            {
                sim.Step(default);
                while(sim.Events.TryPop(out var ev))
                    if(ev.Kind==kind && ev.Gun==gun) return;
            }
            Assert.Fail(gun+" never emitted "+kind);
        }

        [Test] public void WhiteFlashHasSeventyMillisecondDeadline()
        {
            var sim=new GameSimulation(ConfigLoader.Load(),5);
            sim.Enemies[0].Respawn=0;
            sim.Enemies[0].Pos=new Vec2(800,340);
            sim.Shoot(sim.Player.Pos,default,10);
            sim.Step(default);
            Assert.AreEqual(.07f,sim.Player.Flash);
            Assert.AreEqual(.07f,sim.Enemies[0].Flash);
            for(int i=0;i<4;i++) sim.Step(default);
            Assert.Greater(sim.Player.Flash,0);
            Assert.Greater(sim.Enemies[0].Flash,0);
            sim.Step(default);
            Assert.Zero(sim.Player.Flash);
            Assert.Zero(sim.Enemies[0].Flash);
        }
    }
}
