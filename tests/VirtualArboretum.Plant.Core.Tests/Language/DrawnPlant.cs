using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace VirtualArboretum.Plant.Core.Tests.Language;

using Vector = (double X, double Y, double Z);

/// <summary>
/// A plant built as contract/plant-language.md, section 4, says. The program never draws, so this is only here to check that
/// what it sends means the same to both teams.
/// </summary>
internal sealed class DrawnPlant
{
    private readonly string _id;
    private readonly Genes _genes;
    private readonly State _state;
    private readonly Branch? _branch;

    public DrawnPlant(string id, Genes genes, State state, Branch? branch)
    {
        (_id, _genes, _state, _branch) = (id, genes, state, branch);
        for (var stem = 1; stem <= (int)Math.Ceiling(state.Stems); stem++)
        {
            GrowStem(stem);
        }
    }

    public List<Shoot> Shoots { get; } = [];

    public int Leaves { get; private set; }

    /// <summary>The tips that can flower, in the order in which they get their heads.</summary>
    public List<string> Tips => [.. TipsFound.Order(Comparer<string>.Create(ComparePaths))];

    public string? Stub { get; private set; }

    private List<string> TipsFound { get; } = [];

    /// <summary>First four bytes of the hash of a part's name and a purpose.</summary>
    public static uint Draw(string id, string part, string purpose) =>
        BinaryPrimitives.ReadUInt32BigEndian(SHA256.HashData(Encoding.UTF8.GetBytes($"[\"GL-1\",\"{id}\",\"{part}\",\"{purpose}\"]")));

    /// <summary>The numbers of the heads there are: a cut took the oldest without a pod.</summary>
    public static List<int> HeadsLeft(double count, int pruned, IReadOnlyList<int> pods)
    {
        var left = new List<int>();
        for (var head = 0; left.Count < Math.Ceiling(count); head++)
        {
            if (pruned > 0 && !pods.Contains(head))
            {
                pruned--;
            }
            else
            {
                left.Add(head);
            }
        }

        return left;
    }

    /// <summary>Where a head sits, by its number alone.</summary>
    public (string Path, int Stalk) SiteOf(int head) => Tips is { Count: > 0 } tips ? (tips[head % tips.Count], (head / tips.Count) + 1) : ("1", head + 1);

    /// <summary>Those with the fewest steps from the ground first, then by number.</summary>
    public static int ComparePaths(string one, string other)
    {
        var (first, second) = (Steps(one), Steps(other));
        return first.Length != second.Length ? first.Length - second.Length : first.Zip(second, (a, b) => a - b).FirstOrDefault(difference => difference != 0);

        static int[] Steps(string path) => Array.ConvertAll(path.Split('/', '.'), int.Parse);
    }

    private void GrowStem(int stem)
    {
        var path = $"{stem}";
        var bearing = Radians((137.507764 * (stem - 2)) + (20 * Xi(path, "bearing")));
        var lean = stem == 1 ? 0 : Radians(Math.Clamp(_genes.LEN * (1 + (0.4 * Xi(path, "lean"))), 0, 85));
        var along = new Vector(Math.Sin(lean) * Math.Cos(bearing), Math.Cos(lean), Math.Sin(lean) * Math.Sin(bearing));
        var grown = Math.Min(1, _state.Stems - stem + 1);
        var length = _state.HeightCm * (stem == 1 ? 1 : 0.9 + (0.12 * Xi(path, "length"))) * grown;
        var away = stem == 1 ? 0 : _state.HeightCm * _genes.THK;
        var foot = new Vector(Math.Cos(bearing) * away, 0, Math.Sin(bearing) * away);
        if (_state.Nodes > 0)
        {
            Grow(_genes, path, foot, along, Unit(Square((1, 0, 0), along)), length, length * _genes.THK, _state.Nodes * grown, 0, stem <= (_state.FloweringStems ?? 0));
        }
        else
        {
            Shoots.Add(new Shoot(path, foot, Add(foot, along, length), length * _genes.THK, 1));
        }
    }

    private void Grow(Genes genes, string part, Vector from, Vector t, Vector e, double length, double thickness, double nodes, int order, bool bears)
    {
        var (places, turn) = genes.PHY switch { "alternate" => (1, 137.507764), "opposite" => (2, 90.0), _ => (3, 60.0) };
        var whole = (int)Math.Ceiling(nodes - 1e-9);
        var kept = genes.LVS * (1 - _state.LeavesFallen);
        var at = from;
        for (var node = 1; node <= whole; node++)
        {
            if (node > 1)
            {
                var bend = Add(Scale(Square((0, 1, 0), t), Radians(12) * genes.GRV), e, Radians(6) * Xi($"{part}/{node}", "turn"));
                var angle = Math.Min(Length(bend), Radians(20));
                if (Length(bend) > 1e-9)
                {
                    t = Unit(Add(Scale(t, Math.Cos(angle)), Unit(bend), Math.Sin(angle)));
                    e = Unit(Square(e, t));
                }
            }

            var (grown, u, f) = (Math.Min(1, nodes - node + 1), Math.Min(1, node / nodes), Cross(t, e));
            at = Add(at, t, length / nodes * grown);
            if (_branch is { } branch && branch.Path == $"{part}/{node}.0")
            {
                if (branch.Genes is null)
                {
                    Stub = branch.Path;
                }
                else if (branch.Size > 0)
                {
                    Side(branch.Genes, branch.Path, 0, length * branch.Genes.BLR * Math.Max(0.25, 1 - (branch.Genes.API * u)) * branch.Size);
                }
            }

            for (var place = 1; place <= places; place++)
            {
                var path = $"{part}/{node}.{place}";
                var hasShoot = false;
                if (order < 3 && node < whole && (order > 0 || node >= (_state.BranchesFrom ?? int.MaxValue)) && Share(path, "branch") < genes.BRP)
                {
                    var side = length * genes.BLR * (1 - (genes.API * u)) * Math.Clamp((nodes - node) / 3, 0, 1) * (1 + (0.1 * Xi(path, "length")));
                    if (side >= _state.HeightCm * 0.03)
                    {
                        hasShoot = true;
                        Side(genes, path, place, side);
                    }
                }

                var leaf = genes.LFL * Math.Clamp((nodes - node + 1) / 3, 0.35, 1) * grown * _state.LeafSize;
                if (kept > 0 && node > (nodes * (1 - kept)) + 1e-9 && leaf > 0 && !(order == 0 && hasShoot))
                {
                    Leaves++;
                }
            }

            void Side(Genes own, string path, int place, double sideLength)
            {
                var phi = Radians(((node - 1) * turn) + (place == 0 ? 180.0 / places : (place - 1) * 360.0 / places));
                var r = Add(Scale(e, Math.Cos(phi)), f, Math.Sin(phi));
                var a = Radians(Math.Clamp(own.BRA + (3 * Xi(path, "angle")), 5, 95));
                var surface = GenesOf(part);
                var thick = Math.Max(0.1, (1 - (2 * u / 3)) * (1 + (surface.SWL * Math.Exp(-Math.Pow((u - surface.SWP) / 0.2, 2)))));
                Grow(own, path, at, Add(Scale(t, Math.Cos(a)), r, Math.Sin(a)), Add(Scale(r, Math.Cos(a)), t, -Math.Sin(a)),
                    sideLength, thickness * thick / 2, Math.Clamp(nodes * sideLength / length, 1, 24), order + 1, bears);
            }
        }

        Shoots.Add(new Shoot(part, from, at, thickness, whole));
        if (bears && !IsOnBranch(part) && Share(part, "flower") < genes.FLN)
        {
            TipsFound.Add(part);
        }
    }

    private bool IsOnBranch(string part) => _branch is { } branch && (part + "/").StartsWith(branch.Path + "/", StringComparison.Ordinal);

    private Genes GenesOf(string part) => IsOnBranch(part) ? _branch!.Genes! : _genes;

    private double Share(string part, string purpose) => Draw(_id, part, purpose) / Math.Pow(2, 32);

    private double Xi(string part, string purpose) => (2 * Share(part, purpose)) - 1;

    private static double Radians(double degrees) => degrees * Math.PI / 180;

    private static Vector Add(Vector a, Vector b, double times) => (a.X + (b.X * times), a.Y + (b.Y * times), a.Z + (b.Z * times));

    private static Vector Scale(Vector a, double times) => (a.X * times, a.Y * times, a.Z * times);

    private static Vector Square(Vector a, Vector to) => Add(a, to, -((a.X * to.X) + (a.Y * to.Y) + (a.Z * to.Z)));

    private static Vector Cross(Vector a, Vector b) => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    private static double Length(Vector a) => Math.Sqrt((a.X * a.X) + (a.Y * a.Y) + (a.Z * a.Z));

    private static Vector Unit(Vector a) => Scale(a, 1 / Length(a));

    internal sealed record Shoot(string Path, Vector Base, Vector Tip, double Thickness, int Internodes);

    // Named as in the language.
    internal sealed record Genes(
        double BRA, double BRP, double BLR, double API, double GRV, string PHY, double THK, double LVS, double LFL, double LEN, double FLN, double SWL = 0, double SWP = 0);

    internal sealed record State(double HeightCm, double Nodes, double Stems, int? BranchesFrom, double LeafSize, double LeavesFallen, int? FloweringStems);

    internal sealed record Branch(string Path, double Size, Genes? Genes);
}
