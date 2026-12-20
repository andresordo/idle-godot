using System;
using System.Numerics;

namespace Idle.Simulation.State;

public sealed class BeeState : CombatTargetState
{
    private const float FlightRadius = 1.35f;
    private const float BobHeight = 0.16f;
    private const float HoverHeight = 0.85f;
    private const float ApproachSpeed = 8f;
    private const float ReturnSpeed = 3f;
    private readonly Vector3 _home;
    private readonly double _periodSeconds;
    private double _phase;
    private Vector3? _combatPosition;
    private Vector3? _returnPosition;

    internal BeeState(Vector3 home, double periodSeconds, double initialPhase)
    {
        _home = home;
        _periodSeconds = periodSeconds;
        _phase = initialPhase;
        UpdateFigureEight();
    }

    public float Heading { get; private set; }

    public override bool IsEngaged => _combatPosition.HasValue;

    internal override void Engage(Vector3 playerPosition, float reach)
    {
        var offset = Position - playerPosition;
        offset.Y = 0;
        var direction = offset == Vector3.Zero ? Vector3.UnitZ : Vector3.Normalize(offset);
        _returnPosition ??= Position;
        _combatPosition = playerPosition + direction * reach + Vector3.UnitY * HoverHeight;
        Heading = MathF.Atan2(-direction.X, -direction.Z);
    }

    internal override void Disengage()
    {
        _combatPosition = null;
    }

    internal override void Advance(TimeSpan elapsed)
    {
        var seconds = elapsed.TotalSeconds;
        if (_combatPosition is { } opponent)
        {
            FlyTo(opponent, ApproachSpeed, seconds);
            return;
        }

        if (_returnPosition is { } home)
        {
            var offset = home - Position;
            Heading = MathF.Atan2(offset.X, offset.Z);
            seconds = FlyTo(home, ReturnSpeed, seconds);
            if (Position != home)
                return;

            _returnPosition = null;
        }

        _phase = (_phase + Math.Tau * seconds / _periodSeconds) % Math.Tau;
        UpdateFigureEight();
    }

    private double FlyTo(Vector3 destination, float speed, double seconds)
    {
        var offset = destination - Position;
        var travelSeconds = offset.Length() / speed;
        if (seconds >= travelSeconds)
        {
            Position = destination;
            return seconds - travelSeconds;
        }

        Position += offset * (float)(seconds / travelSeconds);
        return 0;
    }

    private void UpdateFigureEight()
    {
        var phase = (float)_phase;
        var (sin, cos) = MathF.SinCos(phase);
        Position = _home + new Vector3(
            FlightRadius * cos,
            BobHeight * MathF.Sin(5 * phase),
            FlightRadius * sin * cos);
        Heading = MathF.Atan2(-sin, MathF.Cos(2 * phase));
    }
}
