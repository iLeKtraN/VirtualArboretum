using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace VirtualArboretum.Plant.Core.Genetics;

/// <summary>
/// An immutable diploid genome in canonical text (ADR 0003, 0014): the header <c>VA1 C&lt;catalogue version&gt;</c>,
/// then the seed parent's strand, then the pollen parent's, each on its own line. There is only one way to write a
/// genome, so anything not already canonical is refused, and the hash of the text is its identity.
/// </summary>
public sealed class Genome : IEquatable<Genome>
{
    /// <summary>The version of the text format, stored beside each genome.</summary>
    public const int FormatVersion = 1;

    private readonly string[][] _strands;

    private Genome(GeneCatalogue catalogue, string[][] strands, string canonicalText)
    {
        Catalogue = catalogue;
        _strands = strands;
        CanonicalText = canonicalText;
        Hash = [.. SHA256.HashData(Encoding.UTF8.GetBytes(canonicalText))];
    }

    /// <summary>The catalogue version the genome was made under, which gives its values their meaning.</summary>
    public GeneCatalogue Catalogue { get; }

    /// <summary>The whole genome as text.</summary>
    public string CanonicalText { get; }

    /// <summary>SHA-256 of the canonical text in UTF-8.</summary>
    public ImmutableArray<byte> Hash { get; }

    /// <summary>Reads canonical text, such as a stored genome.</summary>
    /// <exception cref="FormatException">The text is not a canonical genome of this catalogue version.</exception>
    public static Genome Parse(string text, GeneCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(catalogue);

        var lines = text.Split('\n');
        if (lines.Length != 4 || lines[3].Length != 0)
        {
            throw new FormatException("Genome: expected a header and two strands, each ending in a line feed.");
        }

        var header = Header(catalogue);
        if (lines[0] != header)
        {
            throw new FormatException($"Genome: header is '{lines[0]}', expected '{header}'.");
        }

        return FromStrands(lines[1], lines[2], catalogue);
    }

    /// <summary>Builds a genome from its two strands, such as a founder file's.</summary>
    /// <param name="seedStrand">Strand 1, from the seed parent.</param>
    /// <param name="pollenStrand">Strand 2, from the pollen parent.</param>
    /// <param name="catalogue">The catalogue version the strands were written against.</param>
    /// <exception cref="FormatException">A strand is not canonical.</exception>
    public static Genome FromStrands(string seedStrand, string pollenStrand, GeneCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(seedStrand);
        ArgumentNullException.ThrowIfNull(pollenStrand);
        ArgumentNullException.ThrowIfNull(catalogue);

        string[][] strands = [ReadStrand(1, seedStrand, catalogue), ReadStrand(2, pollenStrand, catalogue)];
        return new Genome(catalogue, strands, $"{Header(catalogue)}\n{seedStrand}\n{pollenStrand}\n");
    }

    /// <summary>The two values at a locus, given by its position in the catalogue: seed parent's, then pollen parent's.</summary>
    internal (string Seed, string Pollen) ValuesAt(int locusIndex) => (_strands[0][locusIndex], _strands[1][locusIndex]);

    /// <summary>The same genome with one value changed on one strand, 0 for the seed parent's or 1 for the pollen parent's.</summary>
    internal Genome With(int strand, int locusIndex, string value)
    {
        string[][] strands = [[.. _strands[0]], [.. _strands[1]]];
        strands[strand][locusIndex] = value;
        return FromValues(strands[0], strands[1], Catalogue);
    }

    /// <summary>Builds a genome from the values of its two strands, in the catalogue's order.</summary>
    internal static Genome FromValues(IReadOnlyList<string> seedValues, IReadOnlyList<string> pollenValues, GeneCatalogue catalogue)
    {
        return FromStrands(Write(seedValues), Write(pollenValues), catalogue);

        string Write(IReadOnlyList<string> values) => string.Join(' ', values.Select((item, index) => $"{catalogue.Loci[index].Code}={item}"));
    }

    /// <inheritdoc />
    public bool Equals(Genome? other) => other is not null && CanonicalText == other.CanonicalText;

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as Genome);

    /// <inheritdoc />
    public override int GetHashCode() => CanonicalText.GetHashCode(StringComparison.Ordinal);

    /// <inheritdoc />
    public override string ToString() => CanonicalText;

    private static string Header(GeneCatalogue catalogue) =>
        string.Create(CultureInfo.InvariantCulture, $"VA{FormatVersion} C{catalogue.Version}");

    private static string[] ReadStrand(int number, string strand, GeneCatalogue catalogue)
    {
        var pairs = strand.Split(' ');
        if (pairs.Length != catalogue.Loci.Count)
        {
            throw new FormatException($"Genome: strand {number} has {pairs.Length} loci; catalogue version {catalogue.Version} has {catalogue.Loci.Count}.");
        }

        var values = new string[pairs.Length];
        for (var i = 0; i < pairs.Length; i++)
        {
            var locus = catalogue.Loci[i];
            var prefix = locus.Code + "=";
            if (!pairs[i].StartsWith(prefix, StringComparison.Ordinal))
            {
                throw new FormatException($"Genome: strand {number}, position {i + 1}: expected {prefix}<value>, found '{pairs[i]}'.");
            }

            values[i] = pairs[i][prefix.Length..];
            if (locus.FindProblem(values[i]) is { } problem)
            {
                throw new FormatException($"Genome: strand {number}: {problem}.");
            }
        }

        return values;
    }
}
