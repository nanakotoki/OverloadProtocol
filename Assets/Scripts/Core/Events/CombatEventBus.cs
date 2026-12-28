namespace Overload.Core
{
    public enum EventKind
    {
        WeaponFired, DamageDealt, EnemyKilled, PlayerDamaged, PlayerDashed,
        Afterimage, GrazeTriggered, PhaseThroughTriggered, OverloadTriggered,
        Beam, Explosion, Slash, Lightning, ShieldLink, WallImpact, ScrapPickedUp, Burn, SetTriggered, WaveCleared, ModuleTriggered, ItemTriggered, WeaponMerged,
        DrillImpact, BossPhaseChanged, BossDefeated, BeamCrossed, ZoneCharged
    }

    public struct CombatEvent
    {
        public EventKind Kind;
        public Vec2 Pos, To;
        public int Amount, Hits, RemainingHp, Tier;
        public float Charge, Radius;
        public bool Shock, Critical, Wall, Shield, Execute;
        public Gun Gun;
        public int Style, Emitter; // 1-based weapon mount, zero for world-space effects.
        public string Id;
    }

    public sealed class CombatEventBus
    {
        readonly CombatEvent[] events = new CombatEvent[512];
        int read, write;
        public void Push(CombatEvent e)
        {
            events[write] = e;
            write = (write + 1) % events.Length;
            if (write == read) read = (read + 1) % events.Length;
        }
        public bool TryPop(out CombatEvent e)
        {
            e = events[read];
            if (read == write) return false;
            read = (read + 1) % events.Length;
            return true;
        }
    }
}
