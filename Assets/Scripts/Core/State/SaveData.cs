using System;

namespace Overload.Core
{
    [Serializable] public class TechDef
    {
        public string name,description;
        public float[] values;
        public string[] labels;
    }
    [Serializable] public class AchievementDef
    {
        public string name,description;
        public int target;
    }
    [Serializable] public class MetaConfig
    {
        public int[] route,prices;
        public float demoHp;
        public int waveShards,bossShards,winShards,slotBonusAt;
        public TechDef[] tech;
        public AchievementDef[] achievements;
    }

    [Serializable] public sealed class SaveData
    {
        public const int Version=1;
        public int schemaVersion=Version, shards, totalKills;
        public bool experiment;
        public int sfxPercent=75, musicPercent=25;
        public bool shake=true, autoPulse, muted;
        public int[] levels=new int[6], progress=new int[12];
        public int guns,modules,enemies;

        public bool Valid()
        {
            if((uint)sfxPercent>100 || (uint)musicPercent>100 || schemaVersion!=Version || shards<0 || totalKills<0 ||
                levels?.Length!=6 || progress?.Length!=12 ||
                (uint)guns>=1<<10 || (uint)modules>=1<<20 || (uint)enemies>=1<<11) return false;
            foreach(int level in levels) if(level<0 || level>3) return false;
            foreach(int n in progress) if(n<0) return false;
            return true;
        }
        public bool Available(int id)=>id>=0 && (id<3 || id==3 && experiment);
        public bool Unlock(GameDatabase db)
        {
            int cost=db.Pilots[3].unlockCost;
            if(experiment || shards<cost) return false;
            shards-=cost;
            experiment=true;
            return true;
        }
        public float Value(MetaConfig meta,int id) => levels[id]==0?0:meta.tech[id].values[levels[id]-1];
        public bool Buy(MetaConfig meta,int id)
        {
            if((uint)id>=levels.Length || levels[id]>=meta.prices.Length) return false;
            int cost=meta.prices[levels[id]];
            if(shards<cost) return false;
            shards-=cost;
            levels[id]++;
            return true;
        }
        public int Invested(MetaConfig meta)
        {
            int sum=0;
            foreach(int level in levels)
                for(int i=0;i<level;i++) sum+=meta.prices[i];
            return sum;
        }
        public void Reset(MetaConfig meta)
        {
            shards+=Invested(meta);
            Array.Clear(levels,0,levels.Length);
        }
    }
}
