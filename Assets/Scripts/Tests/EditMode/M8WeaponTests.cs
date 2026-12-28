using NUnit.Framework;
using Overload.Core;
using Overload.Presentation;

namespace Overload.Tests
{
    public class M8WeaponTests
    {
        GameDatabase db;
        [OneTimeSetUp] public void Load() => db=ConfigLoader.Load();

        GameSimulation Range(Gun gun,int tier)
        {
            var g=new GameSimulation(db);
            g.Equip(0,gun,tier);
            System.Array.Clear(g.Enemies,1,g.Enemies.Length-1);
            ref var target=ref g.Enemies[0];
            target.Respawn=0;
            target.FireIn=60;
            target.Pos=g.Player.Pos+new Vec2(88,0);
            target.MaxHp=target.Hp=100000;
            return g;
        }

        [Test] public void SymmetricMountsAndRecoilReturnToRest()
        {
            float[][] angles={new float[]{0},new float[]{0,180},new float[]{90,210,330},new float[]{45,135,225,315}};
            for(int n=1;n<=4;n++)
            for(int i=0;i<n;i++)
            {
                Vec2 offset=EntityRenderer.MountOffset(n,i,0);
                Vec2 expected=Vec2.AtAngle(angles[n-1][i]*System.MathF.PI/180)*30;
                Assert.AreEqual(expected.x,offset.x,.001);
                Assert.LessOrEqual(System.MathF.Abs(expected.y-offset.y),2.501f);
            }
            Assert.AreEqual(7,EntityRenderer.Recoil(0));
            Assert.Less(EntityRenderer.Recoil(.06f),0);
            Assert.Zero(EntityRenderer.Recoil(.12f));
        }

        [Test] public void AllFortyVariantsAccountForEveryHitIncludingDelayedEffects()
        {
            for(int i=0;i<10;i++)
            for(int tier=1;tier<=4;tier++)
            {
                var g=Range((Gun)i,tier);
                // Suppress follow-up volleys to exercise persistent fields and deployed turrets.
                g.Step(default);
                g.Slots[0].Cooldown=10;
                for(int tick=0;tick<130;tick++) g.Step(default);
                var slot=g.Slots[0];
                Assert.Greater(slot.FireCount,0,slot.Gun.ToString());
                Assert.Greater(slot.TotalDamageDealt,0,slot.Gun.ToString());
                Assert.AreEqual(100000-g.Enemies[0].Hp,slot.TotalDamageDealt,slot.Gun.ToString());
                Assert.Zero(slot.TotalKills);
            }
        }

        [Test] public void DamageIsCappedAtRemainingHpAndShieldForEachCopy()
        {
            var g=Range(Gun.Missile,2);
            g.Equip(1,Gun.Missile,4);
            g.Slots[0].Cooldown=10;
            g.Enemies[0].Hp=3;
            g.Enemies[0].Shield=6;
            for(int i=0;i<20;i++) g.Step(default);
            Assert.Zero(g.Slots[0].TotalDamageDealt);
            Assert.Zero(g.Slots[0].TotalKills);
            Assert.AreEqual(9,g.Slots[1].TotalDamageDealt);
            Assert.AreEqual(1,g.Slots[1].TotalKills);
        }

        [Test] public void PlayerPulseCannotCreditFirstWeapon()
        {
            var g=Range(Gun.Arc,4);
            g.Slots[0].Cooldown=10;
            g.Player.Energy=100;
            g.Step(new PlayerInput { Pulse=true });
            Assert.Less(g.Enemies[0].Hp,100000);
            Assert.Zero(g.Slots[0].TotalDamageDealt);
        }

        [Test] public void RailKeepsLockedAngleUntilFiringThenFallsBackToMovement()
        {
            var g=Range(Gun.Rail,1);
            g.Step(default);
            Assert.Zero(g.Slots[0].FireCount);
            g.Enemies[0].Pos=g.Player.Pos+new Vec2(0,110);
            for(int i=0;i<18;i++) g.Step(default);
            Assert.AreEqual(1,g.Slots[0].FireCount);
            Assert.AreEqual(0,g.Slots[0].FireAngle,.01);
            Assert.AreEqual(90,g.Slots[0].AimAngle,.01);
            g.Enemies[0]=default;
            g.Step(new PlayerInput { Move=new Vec2(0,-1) });
            Assert.AreEqual(-90,g.Slots[0].AimAngle,.01);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MergeAndNextWavePreserveBothHistories(bool auto)
        {
            var g=new GameSimulation(db,1);
            g.Equip(0,Gun.Arc,4);
            for(int k=0;k<4000 && !g.Cleared;k++) g.Step(new PlayerInput{Pulse=true});
            Assert.True(g.ChooseDraft(-1));
            g.Equip(0,Gun.Tesla,auto?2:1);
            g.Equip(1,Gun.Tesla,1);
            g.Slots[0].TotalDamageDealt=127;
            g.Slots[0].TotalKills=4;
            g.Slots[1].TotalDamageDealt=80;
            g.Slots[1].TotalKills=2;
            if(auto)
            {
                g.Shop[0]=new Offer { Gun=Gun.Tesla,Tier=1,Cost=35 };
                g.Player.Scrap=35;
                Assert.True(g.Buy(0));
            }
            else Assert.True(g.Merge(1));
            Assert.AreEqual(1,g.SlotCount);
            Assert.True(g.ContinueRun());
            Assert.AreEqual(auto?3:2,g.Slots[0].Tier);
            Assert.AreEqual(207,g.Slots[0].TotalDamageDealt);
            Assert.AreEqual(6,g.Slots[0].TotalKills);
            Assert.Zero(g.Slots[0].FireCount);
        }
    }
}
