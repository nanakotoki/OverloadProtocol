using System;

namespace Overload.Core
{
    [Serializable]
    public struct Vec2
    {
        public float x, y;
        public Vec2(float x, float y) { this.x = x; this.y = y; }
        public float Sqr => x * x + y * y;
        public float Length => MathF.Sqrt(Sqr);
        public Vec2 Unit => Sqr > 1e-10f ? this * (1 / Length) : default;
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.x + b.x, a.y + b.y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.x - b.x, a.y - b.y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.x * s, a.y * s);
        public static float Dot(Vec2 a, Vec2 b) => a.x * b.x + a.y * b.y;
        public static Vec2 AtAngle(float radians) => new Vec2(MathF.Cos(radians), MathF.Sin(radians));
        public static float SegmentDistanceSq(Vec2 point, Vec2 from, Vec2 to)
        {
            Vec2 delta = to - from;
            float t = delta.Sqr > 0 ? Math.Clamp(Dot(point - from, delta) / delta.Sqr, 0, 1) : 0;
            return (point - (from + delta * t)).Sqr;
        }
    }
}
