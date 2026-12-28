using System;

namespace Overload.Core
{
    // A single ledger per simulation. Repeated checkpoints only commit new kills and discoveries.
    public sealed class AchievementEvaluator
    {
        readonly int[] best=new int[12];
        int accounted;
        public int Guns,Modules,Enemies;
        public int Earned {get; private set;}
        public int Unlocked {get; private set;}
        public bool Settled {get; private set;}
        public void Record(int key,int value=1)=>best[key]=Math.Max(best[key],value);

        public int Checkpoint(GameSimulation g,SaveData save,bool finish)
        {
            if(Settled || g.TrainingMode || g.Practice>=0) return 0;
            var m=g.Data.Meta;
            save.guns|=Guns;
            save.modules|=Modules;
            save.enemies|=Enemies;
            save.totalKills+=g.Kills-accounted;
            accounted=g.Kills;
            Record(10,save.totalKills);
            if(finish && (g.Player.Hp<=0 || g.PhaseState==RunPhase.Complete))
            {
                Settled=true;
                bool victory=g.PhaseState==RunPhase.Complete;
                Earned=g.WaveReached*m.waveShards+g.BossesKilled*m.bossShards;
                if(victory)
                {
                    Earned+=m.winShards;
                    save.experiment=true;
                    Record(0);
                    Record(1+g.PilotIndex);
                    if(g.Demo) Record(11);
                }
                save.shards+=Earned;
            }
            int fresh=0;
            for(int i=0;i<best.Length;i++)
            {
                int target=m.achievements[i].target;
                int before=save.progress[i];
                save.progress[i]=Math.Max(before,Math.Min(target,best[i]));
                if(before<target && save.progress[i]>=target) fresh|=1<<i;
            }
            Unlocked|=fresh;
            return fresh;
        }
    }

    public sealed partial class GameSimulation
    {
        public readonly AchievementEvaluator Achievements=new AchievementEvaluator();
        public readonly Character Pilot;
        public readonly int PilotIndex;
        public readonly bool Demo;
        public int WaveReached=>Demo?Array.IndexOf(Data.Meta.route,WaveNumber)+1:WaveNumber;
        public int WaveCount=>Demo?Data.Meta.route.Length:Data.Waves.Length;
        public int DashCharges {get; private set;}
        public float MagnetRadius=>C.magnetRadius*(1+magnet+Count(Gear.Claw)*Def(Gear.Claw).magnet+Stacks[17]*Mod(17).a);
        readonly float magnet,capacitor,bossDamage;
        readonly int freeRefresh;
        bool bossWounded;
        float Protection=>Pilot.protection>0?Pilot.protection:Range.hitProtection;
        float BaseCharge=>1+Pilot.chargeBonus+capacitor;
        int Income(int amount)=>(int)MathF.Round(amount*(1+Pilot.scrapBonus),MidpointRounding.AwayFromZero);
    }
}
