using System;

namespace SecondSky.Core
{
    /// <summary>Engine-free movement math shared by the controller and the edit-mode tests.</summary>
    public static class Movement
    {
        public const float WalkSpeed = 4.2f;
        public const float TurnRate = 720f;
        public const float Deadzone = 0.15f;

        /// <summary>Maps stick input onto the ground plane relative to a camera yaw (Unity convention: yaw 0 looks along +Z).</summary>
        public static (float x, float z) CameraRelative(float inputX, float inputY, float cameraYawDegrees)
        {
            float magnitude = MathF.Sqrt(inputX * inputX + inputY * inputY);
            if (magnitude < Deadzone)
                return (0f, 0f);
            if (magnitude > 1f)
            {
                inputX /= magnitude;
                inputY /= magnitude;
            }

            float yaw = cameraYawDegrees * MathF.PI / 180f;
            float sin = MathF.Sin(yaw);
            float cos = MathF.Cos(yaw);
            return (cos * inputX + sin * inputY, -sin * inputX + cos * inputY);
        }

        /// <summary>Heading in degrees for a ground direction, matching Unity's Quaternion.LookRotation yaw.</summary>
        public static float HeadingOf(float x, float z) => MathF.Atan2(x, z) * 180f / MathF.PI;

        public static float DeltaAngle(float current, float target)
        {
            float delta = (target - current) % 360f;
            if (delta > 180f) delta -= 360f;
            if (delta < -180f) delta += 360f;
            return delta;
        }

        public static float TurnToward(float current, float target, float maxStep)
        {
            float delta = DeltaAngle(current, target);
            return current + Math.Clamp(delta, -maxStep, maxStep);
        }

        /// <summary>Exponential smoothing that is frame-rate independent.</summary>
        public static float Damp(float current, float target, float sharpness, float dt) =>
            target + (current - target) * MathF.Exp(-sharpness * dt);
    }
}
