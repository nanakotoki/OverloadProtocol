using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Overload.Core;
#if UNITY_EDITOR
using NUnit.Framework;
using Overload.Presentation;
#endif

namespace Overload.Tests
{
    // Gameplay input only. No state writes, rerolled seeds, retries or meta upgrades.
    static class BalanceSimulation
    {
        public const int Seeds=100;
        public static readonly string[] Groups={"A-Skip","B-Arc","C-Blast","D-Overload","E-Beam"};
        static readonly Vec2[] directions=Compass();
        static Vec2[] Compass()
        {
            var d=new Vec2[8];
            for(int i=0;i<8;i++) d[i]=Vec2.AtAngle(i*MathF.PI/4);
            return d;
        }

        public struct Result
        {
            public int Wave,Win,T3,T4,Tags,Kills,Hp,Frames,Bosses,Dashes,Pulses,Modules,Spent;
            public string Kit;
        }

        // Follow an eight-direction patrol like the Windows smoke run. React to close threats
        // and use the same assisted pulse option for every profile.
        static PlayerInput Steer(GameSimulation g,int frame)
        {
            var p=g.Player.Pos;
            Vec2 dir=directions[((int)(frame*.012f*4/MathF.PI+.5f))%8];
            float nearest=float.MaxValue;
            Vec2 target=default;
            bool danger=false;
            for(int i=0;i<g.Enemies.Length;i++)
            {
                ref var e=ref g.Enemies[i];
                if(!e.Active) continue;
                var v=e.Pos-p;
                float d=v.Sqr;
                if(d<nearest) { nearest=d; target=v; }
                if(d<(e.Radius+46)*(e.Radius+46) && Vec2.Dot(v,dir)>0) danger=true;
            }
            // Once the spawn clock ends, seek stragglers. Boss waves have no clock:
            // after one opening-wave duration, close the gap so melee kits cannot orbit indefinitely.
            bool pursue=g.BossWave ? g.Time>=g.Data.Waves[0].duration : g.Remaining<=0;
            if(pursue && nearest>115*115 && nearest<float.MaxValue) dir=target.Unit;
            for(int i=0;i<g.Bullets.Length;i++)
            {
                ref var b=ref g.Bullets[i];
                if(b.Active && (b.Pos-p).Sqr<64*64) danger=true;
            }
            for(int i=0;i<g.BeamCount;i++)
            {
                var line=g.Beams[i];
                if(!line.Preview && Vec2.SegmentDistanceSq(p,line.A,line.B)<52*52) danger=true;
            }
            return new PlayerInput { Move=dir,Dash=danger && g.Player.Invulnerable<=0,Pulse=true };
        }

        // Reconsider the route every 100 ms, using visible entities and current velocities.
        static PlayerInput SteerPredictive(GameSimulation g,int frame)
        {
            Vec2 p=g.Player.Pos;
            float a=frame*.013f;
            var goal=new Vec2(640+306*MathF.Cos(a),340+173*MathF.Sin(a));
            float nearest=float.MaxValue;
            Vec2 target=default;
            bool danger=false;
            Vec2 avoid=default;
            for(int i=0;i<g.Enemies.Length;i++)
            {
                ref var e=ref g.Enemies[i];
                if(e.Hp<=0) continue;
                var v=e.Pos-p;
                float d=v.Sqr;
                if(d<nearest) { nearest=d; target=e.Pos; }
                if(d>180*180 || e.Respawn>.18f) continue;
                if(e.Type==Species.Sniper || e.Type==Species.Drone) continue;
                float safe=e.Radius+g.Data.Rules.playerRadius;
                if(e.Type==Species.Bomber && e.Warning>0 && e.Warning<.35f) safe=110;
                float gap=v.Length-safe;
                if(gap<38) danger=true;
                if(gap<85) avoid-=v.Unit*((85-gap)/60);
            }
            if(nearest<float.MaxValue && (g.BossWave || g.Remaining<=0 || nearest>350*350))
            {
                var radial=(p-target).Unit;
                goal=target+radial*120+new Vec2(-radial.y,radial.x)*120;
            }
            for(int i=0;i<g.Bullets.Length;i++)
            {
                ref var b=ref g.Bullets[i];
                if(!b.Active || (b.Pos-p).Sqr>150*150) continue;
                var future=b.Pos+b.Velocity*.15f;
                if(Vec2.SegmentDistanceSq(p,b.Pos,future)<36*36) danger=true;
                if((future-p).Sqr<60*60) avoid+=(p-future).Unit;
            }
            for(int i=0;i<g.BeamCount;i++)
            {
                var line=g.Beams[i];
                if(Vec2.SegmentDistanceSq(p,line.A,line.B)>54*54) continue;
                var n=(line.B-line.A).Unit;
                var side=new Vec2(-n.y,n.x);
                avoid+=side*(Vec2.Dot(side,p-line.A)<0?-2:2);
                if(!line.Preview) danger=true;
            }
            bool dash=danger && g.DashCharges>0 && g.Player.Invulnerable<=0;
            Vec2 want=(goal-p).Unit+avoid;
            float score=float.MinValue;
            Vec2 dir=default;
            foreach(var v in directions)
            {
                Vec2 end=p+v*(dash?g.Data.Rules.dashDistance:70);
                var edge=end-g.Data.Rules.Clamp(end,g.Inset+32);
                float value=Vec2.Dot(v,want)-edge.Length*.034f;
                if(value>score) { score=value; dir=v; }
            }
            return new PlayerInput { Move=dir,Dash=dash,Pulse=true };
        }

        static readonly int[] modulePriority={45,60,24,53,45,24,42,62,38,58,93,74,47,19,46,80,100,72,35,46};
        static int Draft(GameSimulation g,int group)
        {
            int pick=-1,score=-1;
            if(group==0) return -1;
            for(int i=0;i<3;i++)
            {
                int m=g.Draft[i];
                if(m<0) continue;
                int value=modulePriority[m]+(g.Data.Modules[m].style==group-1?35:0);
                if(value>score) { pick=i; score=value; }
            }
            return pick;
        }

        static int Protocol(GameSimulation g,int group)
        {
            // Protocol choice is mandatory. C never awards an item or module.
            if(group==0 || g.Player.Hp<g.MaxHp*.65f) return 2;
            int choice;
            switch(g.ProtocolIndex)
            {
                case 0: choice=1; break;
                case 1: choice=1; break;
                case 3: choice=1; break;
                case 4: choice=0; break;
                default: choice=2; break;
            }
            return g.CanChoose(choice)?choice:2;
        }

        static readonly int[] preference={24,14,17,18,25,13,18,12,26,20};
        static int Value(GameSimulation g,int group,Gun gun,int tier)
        {
            return (g.Data.Weapons[(int)gun].Has((Style)(group-1))?36:0)+tier*27+preference[(int)gun];
        }

        static void Shop(GameSimulation g,int group,bool predictive)
        {
            if(group==0) return;
            bool rerolled=false;
            for(int pass=0;pass<64;pass++)
            {
                int weakest=-1,low=int.MaxValue;
                if(g.SlotCount==4)
                    for(int i=0;i<4;i++)
                    {
                        var s=g.Slots[i];
                        int score=Value(g,group,s.Gun,s.Tier);
                        if(score<low) { weakest=i; low=score; }
                    }
                int best=-1,priority=-1,sell=-1;
                for(int i=0;i<g.Shop.Length;i++)
                {
                    var o=g.Shop[i];
                    if(!o.Available) continue;
                    if(o.IsItem)
                    {
                        // Fill the gun rack first, then spend spare scrap on upgrades.
                        if(g.SlotCount==4 && priority<0 && g.CanBuy(i) && g.MaxHp+g.Data.Items[(int)o.Item].hp>=g.Pilot.hp*.65f)
                            { best=i; priority=0; sell=-1; }
                        continue;
                    }
                    bool pair=g.Match(o.Gun,o.Tier)>=0;
                    int score=Value(g,group,o.Gun,o.Tier);
                    int replace=pair?-1:weakest;
                    if(replace>=0 && score<=low+3) continue;
                    if(o.Cost>g.Player.Scrap+(replace>=0?g.SalePrice(replace):0)) continue;
                    if(pair) score+=80;
                    if(score>priority) { best=i; priority=score; sell=replace; }
                }
                if(best>=0)
                {
                    if(sell>=0 && !g.Sell(sell)) throw new InvalidOperationException("sale");
                    if(!g.Buy(best)) throw new InvalidOperationException("purchase");
                }
                else if((rerolled && !predictive) || g.Player.Scrap<g.RefreshCost+35 || !g.Refresh()) return;
                else rerolled=true;
            }
            throw new InvalidOperationException("Shop loop");
        }

        public static Result Run(GameDatabase db,int group,uint seed,bool predictive)
        {
            var g=new GameSimulation(db,1,seed:seed);
            int frames=0,spent=0;
            while(true)
            {
                PlayerInput input=default;
                for(int f=0;!g.Cleared && g.Player.Hp>0;f++)
                {
                    if(f>=60*240) throw new InvalidOperationException($"Timeout group={group} seed={seed} wave={g.WaveNumber}");
                    if(f%(predictive?6:15)==0) input=predictive?SteerPredictive(g,f):Steer(g,f);
                    g.Step(input);
                    input.Dash=false;
                    frames++;
                    while(g.Events.TryPop(out _)) { }
                }
                if(g.Player.Hp<=0 || g.PhaseState==RunPhase.Complete) break;
                if(g.PhaseState==RunPhase.Draft && !g.ChooseDraft(Draft(g,group))) throw new InvalidOperationException("Draft");
                if(g.PhaseState==RunPhase.Protocol && !g.ChooseProtocol(Protocol(g,group))) throw new InvalidOperationException("Protocol");
                int scrap=g.Player.Scrap;
                Shop(g,group,predictive);
                spent+=scrap-g.Player.Scrap;
                if(!g.ContinueRun()) throw new InvalidOperationException("Shop");
            }
            var r=new Result { Wave=g.WaveNumber,Win=g.PhaseState==RunPhase.Complete?1:0,
                Bosses=g.BossesKilled,Frames=frames,Hp=g.Player.Hp,Kills=g.Kills,Dashes=g.Player.DashId,
                Pulses=g.Pulses,Tags=group==0?0:g.Tags[group-1],Spent=spent };
            for(int i=0;i<g.SlotCount;i++)
            {
                var s=g.Slots[i];
                if(s.Tier==3) r.T3++;
                if(s.Tier==4) r.T4++;
                r.Kit+=(i>0?"+":"")+s.Gun+s.Tier;
            }
            foreach(int n in g.Stacks) r.Modules+=n;
            if(group==0 && (r.Modules!=0 || spent!=0 || r.Kit!="Arc1")) throw new InvalidOperationException("Control contaminated");
            return r;
        }

        public static Result[] Batch(GameDatabase db,int count,int workers,bool predictive=false,int firstSeed=1)
        {
            var rows=new Result[Groups.Length*count];
            Parallel.For(0,rows.Length,new ParallelOptions { MaxDegreeOfParallelism=workers },i=>
                rows[i]=Run(db,i%Groups.Length,(uint)(firstSeed+i/Groups.Length),predictive));
            return rows;
        }

        public static string Report(Result[] rows,string folder,int firstSeed=1)
        {
            Directory.CreateDirectory(folder);
            var log=new StringBuilder("group,seed,wave,win,hp,bosses,kills,frames,dashes,pulses,modules,netSpent,styleSlots,t3,t4,kit\n");
            var summary=new StringBuilder("group games wins meanWave maxWave meanT3 meanT4 meanT3+ meanStyleSlots deathsByWave1to15\n");
            int count=rows.Length/Groups.Length;
            for(int k=0;k<Groups.Length;k++)
            {
                int wins=0,sum=0,highest=0,t3=0,t4=0,tags=0;
                int[] deaths=new int[15];
                for(int n=0;n<count;n++)
                {
                    var r=rows[n*Groups.Length+k];
                    wins+=r.Win; sum+=r.Wave; highest=Math.Max(highest,r.Wave);
                    t3+=r.T3; t4+=r.T4; tags+=r.Tags;
                    if(r.Win==0) deaths[r.Wave-1]++;
                    log.AppendLine($"{Groups[k]},{n+firstSeed},{r.Wave},{r.Win},{r.Hp},{r.Bosses},{r.Kills},{r.Frames},{r.Dashes},{r.Pulses},{r.Modules},{r.Spent},{r.Tags},{r.T3},{r.T4},{r.Kit}");
                }
                string Mean(int total)=>(total/(double)count).ToString("F2",CultureInfo.InvariantCulture);
                summary.AppendLine($"{Groups[k]} {count} {wins} {Mean(sum)} {highest} {Mean(t3)} {Mean(t4)} {Mean(t3+t4)} {Mean(tags)} {string.Join("/",deaths)}");
            }
            File.WriteAllText(Path.Combine(folder,"runs.csv"),log.ToString());
            File.WriteAllText(Path.Combine(folder,"balance.txt"),summary.ToString());
            return summary.ToString();
        }
    }

#if UNITY_EDITOR
    public class BalanceSimulationTests
    {
        [Test,Timeout(1200000)]
        public void StandardCampaign400Plus100Beam()
        {
            var db=ConfigLoader.Load();
            const int count=BalanceSimulation.Seeds;
            var rows=BalanceSimulation.Batch(db,count,Math.Min(Environment.ProcessorCount,10));
            string folder="Logs/QA/M6";
            string report=BalanceSimulation.Report(rows,folder);
            TestContext.WriteLine(report);
            UnityEngine.Debug.Log("[M6] 400 A-D + 100 E\n"+report);
            Assert.AreEqual(500,rows.Length);
            for(int k=0;k<BalanceSimulation.Groups.Length;k++)
            {
                int wins=0,max=0,waves=0,t3=0;
                for(int n=0;n<count;n++)
                {
                    var r=rows[n*BalanceSimulation.Groups.Length+k];
                    Assert.True(r.Win==1 ? r.Bosses==3 && r.Wave==15 && r.Hp>0 : r.Hp==0);
                    waves+=r.Wave;
                    max=Math.Max(max,r.Wave);
                    wins+=r.Win;
                    t3+=r.T3;
                }
                string name=BalanceSimulation.Groups[k];
                if(k==0)
                {
                    Assert.Zero(wins,name);
                    Assert.LessOrEqual(waves,5*count,name);
                    Assert.LessOrEqual(max,5,"No naked run may clear W5");
                }
                else
                {
                    Assert.That(wins,Is.InRange(55,85),name);
                    // Even a T4 is excluded from this exact-tier check. Count defeats too.
                    Assert.GreaterOrEqual(t3,count,name+" exact T3");
                }
            }

        }

        [Test,Timeout(1200000)]
        public void IndependentSeedRange()
        {
            const int first=101;
            var rows=BalanceSimulation.Batch(ConfigLoader.Load(),BalanceSimulation.Seeds,
                Math.Min(10,Environment.ProcessorCount),firstSeed:first);
            var summary=BalanceSimulation.Report(rows,"Logs/QA/M6/Holdout",first);
            TestContext.WriteLine(summary);
            UnityEngine.Debug.Log("[M6] Replication with seeds 101-200\n"+summary);
            foreach(var r in rows) Assert.True(r.Win==1?r.Bosses==3:r.Hp==0);
        }

        [Test,Timeout(1200000)]
        public void HighFrequencySensitivity()
        {
            var db=ConfigLoader.Load();
            var rows=BalanceSimulation.Batch(db,BalanceSimulation.Seeds,Math.Min(10,Environment.ProcessorCount),true);
            var summary=BalanceSimulation.Report(rows,"Logs/QA/M6/HighFrequency");
            TestContext.WriteLine(summary);
            UnityEngine.Debug.Log("[M6] High-frequency diagnostic (outside the 400 + 100)\n"+summary);
            foreach(var r in rows) Assert.True(r.Win==1?r.Bosses==3:r.Hp==0);
        }
    }
#endif
}
