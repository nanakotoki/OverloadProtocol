using System;

namespace Overload.Core
{
    public sealed partial class GameSimulation
    {
        bool Move(PlayerInput input)
        {
            Player.Invulnerable = Countdown(Player.Invulnerable);
            Player.Flash = Countdown(Player.Flash);
            Player.Cooldown = Countdown(Player.Cooldown);
            if(Player.Cooldown<=0 && DashCharges<Pilot.dashes)
            {
                DashCharges++;
                if(DashCharges<Pilot.dashes) Player.Cooldown=DashCooldown;
            }
            Player.Overclock = Countdown(Player.Overclock);
            var direction = (input.Move.Sqr > 0 ? input.Move : input.Aim).Unit;
            if (direction.Sqr > 0) Player.Facing = direction;
            if (input.Dash && DashCharges>0 && Player.DashLeft<=0)
            {
                Player.DashDir = Player.Facing;
                Player.DashId++;
                Player.Images = 0;
                if(Stacks[2]>0)
                {
                    Vec2 end=ClampArena(Player.Pos+Player.DashDir*C.dashDistance,C.playerRadius);
                    AddField(FieldKind.DashWall,Player.Pos,end,6,Mod(2).b,Mod(2).a,1);
                    Trigger(2,Player.Pos,end);
                }
                Player.DashLeft = C.dashTime;
                if(DashCharges==Pilot.dashes) Player.Cooldown=DashCooldown;
                DashCharges--;
                Player.Invulnerable = Math.Max(Player.Invulnerable, C.dashInvulnerability+Count(Gear.Cloak)*Def(Gear.Cloak).duration);
                Events.Push(new CombatEvent { Kind = EventKind.PlayerDashed, Pos = Player.Pos,
                    To = ClampArena(Player.Pos + Player.DashDir * C.dashDistance, C.playerRadius) });
            }

            bool dashing = Player.DashLeft > 0;
            if (dashing)
            {
                // Integrate the fractional final tick. 0.16 s is 9.6 ticks, not 10.
                float step = Math.Min(Tick, Player.DashLeft);
                float elapsed = C.dashTime - Player.DashLeft;
                Vec2 velocity = Player.DashDir * (C.dashDistance / C.dashTime);
                while (Player.Images < C.afterimages)
                {
                    float dt = C.dashTime * Player.Images / C.afterimages - elapsed;
                    if (dt >= step) break;
                    Events.Push(new CombatEvent { Kind = EventKind.Afterimage,
                        Pos = ClampArena(Player.Pos + velocity * dt, C.playerRadius), To = Player.DashDir });
                    Player.Images++;
                }
                Player.Pos += velocity * step;
                Player.DashLeft -= step;
            }
            else
            {
                float speed = Pilot.speed * MoveRate * (Player.Overclock > 0 ? 1 + C.speedBonus : 1);
                Player.Pos += input.Move.Unit * (speed * Tick);
            }
            Player.Pos = ClampArena(Player.Pos, C.playerRadius);
            return dashing;
        }

        void Charge(float amount, EventKind kind, Vec2 point)
        {
            float before = Player.Energy;
            if(kind==EventKind.GrazeTriggered || kind==EventKind.PhaseThroughTriggered)
            {
                if(Tags[2]>=2) SetEffect(2,point);
                Trigger(9,point);
                amount*=ChargeRate/BaseCharge;
            }
            Player.Energy = Math.Min(C.maxEnergy, before + amount * BaseCharge);
            Events.Push(new CombatEvent { Kind = kind, Pos = point, Charge = Player.Energy - before });
        }

        void Phase(Vec2 from)
        {
            float r = maxRadius + C.playerRadius;
            int count = enemies.Query(from, (Player.Pos - from).Length + r, candidates);
            for (int i = 0; i < count; i++)
            {
                ref var e = ref Enemies[candidates[i]];
                r=e.Radius+C.playerRadius;
                if (!e.Active || e.LastDash == Player.DashId || Vec2.SegmentDistanceSq(e.Pos, from, Player.Pos) > r * r) continue;
                e.LastDash = Player.DashId;
                Phases++;
                Queue(8,e.Pos,Mod(8).a);
                Charge(C.phase, EventKind.PhaseThroughTriggered, e.Pos);
                if(Pilot.phaseDamage>0) Damage(candidates[i],Pilot.phaseDamage);
            }
        }

        void Pulse()
        {
            Player.Energy = Count(Gear.Battery)*Def(Gear.Battery).energy;
            Player.Overclock = C.overclock+Stacks[11]*Mod(11).a;
            extension=0;
            Pulses++;
            float r = PulseRadius;
            int cleared = 0, hits = 0;
            int count = bullets.Query(Player.Pos, r, projectiles);
            for (int i = 0; i < count; i++)
            {
                ref var b = ref Bullets[projectiles[i]];
                if ((b.Pos - Player.Pos).Sqr > r * r) continue;
                b.Active = false;
                cleared++;
            }
            count = enemies.Query(Player.Pos, r, candidates);
            for (int i = 0; i < count; i++)
            {
                int id = candidates[i];
                ref var e = ref Enemies[id];
                Vec2 delta = e.Pos - Player.Pos;
                if (!e.Active || delta.Sqr > r * r) continue;
                hits++;
                Push(id,delta,C.knockback,C.wallBase);
                Damage(id,C.pulseBase+C.pulsePerWave*WaveNumber);
            }
            Achievements.Record(6,cleared);
            AfterPulse(hits,cleared);
            Events.Push(new CombatEvent { Kind = EventKind.OverloadTriggered, Pos = Player.Pos,
                Radius = r, Amount = cleared, Hits = hits });
        }
    }
}
