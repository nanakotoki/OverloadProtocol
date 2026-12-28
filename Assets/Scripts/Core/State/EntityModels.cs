namespace Overload.Core
{
    public struct PlayerInput
    {
        public Vec2 Move, Aim;
        public bool Dash, Pulse;
    }

    public struct PlayerState
    {
        public Vec2 Pos, Facing, DashDir;
        public int Hp, DashId, Images, Scrap;
        public float GlobalBonus, CritChance, WallBonus;
        public float Cooldown, Invulnerable, DashLeft, Energy, Overclock, Flash;
    }

    public struct EnemyEntity
    {
        public Vec2 Pos, Push, Aim;
        public Species Type;
        public bool Mini, Dummy, Elite;
        public float Vulnerable;
        public bool Boss => Type>=Species.Drill;
        public int Cycle, Twin;
        public float Special, Summon;
        public int Serial, MaxHp, Shield, Drop, Stamp;
        public float Mark;
        public float Radius, Warning, Rush, Recovery, WallCd, WallWindow, WallBase, BurnIn;
        public int Hp, LastDash, PushSlot;
        public float Shock, FireIn, Flash, Respawn, PushLeft;
        public bool Active => Hp > 0 && Respawn <= 0;
    }

    public struct BulletEntity
    {
        public Vec2 Pos, Velocity;
        public bool Active, Grazed, Guided;
        public float Turn, Tracking;
        public int Damage;
    }

    public struct WeaponInstance
    {
        public Gun Gun;
        public int Tier, Lock, Lock2;
        public float Cooldown, AimTime, Focus, Focus2, Spin;
        public Vec2 Origin, Aim;
        public int TotalDamageDealt, TotalKills;
        // Target and firing directions in degrees. A charged shot retains its original line.
        public float AimAngle, FireAngle, LastFireTime;
        public int FireCount;
        public void Fired(float time)
        {
            FireCount++;
            LastFireTime=time;
            FireAngle=AimAngle;
        }

        public WeaponInstance ResetTimers(int tier)
        {
            return new WeaponInstance { Gun=Gun, Tier=tier, TotalDamageDealt=TotalDamageDealt, TotalKills=TotalKills };
        }
    }
    public enum ShotKind { Flak, Missile, Mortar, Wave, MachineGun, Drone, Reflected, Wisp }
    public struct Shot
    {
        public ShotKind Kind;
        public Vec2 Pos, Dir, Destination;
        public float Age;
        public int Tier, Pierce, Target, Serial, SourceSlot;
        public float Left, Speed, Damage, Width;
        public bool Bounce;
    }
    public enum FieldKind { Gravity, Fire, Ion, Turret, SecondRing, DashWall, Cluster }
    public struct Field
    {
        public FieldKind Kind;
        public Vec2 Pos, End;
        public int Tier, Slot;
        public float Left, Timer, Radius, Damage, LastFireTime;
    }
    public struct Scrap { public Vec2 Pos; public int Value; public bool Attracted; }
}
