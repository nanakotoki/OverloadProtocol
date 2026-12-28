using System;

namespace Overload.Core
{
    public static class DamagePipeline
    {
        public static bool Roll(float chance, float sample, float cap) =>
            sample < Math.Clamp(chance,0,cap);

        public static int Absorb(ref EnemyEntity enemy,int damage)
        {
            int shield=Math.Min(enemy.Shield,damage);
            enemy.Shield-=shield;
            enemy.Hp-=damage-shield;
            return shield;
        }

        public static int Compute(float damage, float shock = 1, float globalBonus = 0,
            float tagBonus = 0, float critical = 1, float boss = 1) =>
            (int)MathF.Round(damage * (1 + globalBonus + tagBonus) * shock * critical * boss,
                MidpointRounding.AwayFromZero);
    }
}
