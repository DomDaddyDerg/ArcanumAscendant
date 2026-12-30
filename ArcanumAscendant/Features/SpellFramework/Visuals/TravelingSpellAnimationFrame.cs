using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed record TravelingSpellAnimationFrame(
    Vec3d Origin,
    Vec3d Velocity,
    Vec3d Position,
    float Age,
    float Elapsed,
    float Duration,
    float DeltaTime)
{
    public float Progress =>
        Duration > 0f
            ? System.Math.Clamp(
                Elapsed / Duration,
                0f,
                1f)
            : 1f;

    public bool IsTraveling =>
        Age < Duration;

    public Vec3d GetPositionAt(float time)
    {
        float elapsed = System.Math.Clamp(
            time,
            0f,
            Duration);

        return Origin.AddCopy(
            Velocity.X * elapsed,
            Velocity.Y * elapsed,
            Velocity.Z * elapsed);
    }
}