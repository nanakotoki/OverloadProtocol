using System;

namespace Overload.Core
{
    public enum Gear { Coolant, Claw, Plate, Thruster, Lens, Glass, Mines, Shield, Combo, Deflect, Med, Magnet, Battery, Interest, Cloak, Execution }

    [Serializable] public sealed class ItemDef
    {
        public string id, name, description, details;
        public int rarity, price, cap, hp, armor, damage, perWave, threshold, limit, heal, energy, count;
        public float attack, move, scrap, magnet, taken, dashCut, crit, reach, power,
            distance, duration, radius, extra, period, chance, multiplier, fraction;

        public bool ValidEffects(Gear gear)
        {
            switch(gear)
            {
                case Gear.Coolant: return attack>0 && move<0;
                case Gear.Claw: return scrap>0 && magnet>0 && taken>0;
                case Gear.Plate: return hp>0 && armor>0 && move<0;
                case Gear.Thruster: return move>0 && dashCut>0 && hp<0;
                case Gear.Lens: return crit>0 && reach>0;
                case Gear.Glass: return power>0 && hp<0;
                case Gear.Mines: return distance>0 && duration>0 && radius>0 && damage>0 && perWave>0 && extra>0;
                case Gear.Shield: return threshold>0 && limit>0;
                case Gear.Combo: return period>0 && power>0 && limit>0;
                case Gear.Deflect: return chance>0 && multiplier>0;
                case Gear.Med: return fraction>0 && heal>0 && radius>0;
                case Gear.Magnet: return period>0 && duration>0;
                case Gear.Battery: return energy>0 && multiplier>0;
                case Gear.Interest: return fraction>0 && limit>0;
                case Gear.Cloak: return duration>0 && count>0 && damage>0 && perWave>0;
                case Gear.Execution: return power>0 && chance>0 && duration>0 && extra>0;
                default: return false;
            }
        }
    }
}
