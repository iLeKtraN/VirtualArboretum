namespace VirtualArboretum.Plant.Core.Genetics;

/// <summary>How often a gene changes on its way into one seed, by the size of the change (phase 3, Q2).</summary>
/// <param name="Nudge">A number a little higher or lower, or another setting of a dormant trait.</param>
/// <param name="NewForm">Another allele of an ordinary gene, such as a flower colour.</param>
/// <param name="FirstStep">The first of two steps to a dormant trait, which shows nothing.</param>
/// <param name="SecondStep">The second, which switches it on.</param>
/// <param name="ActivationShared">Switching on in one step. All dormant traits that can do so share this chance.</param>
public sealed record SeedMutations(double Nudge, double NewForm, double FirstStep, double SecondStep, double ActivationShared);
