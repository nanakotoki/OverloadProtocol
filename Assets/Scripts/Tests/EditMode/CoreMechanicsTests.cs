using NUnit.Framework;
using Overload.Core;
using Overload.Presentation;

namespace Overload.Tests
{
    public class CoreMechanicsTests
    {
        GameSimulation game;
        [SetUp] public void Start() => game = new GameSimulation(ConfigLoader.Load());

        void Steps(int count, PlayerInput input = default)
        {
            for (int i = 0; i < count; i++) game.Step(input);
        }

        [Test] public void MovementNormalizesAndClamps()
        {
            var dir = new PlayerInput { Move = new Vec2(1, 1) };
            Steps(30, dir);
            Assert.That((game.Player.Pos - game.Data.Range.start).Length, Is.EqualTo(120).Within(.01));
            Steps(300, dir);
            Assert.That(game.Player.Pos.x, Is.EqualTo(1224 - 14));
            Assert.That(game.Player.Pos.y, Is.EqualTo(636 - 14));
        }

        [Test] public void StationaryDashUsesAimAndEmitsFourAfterimages()
        {
            var dash = new PlayerInput { Dash = true, Aim = new Vec2(0, 8) };
            game.Step(dash);
            Steps(9);
            Assert.That(game.Player.Pos.y, Is.EqualTo(510).Within(.01));
            Assert.That(game.Player.DashLeft, Is.Zero);
            Assert.That(game.Player.Invulnerable, Is.EqualTo(.07).Within(.001));
            int count = 0;
            while (game.Events.TryPop(out var e)) if (e.Kind == EventKind.Afterimage) count++;
            Assert.AreEqual(4, count);
            Steps(5, dash);
            Assert.LessOrEqual(game.Player.Invulnerable, 0);
            Assert.That(game.Player.DashId, Is.EqualTo(1));
        }

        [Test] public void PhaseAndGrazeOnlyOnceAndRespectVoltPassive()
        {
            Steps(46);
            game.Shoot(game.Player.Pos + new Vec2(75, 36), default);
            game.Shoot(game.Player.Pos + new Vec2(75, -37), default);
            game.Step(new PlayerInput { Dash = true, Move = new Vec2(1, 0), Aim = new Vec2(-1, 0) });
            Steps(10);
            Assert.AreEqual(1, game.Phases);
            Assert.AreEqual(1, game.Grazes);
            Assert.That(game.Player.Energy, Is.EqualTo((25 + 18) * 1.1f).Within(.001));
            Assert.AreEqual(80, game.Player.Hp);
            Assert.AreEqual(.028f, game.Data.Rules.phaseStop);
        }

        [Test] public void PulseClearsOnlyNearbyBulletsAndKnocksTarget()
        {
            game.Enemies[0].Respawn = 0;
            game.Enemies[0].Hp = 999;
            game.Player.Energy = 100;
            game.Shoot(game.Player.Pos + new Vec2(0, 280), default);
            game.Shoot(game.Player.Pos + new Vec2(0, 281), default);
            game.Step(new PlayerInput { Pulse = true });
            Assert.IsFalse(game.Bullets[0].Active);
            Assert.IsTrue(game.Bullets[1].Active);
            Assert.AreEqual(999 - 60 - 14, game.Enemies[0].Hp);
            Assert.AreEqual(4, game.Player.Overclock);
            Assert.AreEqual(0, game.Player.Energy);
            Steps(14, new PlayerInput { Move = new Vec2(0, 1) });
            Assert.That(game.Enemies[0].Pos.x, Is.EqualTo(744).Within(.01));
            Assert.That(game.Player.Pos.y, Is.EqualTo(340 + 14 * 4.8).Within(.01));
        }

        [Test] public void ArcBouncesOnceAndAppliesShockBeforeNextVolley()
        {
            Steps(46);
            Assert.AreEqual(50, game.Enemies[0].Hp);
            Assert.AreEqual(117, game.Enemies[1].Hp + game.Enemies[2].Hp);
            Assert.Greater(game.Enemies[0].Flash, 0);
            Steps(34);
            Assert.AreEqual(30, game.Enemies[0].Hp);
        }

        [Test] public void TrainingCanRunUnattendedAndReleaseAPulse()
        {
            Steps(60 * 90);
            Assert.AreEqual(80, game.Player.Hp);
            Assert.AreEqual(100, game.Player.Energy);
            Assert.GreaterOrEqual(game.Kills, 31);
            game.Step(new PlayerInput { Pulse = true });
            Assert.AreEqual(1, game.Pulses);
            Steps(239);
            Assert.Greater(game.Player.Overclock, 0);
            Steps(1);
            Assert.Zero(game.Player.Overclock);
        }

        [Test] public void InvincibilityAndCooldownExpireIndependently()
        {
            var input = new PlayerInput { Dash = true, Aim = new Vec2(-1, 0) };
            game.Step(input);
            Steps(9);
            game.Shoot(game.Player.Pos, default);
            Steps(4);
            Assert.AreEqual(80, game.Player.Hp);
            game.Step(input);
            Assert.AreEqual(69, game.Player.Hp);
            Assert.AreEqual(1, game.Player.DashId);
            Steps(66);
            Assert.AreEqual(1, game.Player.DashId);
            game.Step(input);
            Assert.AreEqual(2, game.Player.DashId);
        }

        [Test] public void FixedSeedAndCellBoundary()
        {
            var rng = new SeededRng(1);
            Assert.AreEqual(2693262067u, rng.Next());
            var grid = new SpatialHashGrid(1280, 720, 120, 3);
            grid.Insert(0, new Vec2(119, 119));
            grid.Insert(1, new Vec2(121, 121));
            grid.Insert(2, new Vec2(1200, 700));
            var ids = new int[3];
            Assert.AreEqual(2, grid.Query(new Vec2(120, 120), 2, ids));
            grid.Clear();
            Assert.Zero(grid.Query(default, 2000, ids));
        }
    }
}
