using System;

namespace SecondSky.Core
{
    /// <summary>Joint angles in degrees (positive swings the limb forward) plus a vertical bob in metres.</summary>
    public struct Pose
    {
        public float LegL, LegR, KneeL, KneeR, ArmL, ArmR, ArmSpread, Chest, Head, Bob;
    }

    /// <summary>
    /// Procedural idle/walk cycle. The imported rigs carry no animation clips, so poses are
    /// generated from the same stride formulas the Godot build uses.
    /// </summary>
    public sealed class WalkCycle
    {
        public const float StrideLength = 1.05f;
        public const float LegSwing = 28f;
        public const float KneeBend = 38f;
        public const float ArmSwing = 24f;
        public const float StepBob = 0.045f;

        public float Phase { get; private set; }
        public float Blend { get; private set; }

        public Pose Advance(float speed, float dt, float time)
        {
            float target = Math.Clamp(speed / Movement.WalkSpeed, 0f, 1f);
            Blend = Movement.Damp(Blend, target, 10f, dt);
            Phase = (Phase + speed * dt / StrideLength * MathF.PI) % (MathF.PI * 2f);

            float s = MathF.Sin(Phase);
            float c = MathF.Cos(Phase);
            float breath = MathF.Sin(time * 2.1f);

            return new Pose
            {
                LegL = s * LegSwing * Blend,
                LegR = -s * LegSwing * Blend,
                KneeL = MathF.Max(0f, -c) * KneeBend * Blend,
                KneeR = MathF.Max(0f, c) * KneeBend * Blend,
                ArmL = -s * ArmSwing * Blend,
                ArmR = s * ArmSwing * Blend,
                ArmSpread = 6f + breath * 1.5f * (1f - Blend),
                Chest = 4f * Blend + breath * 0.8f * (1f - Blend),
                Head = -2f * Blend,
                Bob = MathF.Abs(c) * StepBob * Blend + breath * 0.006f * (1f - Blend),
            };
        }
    }
}
