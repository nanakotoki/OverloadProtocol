using System;

namespace Overload.Core
{
    [Serializable] public class Table<T> { public T[] items; }

    [Serializable] public class Constants
    {
        public float chargeRadius, chargeSeconds, chargeAmount, fenceWarning, fencePeriod, fenceDuration, beamRadius, beamCharge;
        public int fenceDamage;
        public int refreshBase, refreshStep;
        public int[] tierWeights;
        public float sellFraction;
        public int width, height, hud, cell, afterimages, maxEnergy, pulseBase, pulsePerWave;
        public float left, right, bottom, top, playerRadius, dashDistance, dashTime,
            dashInvulnerability, dashCooldown, phaseStop, kill, eliteKill, grazeRadius,
            graze, phase, pulseRadius, knockback, overclock, weaponCooldownFactor,
            speedBonus, hitFlash, spawnWarning, shockBonus, critCap, critFactor,
            wallSpeed, wallWindow, wallCooldown, wallBase, magnetRadius, magnetSpeed, droneSpeed;
        public Vec2 Clamp(Vec2 p, float r) => new Vec2(
            Math.Clamp(p.x, left + r, right - r), Math.Clamp(p.y, bottom + r, top - r));
    }

    [Serializable] public class Character
    {
        public string id, name, weapon, color;
        public int hp,dashes,phaseDamage,shopExtra,unlockCost;
        public string description;
        public bool randomModule;
        public float speed, chargeBonus, shockBonus, wallBonus, protection, dashCut, scrapBonus, vulnerability;
    }
    public enum Gun { Arc, Tesla, Rail, Flak, Missile, Mortar, Blade, Saw, Prism, Turret }
    public enum Species { Swarmer, Sniper, Splitter, Charger, Shielder, Bomber, Drone, Phaser, Drill, Twins, Overseer }
    public enum Style { Arc, Blast, Overload, Beam }

    [Serializable] public class Weapon
    {
        public string id, name;
        public int tags;
        public int[] damage, count, price, wall;
        public float[] cooldown, radius;
        public float range, bounceFactor, shockDuration, bonus, aim, duration, width,
            dot, angle, knock, speed, pull, distance, outer, ramp, interval;
        public bool Has(Style style) => (tags & (1 << (int)style)) != 0;
    }
    [Serializable] public class EnemyTable : Table<Enemy> { public float hpGrowth; }
    [Serializable] public class Enemy
    {
        public string id, name, color, alternate;
        public float snipeSpeed, rageSpeed, rageRate, snipeAngle, snipeInterval, summonInterval,
            phase2, phase3, rotation, slowRotation, inset, trackingInterval, trackingTurn, trackingTime, finale;
        public int shotDamage;
        public int hp, shots, damage, scrap, children, miniHp, miniScrap, limit;
        public float speed, interval, bulletSpeed, radius, warning, minRange, maxRange,
            miniSpeed, chargeSpeed, distance, recovery, shield;
    }
    [Serializable] public class Synergy
    {
        public string name, color;
        public int extraJumps, burn, burnPerWave, pierce, damage, perWave;
        public float extraShock, blastBonus, wallBonus, push, chargeBonus, cooldownCut,
            extend, cap, rangeBonus, interval;
    }
    [Serializable] public class Wave
    {
        public int wave, min, max;
        public int[] weights;
        public float duration, interval, scrapBonus;
        public string zone, boss, terrain;
        public bool Regular => string.IsNullOrEmpty(boss);
    }
    [Serializable] public class Training
    {
        public int wave;
        public Vec2 start;
        public string target;
        public Vec2[] positions;
        public float[] volleyDegrees;
        public float targetRadius, bulletRadius, hitProtection, respawn, pushDuration;
    }
    [Serializable] public class ModuleDef
    {
        public string id,name,description;
        public int style,cap;
        public float a,b,c;
    }
    [Serializable] public class Protocol
    {
        public string name;
        public string[] choices;
        public float[] values;
    }

    public enum RunPhase { Playing, Draft, Protocol, Shop, Complete }
    public struct Offer
    {
        public Gun Gun;
        public int Tier, Cost;
        public bool Locked;
        public bool IsItem;
        public Gear Item;
        public bool Available => IsItem || Tier>0;
    }
}
