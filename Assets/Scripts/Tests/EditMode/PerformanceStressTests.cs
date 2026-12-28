using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using Overload.Core;
using Overload.Presentation;

namespace Overload.Tests
{
    public class PerformanceStressTests
    {
        const int EnemyCount=200,BulletCount=300,Frames=600;
        static void Refill(GameSimulation g,ref SeededRng rng)
        {
            // The range disables scheduled waves. Replace losses between ticks, never time an empty tail.
            var rules=g.Data.Rules;
            int live=0,bullets=0;
            foreach(var e in g.Enemies) if(e.Active) live++;
            foreach(var b in g.Bullets) if(b.Active) bullets++;
            for(int i=live;i<EnemyCount;i++)
            {
                Species type=i%7==0?Species.Shielder:i%3==0?Species.Charger:Species.Swarmer;
                Vec2 pos=new Vec2(85+1110*rng.Value(),74+532*rng.Value());
                int id=g.Spawn(type,pos);
                if(id<0) throw new InvalidOperationException("Enemy pool exhausted");
                g.Enemies[id].Respawn=0;
            }
            for(int i=bullets;i<BulletCount;i++)
                g.Shoot(new Vec2(75+1130*rng.Value(),64+552*rng.Value()),
                    Vec2.AtAngle(2*MathF.PI*rng.Value())*(155+225*rng.Value()),10);
            live=bullets=0;
            foreach(var e in g.Enemies) if(e.Active && (rules.Clamp(e.Pos,0)-e.Pos).Sqr==0) live++;
            foreach(var b in g.Bullets) if(b.Active && (rules.Clamp(b.Pos,0)-b.Pos).Sqr==0) bullets++;
            if(live!=EnemyCount || bullets!=BulletCount)
                throw new InvalidOperationException($"Pressure dropped: {live} enemies, {bullets} shots");
        }

        [Test] public void Sustained200EnemiesAnd300Bullets()
        {
            var g=new GameSimulation(ConfigLoader.Load());
            Array.Clear(g.Enemies,0,g.Enemies.Length);
            // Stress fixture only: keep damage, hit protection and knockbacks enabled for the whole run.
            for(int i=0;i<g.Items.Length;i++) Assert.True(g.AddItem((Gear)i));
            g.Player.Hp=100000;
            g.Equip(0,Gun.Arc,3);
            g.Equip(1,Gun.Missile,3);
            g.Equip(2,Gun.Prism,3);
            g.Equip(3,Gun.Saw,3);
            var rng=new SeededRng(601);
            var times=new long[Frames];
            long total=0,allocated=0;
            int emitted=0;
            for(int i=-60;i<Frames;i++)
            {
                Refill(g,ref rng);
                var input=new PlayerInput { Move=Vec2.AtAngle(i*.018f),Dash=i%90==0,Pulse=true };
                long before=GC.GetAllocatedBytesForCurrentThread();
                long start=Stopwatch.GetTimestamp();
                g.Step(input);
                while(g.Events.TryPop(out _)) emitted++;
                long elapsed=Stopwatch.GetTimestamp()-start;
                long delta=GC.GetAllocatedBytesForCurrentThread()-before;
                if(i<0) continue;
                total+=elapsed;
                times[i]=elapsed;
                allocated+=delta;
            }
            double ms=1000.0/Stopwatch.Frequency;
            double mean=total*ms/Frames;
            Directory.CreateDirectory("Logs/QA/M6");
            using(var file=new StreamWriter("Logs/QA/M6/frames.csv"))
            {
                file.WriteLine("frame,enemies,bullets,logicMs");
                for(int i=0;i<Frames;i++)
                    file.WriteLine($"{i+1},{EnemyCount},{BulletCount},"+(times[i]*ms).ToString("F6",CultureInfo.InvariantCulture));
            }
            Array.Sort(times);
            string summary=FormattableString.Invariant($"enemies={EnemyCount} bullets={BulletCount} frames={Frames} warmup=60 meanMs={mean:F5} p95Ms={times[569]*ms:F5} p99Ms={times[593]*ms:F5} maxMs={times[Frames-1]*ms:F5} allocatedBytes={allocated} eventsIncludingWarmup={emitted} killsIncludingWarmup={g.Kills}");
            File.WriteAllText("Logs/QA/M6/stress.txt",summary);
            TestContext.WriteLine(summary);
            UnityEngine.Debug.Log("[M6] "+summary);
            Assert.Greater(g.Player.Hp,0);
            Assert.Greater(g.Kills,0);
            Assert.Greater(emitted,0);
            Assert.That(g.Time,Is.EqualTo(11f).Within(.002));
            Assert.Zero(allocated,summary);
            Assert.Less(mean,.35,summary);
        }
    }
}
