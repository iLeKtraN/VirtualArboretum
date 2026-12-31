using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// The genes of the plant language that shape a life and what can be seen of it (contract/plant-language.md, sections 2
/// and 3). A genome from before the language lacks them and is read with the values that annuals always lived by.
/// </summary>
/// <param name="Woodiness"><c>WOD</c>: 0 is green, 1 is bark.</param>
/// <param name="Flowerings"><c>CYC</c>: how many its life holds.</param>
/// <param name="LeafyShare"><c>LFY</c>: the share of each cycle with leaves only.</param>
/// <param name="RestsBelow"><c>RST</c>: the °C below which it falls asleep, or 0 for never.</param>
/// <param name="EvergreenShare"><c>EVG</c>: the share of its leaves that it keeps while it rests.</param>
/// <param name="Hardiness"><c>HRD</c>: how well it stands frost.</param>
/// <param name="Stems"><c>BAS</c>: stems from the ground at full growth.</param>
/// <param name="NodeDistance"><c>INT</c>: the distance between nodes, against 10 cm.</param>
/// <param name="NewBuds"><c>NBD</c>: how many new heads follow each pruned one.</param>
/// <param name="FadingDays"><c>FDE</c>: the biological days in which all open heads fade.</param>
/// <param name="WakesWarmerBy"><c>WKE</c>: how many °C warmer than <c>RST</c> it has to be for it to wake.</param>
/// <param name="ClearShare"><c>CLR</c>: the share of the main stem without side shoots, from the ground.</param>
/// <param name="HeightAtFirstFlower"><c>HFF</c>: the share of its height that it has by its first full bloom.</param>
/// <param name="NodesAtFirstFlower"><c>NFF</c>: the share of its nodes that it has by its first flower.</param>
/// <param name="WaitingBuds"><c>BDW</c>: the share of the leafy time that a winter rest stands for.</param>
internal sealed record LifeGenes(
    double Woodiness, int Flowerings, double LeafyShare, double RestsBelow, double EvergreenShare, double Hardiness, int Stems, double NodeDistance, double NewBuds,
    double FadingDays, double WakesWarmerBy, double ClearShare, double HeightAtFirstFlower, double NodesAtFirstFlower, double WaitingBuds)
{
    public static LifeGenes Of(Phenotype phenotype)
    {
        return new LifeGenes(
            Woodiness: Value("WOD", 0),
            Flowerings: Whole("CYC", 1),
            LeafyShare: Value("LFY", 0),
            RestsBelow: Value("RST", 0),
            EvergreenShare: Value("EVG", 0),
            Hardiness: Value("HRD", 0),
            Stems: Whole("BAS", 1),
            NodeDistance: Value("INT", 1),
            NewBuds: Value("NBD", 1),
            FadingDays: Value("FDE", 25),
            WakesWarmerBy: Value("WKE", 3),
            ClearShare: Value("CLR", 0.25m),
            HeightAtFirstFlower: Value("HFF", 1),
            NodesAtFirstFlower: Value("NFF", 1),
            WaitingBuds: Value("BDW", 0));

        double Value(string locus, decimal usual) => (double)(phenotype.FindValue(locus) ?? usual);

        // The mean of two whole numbers can lie halfway between them, and then goes up.
        int Whole(string locus, decimal usual) => (int)Math.Round(phenotype.FindValue(locus) ?? usual, MidpointRounding.AwayFromZero);
    }
}
