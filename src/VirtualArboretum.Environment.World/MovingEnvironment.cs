using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Environment.World;

/// <summary>The world of a plant that has been moved: each time belongs to the spot it was in then (R5).</summary>
public sealed class MovingEnvironment : IEnvironment
{
    private readonly IReadOnlyList<(DateTimeOffset Since, IEnvironment Spot)> _stays;

    /// <param name="stays">Where the plant was and since when, oldest first. The first also covers everything before it.</param>
    public MovingEnvironment(IReadOnlyList<(DateTimeOffset Since, IEnvironment Spot)> stays)
    {
        ArgumentNullException.ThrowIfNull(stays);
        if (stays.Count == 0 || stays.Zip(stays.Skip(1)).Any(pair => pair.First.Since >= pair.Second.Since))
        {
            throw new ArgumentException("There must be at least one stay, each later than the one before.", nameof(stays));
        }

        _stays = stays;
    }

    /// <inheritdoc />
    public EnvironmentSnapshot Sample(DateTimeOffset worldTime)
    {
        EnvironmentPort.RequireUtc(worldTime);
        var spot = _stays[0].Spot;
        for (var stay = _stays.Count - 1; stay > 0; stay--)
        {
            if (_stays[stay].Since <= worldTime)
            {
                spot = _stays[stay].Spot;
                break;
            }
        }

        return spot.Sample(worldTime);
    }
}
