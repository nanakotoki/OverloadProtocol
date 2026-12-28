using System;

namespace Overload.Core
{
    public sealed partial class GameSimulation
    {
        public const float Tick = 1f / 60;
        // Ignore sub-microstep float residue at exact 60 Hz deadlines.
        const float TimerEpsilon = 0.00001f;
        static float Countdown(float time) => time <= Tick + TimerEpsilon ? 0 : time - Tick;
        public readonly GameDatabase Data;
        public readonly CombatEventBus Events = new CombatEventBus();
        public readonly EnemyEntity[] Enemies;
        public readonly BulletEntity[] Bullets = new BulletEntity[512];
        public PlayerState Player;
        public int Kills { get; private set; }
        public int Phases { get; private set; }
        public int Grazes { get; private set; }
        public int Pulses { get; private set; }

        Constants C => Data.Rules;
        Training Range => Data.Range;
        readonly SpatialHashGrid enemies, bullets;
        readonly int[] candidates, projectiles;
        int bulletHead, serial;
        SeededRng rng;
        public int WaveNumber { get; private set; }
        public float Remaining { get; private set; }
        public bool Cleared { get; private set; }
        public int WallHits { get; private set; }
        public readonly WeaponInstance[] Slots = new WeaponInstance[4];
        public int SlotCount { get; private set; }
        public readonly Shot[] Shots = new Shot[512];
        public readonly Field[] Fields = new Field[96];
        public readonly Scrap[] Loot = new Scrap[512];
        public readonly int[] Tags = new int[4];
        public readonly float[] TagDamage = new float[4];
        public readonly bool TrainingMode;
        public readonly int Practice;
        public float Time { get; private set; }
        public bool Dashing { get; private set; }
        public const int Capacity = 384;
        readonly int[] nearby = new int[Capacity], area = new int[Capacity];
        readonly int[] hitStamps = new int[Capacity];
        readonly float[,] sawTimers = new float[4,Capacity];
        float nextSpawn, extension, droneTime;
        int stamp;
        float maxRadius, regularRadius;

        // Zero keeps the original three-target range. Practice overrides a wave's mix.
        public GameSimulation(GameDatabase data, int wave=0, int practice=-1, uint seed=1,
            int pilot=0,bool demo=false,SaveData profile=null)
        {
            Data=data;
            PilotIndex=pilot;
            Pilot=data.Pilots[pilot];
            Demo=demo;
            float Tech(int id)=>profile?.Value(data.Meta,id)??0;
            MaxHp=Pilot.hp+(int)Tech(0);
            magnet=Tech(3);
            capacitor=Tech(4);
            bossDamage=Tech(5);
            freeRefresh=(int)Tech(2);
            Shop=new Offer[4+Pilot.shopExtra+((profile?.levels[2]??0)>=data.Meta.slotBonusAt?1:0)];
            DashCharges=Pilot.dashes;
            TrainingMode=wave==0;
            Practice=practice;
            WaveNumber=TrainingMode ? Range.wave : wave;
            if (Demo && WaveReached==0) throw new ArgumentOutOfRangeException(nameof(wave));
            if (WaveNumber<1 || WaveNumber>data.Waves.Length)
                throw new ArgumentOutOfRangeException(nameof(wave));
            Remaining=data.Waves[WaveNumber-1].duration;
            rng=new SeededRng(seed);
            itemRng=new SeededRng(~seed);
            Player=new PlayerState { Pos=TrainingMode ? Range.start : new Vec2(640,340),
                Hp=MaxHp, Scrap=(int)Tech(1), WallBonus=Pilot.wallBonus, Facing=new Vec2(1,0) };
            Enemies=new EnemyEntity[Capacity];
            candidates=new int[Capacity];
            projectiles=new int[Bullets.Length];
            enemies=new SpatialHashGrid(C.width,C.height,C.cell,Capacity);
            bullets=new SpatialHashGrid(C.width,C.height,C.cell,Bullets.Length);
            maxRadius=Range.targetRadius;
            foreach(var type in Data.Enemies) maxRadius=Math.Max(maxRadius,type.radius);
            regularRadius=Range.targetRadius;
            for(int i=0;i<8;i++) regularRadius=Math.Max(regularRadius,Data.Enemies[i].radius);
            int gun=Pilot.weapon=="random"?Pick(data.Weapons.Length):Array.FindIndex(data.Weapons,w=>w.id==Pilot.weapon);
            Equip(0,(Gun)gun,1);
            if(Pilot.randomModule) AddModule(RandomModule());
            PrepareArena();
            if(TrainingMode) for(int i=0;i<Range.positions.Length;i++) SpawnDummy(i,C.spawnWarning);
        }

        void SpawnDummy(int index,float delay)
        {
            Enemies[index]=new EnemyEntity { Dummy=true, Serial=++serial, Radius=Range.targetRadius,
                Type=Species.Drone, Pos=Range.positions[index], Hp=Data.Target.hp, MaxHp=Data.Target.hp,
                Respawn=delay, FireIn=Data.Target.interval*(index+1)/Range.positions.Length };
        }

        public void Step(PlayerInput input)
        {
            if(Player.Hp<=0 || Cleared) return;
            Time+=Tick;
            ModuleTimers();
            ItemTimers();
            if(!TrainingMode) AdvanceWave();
            Vec2 from=Player.Pos;
            Dashing=Move(input);
            UpdateTargets();
            UpdateHazards(from);
            if(Dashing) Phase(from);
            IndexBullets();
            MedicalPulse();
            if(Count(Gear.Mines)>0) PlaceMines(from);
            if(Dashing && Player.DashLeft<=0 && Count(Gear.Cloak)>0) CloakBurst();
            if(input.Pulse && Player.Energy>=C.maxEnergy) Pulse();
            UpdateFields();
            FireWeapons();
            FlyShots();
            if(!BossWave || BossAlive>0) FlyBullets(from,Dashing);
            FlushModules();
            Collect();
            if(!TrainingMode && Remaining<=0 && Player.Hp>0)
            {
                if(BossWave)
                {
                    if(BossAlive>0) return;
                    Array.Clear(Bullets,0,Bullets.Length);
                    Array.Clear(Enemies,0,Enemies.Length);
                    Array.Clear(Shots,0,Shots.Length);
                    Array.Clear(Fields,0,Fields.Length);
                    BeamCount=0;
                }
                else for(int i=0;i<Capacity;i++) if(Enemies[i].Hp>0) return;
                Cleared=true;
                FinishWave();
                Events.Push(new CombatEvent { Kind=EventKind.WaveCleared });
            }
        }

        public void Shoot(Vec2 pos, Vec2 velocity, int damage=0,float turn=0,float tracking=0)
        {
            for(int i=0;i<Bullets.Length;i++)
            {
                int id=bulletHead;
                bulletHead=(bulletHead+1)%Bullets.Length;
                if(Bullets[id].Active) continue;
                Bullets[id]=new BulletEntity { Pos=pos, Velocity=velocity, Active=true, Guided=tracking>0, Turn=turn, Tracking=tracking,
                    Damage=damage>0 ? damage : Data.Target.damage };
                return;
            }
        }

        void IndexBullets()
        {
            bullets.Clear();
            for (int i = 0; i < Bullets.Length; i++)
            {
                ref var b=ref Bullets[i];
                if(!b.Active) continue;
                if(b.Tracking>0)
                {
                    b.Tracking=Countdown(b.Tracking);
                    Vec2 to=Player.Pos-b.Pos;
                    float theta=MathF.Atan2(b.Velocity.y,b.Velocity.x);
                    float error=MathF.Atan2(to.y,to.x)-theta;
                    error=MathF.Atan2(MathF.Sin(error),MathF.Cos(error));
                    b.Velocity=Vec2.AtAngle(theta+Math.Clamp(error,-b.Turn*Tick,b.Turn*Tick))*b.Velocity.Length;
                }
                bullets.Insert(i,b.Pos);
            }
        }

        void FlyBullets(Vec2 from, bool dashing)
        {
            float radius = C.playerRadius + Range.bulletRadius;
            float reach = (Player.Pos - from).Length + Math.Max(C.grazeRadius, radius) + Data.Enemies[(int)Species.Sniper].bulletSpeed * Tick;
            int count = bullets.Query(from, reach, projectiles);
            for (int i = 0; i < count; i++)
            {
                ref var b = ref Bullets[projectiles[i]];
                if (!b.Active) continue;
                // Sweep relative motion so neither a dash nor a moving shot can tunnel.
                float dist = Vec2.SegmentDistanceSq(default, from - b.Pos, Player.Pos - b.Pos - b.Velocity * Tick);
                if (dashing && !b.Grazed && dist <= C.grazeRadius * C.grazeRadius)
                {
                    b.Grazed = true;
                    Grazes++;
                    Charge(C.graze, EventKind.GrazeTriggered, b.Pos);
                }
                if (dist > radius * radius || Player.Invulnerable > 0) continue;
                b.Active = false;
                if(Deflect(b)) continue;
                Hurt(b.Damage);
                MedicalPulse();
            }
            for (int i = 0; i < Bullets.Length; i++)
            {
                ref var b = ref Bullets[i];
                if (!b.Active) continue;
                b.Pos += b.Velocity * Tick;
                if ((b.Pos - ClampArena(b.Pos, Range.bulletRadius)).Sqr > 0) b.Active = false;
            }
        }
    }
}
