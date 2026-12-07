using System;
using System.Numerics;

namespace MinimapIcons;

internal static class MapProjection
{
    private const float CameraAngle = 38.7f * MathF.PI / 180;
    private static readonly Vector2 Factors = new(MathF.Cos(CameraAngle), MathF.Sin(CameraAngle));
    internal static Vector2 Project(Vector2 delta, float deltaZ, float scale) =>
        scale * Vector2.Multiply(new Vector2(delta.X - delta.Y, deltaZ - (delta.X + delta.Y)), Factors);
}
