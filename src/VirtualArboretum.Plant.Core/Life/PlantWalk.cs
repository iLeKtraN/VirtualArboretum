using System.Collections.Immutable;
using System.Text.Json.Nodes;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// A plant being walked forward one step at a time. The order of work inside a step is part of the rules (ADR 0017),
/// because changing it changes how plants live. Each value is rounded as it is set, so a saved plant and one never
/// saved can't drift apart.
/// </summary>
internal sealed class PlantWalk
{
    private const double SecondsPerDay = 86400;
    private const double OutgrowingFrom = 5.0 / 6; // of the height that its place allows

    private static readonly LifeStageConverter StageCodes = new();
    private static readonly ConditionBandConverter BandCodes = new();

    private readonly PlantLife _life;
    private readonly CoreRules _rules;
    private readonly PlantState _original;
    private readonly List<PlantEvent> _events = [];

    // What the genes make of the rules. Rates are per day.
    private readonly double _drying;
    private readonly double _nutrientsPerBiologicalDay;
    private readonly double _riseFactor;
    private readonly double _fall;
    private readonly double? _trapsFeedBelow;
    private readonly double _trapGain;
    private readonly double _sportTrapGain;
    private readonly double _spentFlowersPerBiologicalDay;

    // How long the current step is: the whole hour, except in a projection.
    private double _days;
    private long _growth;

    private long _stepsLived;
    private int _restedSteps;
    private LifeStage _stage;
    private long _age;
    private double _hydration;
    private double _nutrients;
    private ConditionBand _band;
    private double _stress;
    private double _average;
    private double _sizeLoss;
    private int _cycle;
    private int _flush;
    private long _deadheadOffset;
    private long _rebloomOffset;
    private double _spentFlowers;
    private double _damagedGrowth;
    private PlantDormancy? _dormancy;
    private double _sizeShare;
    private int _prunedHeads;
    private double _newHeads;
    private long _heightSeconds;
    private long _nodeSeconds;
    private DateTimeOffset? _wokeAt;
    private ImmutableArray<string> _removedBranches;
    private ImmutableArray<string> _discoveredTraits;

    // What the gardener did this step.
    private bool _wasPruned;
    private bool _wasTouched;

    public PlantWalk(PlantLife life, PlantCheckpoint from, long stepsLived)
    {
        _life = life;
        _rules = life.Rules;
        _original = from.State;
        _stepsLived = stepsLived - from.RestedSteps;
        _restedSteps = from.RestedSteps;

        AsOf = from.AsOf;
        IsAlive = from.IsAlive;
        _stage = from.Stage;
        _age = from.BiologicalAgeSeconds;
        (_hydration, _nutrients) = _original.Needs;
        (_band, _stress, _average, _sizeLoss) = _original.Condition;
        _cycle = _original.Development.Cycle;
        _flush = _original.Development.Flush;
        _deadheadOffset = _original.Development.DeadheadOffsetSeconds;
        _rebloomOffset = _original.Development.RebloomOffsetSeconds;
        _spentFlowers = _original.Pruning.SpentFlowers;
        _damagedGrowth = _original.Pruning.DamagedGrowth;
        _dormancy = _original.Dormancy;
        _wokeAt = from.WokeAt;
        _sizeShare = from.SizeShare ?? PlantState.Round(life.SizeShareOf(_average));
        _prunedHeads = from.PrunedHeads;
        _newHeads = from.NewHeads;
        (_, _heightSeconds, _nodeSeconds) = life.Portrait.GrowthOf(from);
        _removedBranches = _original.Pruning.RemovedBranches;
        _discoveredTraits = _original.DiscoveredTraits;

        var hairs = Gene("TRI");
        var drying = _rules.Needs.Drying;
        _drying = drying.Base * (1 - (drying.DrtEffect * Gene("DRT")) - (drying.TriEffect * hairs)) * life.Pattern.DryingFactor;

        _nutrientsPerBiologicalDay = life.Pattern.NutrientsPerBiologicalDay;

        var stress = _rules.Stress;
        var glowCost = life.Phenotype.HasTrait("LUM") ? stress.LumVigourCost * Gene("LUMI") : 0;
        var vigour = Math.Max(0, Gene("VIG") - glowCost);
        _riseFactor = stress.RiseVigour.Base + (stress.RiseVigour.VigEffect * vigour);
        _riseFactor *= life.Pattern.StressRiseFactor;
        _fall = stress.Fall * (stress.FallVigour.Base + (stress.FallVigour.VigEffect * vigour));

        var traps = life.Phenotype.HasTrait("CARN");
        var sportTraps = !traps && life.Sport?.Phenotype.HasTrait("CARN") == true;
        _trapsFeedBelow = (double?)life.Catalogue.Traits.FirstOrDefault(trait => trait.Code == "CARN")?.SelfFeedsBelow;
        _trapGain = traps ? _rules.Traits.Carn.Gain * hairs : 0;
        _sportTrapGain = sportTraps ? _rules.Traits.Carn.Gain * _rules.Traits.Carn.SportShare * (double)life.Sport!.Phenotype.GetValue("TRI") : 0;
        _spentFlowersPerBiologicalDay = life.Pattern.SpentFlowersPerBiologicalDay;
    }

    public DateTimeOffset AsOf { get; private set; }

    public bool IsAlive { get; private set; }

    public IReadOnlyList<PlantEvent> Events => _events;

    /// <summary>The first event that a prediction may give away.</summary>
    public PlantEvent? FirstExpectedEvent { get; private set; }

    public SportBranch? NewSport { get; private set; }

    private LifePlan Plan => _life.Plan;

    private bool IsAsleep => _dormancy is { Reason: DormancyReason.Winter };

    private bool HasSport => _life.Sport is { } sport && _age >= sport.AgeSeconds;

    private bool HasUncutSport => HasSport && !_removedBranches.Contains(SportBranch.OnlyKey);

    /// <summary>Lives one step, under the conditions at its start.</summary>
    /// <param name="conditions">The world at the start of the step.</param>
    /// <param name="care">The care given in it.</param>
    /// <param name="share">Less than 1 for a projection, which stops part of the way and must never be saved.</param>
    public void Step(EnvironmentSnapshot conditions, IEnumerable<CareEvent> care, double share = 1)
    {
        if (_stage == LifeStage.Seed && !conditions.SeedsMaySprout)
        {
            // It rests: nothing touches it, not even care, and its life hasn't begun.
            _restedSteps++;
            AsOf += StepGrid.Step;
            return;
        }

        _days = StepGrid.Step.TotalDays * share;
        _growth = (long)(_life.GrowthSecondsPerStep * share);
        (_wasPruned, _wasTouched) = (false, false);
        SleepOrWake(conditions);
        var before = new Growth(_age, _heightSeconds, _nodeSeconds);
        var heightBefore = _life.Portrait.HeightCm(before, _sizeShare, _sizeLoss);
        TakeFromSoil(conditions, share);
        foreach (var item in care)
        {
            Apply(item);
        }

        Dry(conditions);
        var grown = Grow(conditions);
        UseNutrients(grown, conditions);
        ChangeStress(conditions, out var hasUnmetNeed);

        if (IsAlive && _dormancy is null)
        {
            ChangeDamage(hasUnmetNeed);
            ChangeStage(grown);
            GrowSport(grown);
        }

        DiscoverTraits(conditions);

        if (IsAsleep)
        {
            _restedSteps++; // nobody is judged by a winter
        }
        else
        {
            _average = PlantState.Round(((_average * _stepsLived) + 1 - _stress) / (_stepsLived + 1));
            _stepsLived++;
            if (StayUnder(conditions.HeadroomCentimetres, heightBefore))
            {
                _nodeSeconds = before.NodeSeconds;
            }

            ChangeSizeShare(before);
            StayUnder(conditions.HeadroomCentimetres, heightBefore); // it can also fill out with better care
            TellOutgrowing(conditions.HeadroomCentimetres, heightBefore);
        }

        AsOf += StepGrid.Step;
    }

    public PlantCheckpoint ToCheckpoint() => new()
    {
        AsOf = AsOf,
        Stage = _stage,
        IsAlive = IsAlive,
        BiologicalAgeSeconds = _age,
        HasSport = HasSport,
        RestedSteps = _restedSteps,
        WokeAt = _wokeAt,
        SizeShare = _sizeShare,
        PrunedHeads = _prunedHeads,
        NewHeads = _newHeads,
        HeightSeconds = _heightSeconds,
        NodeSeconds = _nodeSeconds,
        State = _original with
        {
            Needs = new PlantNeeds(_hydration, _nutrients),
            Condition = new PlantCondition(_band, _stress, _average, _sizeLoss),
            Development = _original.Development with { Cycle = _cycle, Flush = _flush, DeadheadOffsetSeconds = _deadheadOffset, RebloomOffsetSeconds = _rebloomOffset },
            Pruning = _original.Pruning with { SpentFlowers = _spentFlowers, DamagedGrowth = _damagedGrowth, RemovedBranches = _removedBranches },
            Dormancy = _dormancy,
            DiscoveredTraits = _discoveredTraits,
        },
    };

    private double Gene(string locus) => (double)_life.Phenotype.GetValue(locus);

    private void Apply(CareEvent care)
    {
        var action = care.Action;
        _wasPruned |= action is CareAction.PruneSpentFlowers or CareAction.PruneDamage or CareAction.PruneSport;

        switch (action)
        {
            case CareAction.Water:
                var water = _rules.Needs.Water;
                _hydration = PlantState.Round(Math.Min(water.Max, 1 + Math.Max(0, _hydration - water.MoistLine)));
                if (_dormancy is { Reason: DormancyReason.Drought })
                {
                    Revive();
                }

                break;

            case CareAction.Feed:
                var feed = _rules.Needs.Feed;
                _nutrients = PlantState.Round(Math.Min(feed.Max, _nutrients + feed.Amount));
                break;

            case CareAction.PruneSpentFlowers when _spentFlowers >= _rules.Prune.MinimumTarget:
                // Once seeding has started there is nothing left to delay; the cut only tidies.
                if (_stage == LifeStage.Flowering)
                {
                    var cap = _life.Pattern.DeadheadCap * Plan.FloweringSeconds;
                    var delay = Math.Min(_spentFlowers * cap, Math.Max(0, cap - _deadheadOffset));
                    _deadheadOffset += (long)Math.Round(delay);
                }

                _prunedHeads += _life.Portrait.CountSpentHeads(ToCheckpoint(), [.. care.Pods.Where(pod => pod.Flowering == _cycle).Select(pod => pod.Head)]);
                _spentFlowers = 0;
                break;

            case CareAction.PruneDamage when _damagedGrowth >= _rules.Prune.MinimumTarget:
                _damagedGrowth = 0;
                break;

            case CareAction.PruneSpentFlowers or CareAction.PruneDamage:
                // Nothing to prune, so the cut takes healthy growth.
                CutHealthyGrowth();
                break;

            case CareAction.PruneSport:
                // A second cut, such as a repeated tap, finds no branch.
                if (HasUncutSport)
                {
                    _removedBranches = _removedBranches.Add(SportBranch.OnlyKey);
                    CutHealthyGrowth();
                }

                break;

            case CareAction.Touch:
                _wasTouched = true;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown care action.");
        }
    }

    // It never kills by itself (ADR 0020, Q2).
    private void CutHealthyGrowth()
    {
        var cut = _rules.Prune.HealthyCut;
        _stress = PlantState.Round(Math.Min(Math.Max(_stress, cut.StressLimit), _stress + cut.Stress));
        LoseSize(cut.SizeLoss);
    }

    private void Revive()
    {
        _dormancy = null;
        _stress = _rules.Traits.Res.ReviveStress;
        _band = ConditionBand.Wilting;
        Emit(PlantEventKinds.Revived);
    }

    /// <summary>Falls asleep after a run of cold days and wakes after a run of warm ones, or indoors (ADR 0037).</summary>
    private void SleepOrWake(EnvironmentSnapshot conditions)
    {
        if (_life.Pattern.Rest is not { } rest)
        {
            return;
        }

        if (IsAsleep && !(conditions.TenDayTemperature <= rest.WakesAbove))
        {
            _dormancy = null;
            _wokeAt = AsOf;
            Emit(PlantEventKinds.Revived, new JsonObject { ["reason"] = "winter" });
            if (_hydration < _rules.Needs.DryBelow)
            {
                Emit(PlantEventKinds.NeedsWater); // its soil dried out meanwhile, which only matters from now on
            }
        }
        else if (_dormancy is null && _stage > LifeStage.Seed && conditions.TenDayTemperature < rest.SleepsBelow)
        {
            _dormancy = new PlantDormancy(DormancyReason.Winter, AsOf);
            _wokeAt = null;
            Emit(PlantEventKinds.Dormant, new JsonObject { ["reason"] = "winter" });

            // It drops its flowers, and pods are ripe. Whatever it was doing, it wakes with leaves to grow first.
            // Buds that wait through the winter have some of that time behind them, or all of it.
            if (Plan.LeavesBetween is { } usual)
            {
                var leaves = (long)Math.Round(usual * (1 - _life.Genes.WaitingBuds));
                if (_stage is LifeStage.Flowering or LifeStage.Seeding)
                {
                    var from = _stage;
                    StartLeaves(_age, leaves);
                    EmitStageChange(from);
                }
                else if (_stage == LifeStage.Vegetative && _cycle > 1)
                {
                    _rebloomOffset = _age + leaves - Plan.EndOf(LifeStage.Vegetative);
                }
            }
        }
    }

    // The next flowering comes after a time with leaves only, counted from this age.
    private void StartLeaves(long age, long leaves)
    {
        _stage = LifeStage.Vegetative;
        _cycle++;
        _flush = 1;
        _spentFlowers = 0;
        _prunedHeads = 0;
        _newHeads = 0;
        _deadheadOffset = 0;
        _rebloomOffset = age + leaves - Plan.EndOf(LifeStage.Vegetative);
    }

    // What the garden gives at the start of a day, before the gardener does anything (ADR 0044). Soil gives no water away once it is half
    // dry, so a plant never gets thirsty by it.
    private void TakeFromSoil(EnvironmentSnapshot conditions, double share)
    {
        if (conditions.WaterFromNeighbours != 0)
        {
            _hydration = PlantState.Round(Math.Max(0, _hydration + (conditions.WaterFromNeighbours * share)));
            if (_dormancy is { Reason: DormancyReason.Drought } && _hydration >= _rules.Needs.DryBelow)
            {
                Revive();
            }
        }

        if (conditions.FoodFromSoil > 0)
        {
            _nutrients = PlantState.Round(Math.Max(_nutrients, Math.Min(1, _nutrients + (conditions.FoodFromSoil * share))));
        }
    }

    private void Dry(EnvironmentSnapshot conditions)
    {
        var before = _hydration;
        var drying = IsAsleep ? _drying * _life.Pattern.Rest!.DryingFactor : _drying;
        var level = Math.Max(0, before - (drying * conditions.Evaporation * _days));
        if (conditions.RainMillimetres > 0 && _rules.Needs.Rain is { } rain && level < 1)
        {
            // A step's share of the hour, for a projection.
            level = Math.Min(1, level + (rain.FillPerMillimetre * conditions.RainMillimetres * (_days / StepGrid.Step.TotalDays)));
        }

        _hydration = PlantState.Round(level);
        if (_dormancy is { Reason: DormancyReason.Drought } && _hydration > before && _hydration >= _rules.Needs.DryBelow)
        {
            Revive();
        }

        if (before >= _rules.Needs.DryBelow && _hydration < _rules.Needs.DryBelow && !IsAsleep)
        {
            Emit(PlantEventKinds.NeedsWater);
        }
    }

    /// <summary>Ages the plant if the world and its condition allow. Returns the biological seconds gained.</summary>
    private long Grow(EnvironmentSnapshot conditions)
    {
        if (!conditions.GrowthPermitted || _dormancy is not null || _band >= ConditionBand.Wilting)
        {
            return 0;
        }

        var before = new Growth(_age, _heightSeconds, _nodeSeconds);
        _age += _growth;
        var hasLeavesAlone = _stage == LifeStage.Vegetative && HasFlowered && _age <= _life.Portrait.BudsFormAt(_rebloomOffset);
        (_, _heightSeconds, _nodeSeconds) = _life.Portrait.Grow(before, _age, hasLeavesAlone);
        return _growth;
    }

    private void UseNutrients(long grown, EnvironmentSnapshot conditions)
    {
        var before = _nutrients;
        var level = Math.Max(0, before - (_nutrientsPerBiologicalDay * grown / SecondsPerDay));

        if (level > 1)
        {
            level = Math.Max(1, level - (_rules.Needs.NutrientWashOut * _days));
        }

        if (level < _trapsFeedBelow
            && conditions.SoilNutrients < _rules.Traits.Carn.PoorSoilBelow
            && _stage >= LifeStage.Seedling
            && _dormancy is null)
        {
            level += (_trapGain + (HasUncutSport ? _sportTrapGain : 0)) * _days;
        }

        _nutrients = PlantState.Round(level);
        if (before >= _rules.Needs.HungryBelow && _nutrients < _rules.Needs.HungryBelow)
        {
            Emit(PlantEventKinds.NeedsFood);
        }
    }

    private void ChangeStress(EnvironmentSnapshot conditions, out bool hasUnmetNeed)
    {
        var rules = _rules.Stress;
        var isDry = _hydration < _rules.Needs.DryBelow;
        var dry = isDry ? rules.Rise.Dry : 0;
        var waterlogged = _hydration > 1 ? rules.Rise.Waterlogged : 0;
        var hungry = _nutrients < _rules.Needs.HungryBelow ? rules.Rise.Hungry : 0;
        var rootBurn = _nutrients > 1 ? rules.Rise.RootBurn : 0;

        var frost = conditions.IsFreezing ? rules.Rise.Frost ?? 0 : 0;
        hasUnmetNeed = dry + waterlogged + hungry + rootBurn + frost > 0;

        if (_stress >= _life.Pattern.FrostStressLimit)
        {
            frost = 0; // it has done what it can, but nothing gets better while it freezes
        }

        var total = dry + waterlogged + hungry + rootBurn + frost;
        if (IsAsleep)
        {
            hasUnmetNeed = false;
        }
        else if (_dormancy is not null)
        {
            return;
        }

        if (hasUnmetNeed)
        {
            var worst = Math.Max(Math.Max(Math.Max(dry, waterlogged), Math.Max(hungry, rootBurn)), frost);
            var rise = (worst + (rules.OtherNeedsFactor * (total - worst))) * _riseFactor;
            rise *= _stress >= rules.SlowFrom ? rules.SlowFactor : 1;
            _stress = PlantState.Round(Math.Min(1, _stress + (rise * _days)));
        }
        else
        {
            var fall = _fall * (1 - (rules.DamageSlowsFall * _damagedGrowth));
            _stress = PlantState.Round(Math.Max(0, _stress - (fall * _days)));
        }

        MoveBand();

        if (_stress < 1)
        {
            return;
        }

        if (isDry && total == dry && _life.Phenotype.HasTrait("RES"))
        {
            _dormancy = new PlantDormancy(DormancyReason.Drought, AsOf);
            Emit(PlantEventKinds.Dormant, new JsonObject { ["reason"] = "drought" });
        }
        else
        {
            Die(frost > 0 ? "frost" : "neglect");
        }
    }

    private void MoveBand()
    {
        var before = _band;
        while (_band < ConditionBand.Dying && _stress >= StartOf(_band + 1))
        {
            _band++;
        }

        while (_band > ConditionBand.Healthy && _stress < StartOf(_band) - _rules.Stress.BandMargin)
        {
            _band--;
        }

        if (_band != before)
        {
            var kind = _band < before ? PlantEventKinds.Recovered : _band switch
            {
                ConditionBand.Stressed => PlantEventKinds.Stressed,
                ConditionBand.Wilting => PlantEventKinds.Wilted,
                _ => PlantEventKinds.Dying,
            };
            Emit(kind, new JsonObject { ["from"] = BandCodes.ToCode(before), ["to"] = BandCodes.ToCode(_band) });
        }
    }

    private double StartOf(ConditionBand band) => band switch
    {
        ConditionBand.Stressed => _rules.Stress.Bands.Stressed,
        ConditionBand.Wilting => _rules.Stress.Bands.Wilting,
        ConditionBand.Dying => _rules.Stress.Bands.Dying,
        _ => 0,
    };

    private void ChangeDamage(bool hasUnmetNeed)
    {
        var damage = _rules.Damage;
        switch (_band)
        {
            case ConditionBand.Healthy:
                _damagedGrowth = PlantState.Round(Math.Max(0, _damagedGrowth - (damage.ClearsWhenHealthy * _days)));
                break;

            case ConditionBand.Wilting when hasUnmetNeed:
                _damagedGrowth = PlantState.Round(Math.Min(1, _damagedGrowth + (damage.Wilting * _days)));
                break;

            case ConditionBand.Dying when hasUnmetNeed:
                _damagedGrowth = PlantState.Round(Math.Min(1, _damagedGrowth + (damage.Dying * _days)));
                LoseSize(damage.SizeLossDying * _days);
                break;
        }
    }

    private void LoseSize(double share) =>
        _sizeLoss = PlantState.Round(Math.Max(_sizeLoss, Math.Min(_rules.Damage.SizeLossMax, _sizeLoss + share)));

    // It follows the average up at any time, and down only as fast as growth allows. Rounded up, so that rounding takes nothing away.
    private void ChangeSizeShare(Growth before)
    {
        const double Unit = 1e6;
        var kept = Math.Ceiling((_sizeShare * _life.Portrait.ShareKept(before, new Growth(_age, _heightSeconds, _nodeSeconds)) * Unit) - 1e-3) / Unit;
        _sizeShare = PlantState.Round(Math.Max(_life.SizeShareOf(_average), kept));
    }

    // At the ceiling it gets no taller, nor any new nodes after its first flowering, and all else goes on. It never shrinks because of it
    // (ADR 0043). Returns whether it was held.
    private bool StayUnder(double? headroom, double heightBefore)
    {
        var growth = new Growth(_age, _heightSeconds, _nodeSeconds);
        var most = Math.Max(headroom ?? double.PositiveInfinity, heightBefore);
        if (_life.Portrait.HeightCm(growth, _sizeShare, _sizeLoss) <= most)
        {
            return false;
        }

        _heightSeconds = _life.Portrait.HoldAt(most, growth, _sizeShare, _sizeLoss).HeightSeconds;
        return true;
    }

    private void TellOutgrowing(double? headroom, double heightBefore)
    {
        if (headroom is not { } most || !IsAlive)
        {
            return;
        }

        var height = _life.Portrait.HeightCm(new Growth(_age, _heightSeconds, _nodeSeconds), _sizeShare, _sizeLoss);
        if (heightBefore < most * OutgrowingFrom && height >= most * OutgrowingFrom)
        {
            Emit(PlantEventKinds.Outgrowing, new JsonObject { ["height_cm"] = Math.Round(height, 1), ["ceiling_cm"] = most });
        }
    }

    // A fast plant can pass through more than one stage in a step, so each is taken in turn.
    private void ChangeStage(long grown)
    {
        EmitMilestones(grown);
        while (_age >= EndOfStage())
        {
            if (_stage == LifeStage.Flowering && Reblooms())
            {
                _flush = 2;
                _rebloomOffset += (long)Math.Round(_rules.Traits.Rebloom.FlushShare * (Plan.FloweringSeconds + _deadheadOffset));
                continue;
            }

            if (_stage == LifeStage.Senescent)
            {
                Die("old_age");
                return;
            }

            var from = _stage;
            if (Plan.LeavesBetween is { } leaves && HasFlowered && from != LifeStage.Flowering)
            {
                // Round again, or into old age if it has had its time.
                if (_age >= Plan.AgesFrom)
                {
                    _stage = LifeStage.Senescent;
                }
                else if (from == LifeStage.Seeding)
                {
                    StartLeaves(EndOfStage(), leaves);
                }
                else
                {
                    _stage = LifeStage.Flowering;
                }
            }
            else
            {
                _stage++;
            }

            EmitStageChange(from);
            EmitMilestones(grown);
        }

        if (_stage == LifeStage.Flowering)
        {
            _spentFlowers = PlantState.Round(Math.Min(1, _spentFlowers + (_spentFlowersPerBiologicalDay * grown / SecondsPerDay)));
            if (_newHeads < _prunedHeads * _life.Genes.NewBuds)
            {
                _newHeads = PlantState.Round(_life.Portrait.GrowNewHeads(ToCheckpoint(), grown / SecondsPerDay));
            }
        }
    }

    private bool HasFlowered => _cycle > 1 || _stage >= LifeStage.Flowering;

    private long EndOfStage()
    {
        var end = Plan.EndOf(_stage) + (HasFlowered ? _deadheadOffset + _rebloomOffset : 0);
        return Plan.LeavesBetween is null ? end
            : _stage == LifeStage.Senescent ? Plan.EndOf(_stage) // however often it flowered
            : _stage == LifeStage.Vegetative && HasFlowered ? Math.Min(end, Plan.AgesFrom)
            : end;
    }

    private void EmitStageChange(LifeStage from)
    {
        var detail = new JsonObject { ["from"] = StageCodes.ToCode(from), ["to"] = StageCodes.ToCode(_stage) };
        if (from == LifeStage.Seed)
        {
            detail["germinated"] = true;
        }

        Emit(PlantEventKinds.StageChanged, detail);
    }

    private bool Reblooms() =>
        _flush == 1 && _life.Phenotype.HasTrait("RBL") && _average >= _rules.Traits.Rebloom.AverageAtLeast;

    private void EmitMilestones(long grown)
    {
        foreach (var (code, stage, age) in Plan.Milestones)
        {
            if (stage == _stage && age > _age - grown && age <= _age)
            {
                Emit(PlantEventKinds.Milestone, new JsonObject { ["code"] = code });
            }
        }
    }

    private void Die(string cause)
    {
        IsAlive = false;
        Emit(PlantEventKinds.Died, new JsonObject { ["cause"] = cause });
    }

    private void GrowSport(long grown)
    {
        if (IsAlive && _life.Sport is { } sport && sport.AgeSeconds > _age - grown && sport.AgeSeconds <= _age)
        {
            NewSport = new SportBranch(SportBranch.OnlyKey, sport.Genome, AsOf);
            Emit(PlantEventKinds.SportArose, new JsonObject { ["branch_key"] = SportBranch.OnlyKey, ["locus"] = sport.LocusCode });
        }
    }

    private void DiscoverTraits(EnvironmentSnapshot conditions)
    {
        if (!IsAlive)
        {
            return;
        }

        Discover(_life.Phenotype.Traits, conditions, branchKey: null);
        if (HasUncutSport)
        {
            Discover(_life.Sport!.Phenotype.Traits, conditions, SportBranch.OnlyKey);
        }
    }

    private void Discover(IReadOnlyList<Trait> traits, EnvironmentSnapshot conditions, string? branchKey)
    {
        foreach (var trait in traits)
        {
            if (!_discoveredTraits.Contains(trait.Code) && Shows(trait.Code, conditions))
            {
                _discoveredTraits = _discoveredTraits.Add(trait.Code);
                var detail = new JsonObject { ["trait"] = trait.Code };
                if (branchKey is not null)
                {
                    detail["branch_key"] = branchKey;
                }

                Emit(PlantEventKinds.TraitDiscovered, detail);
            }
        }
    }

    // The table in ADR 0021, and F29 (frost) and F40 (neighbours) in docs/spec/phase-3.md. A sleeping plant shows nothing but its sleep.
    private bool Shows(string traitCode, EnvironmentSnapshot conditions)
    {
        if (_dormancy is not null)
        {
            return traitCode == "RES" && !IsAsleep;
        }

        var hasLeaves = _stage >= LifeStage.Seedling;
        var inFlower = _stage == LifeStage.Flowering;
        return traitCode switch
        {
            "CARN" => hasLeaves,
            "LUM" => hasLeaves && !conditions.IsDaylight,
            "NFR" => inFlower && !conditions.IsDaylight,
            "MOOD" or "THN" => hasLeaves && _band >= ConditionBand.Stressed,
            "MIME" or "MIMB" or "MIMM" or "IRI" => inFlower,
            "MNB" => inFlower && _life.IsFullMoon(conditions),
            "XSP" => _wasPruned,
            "SUN" => hasLeaves && conditions.IsDaylight,
            "FRMW" or "FRMK" => _stage >= LifeStage.Vegetative,
            "PODR" or "PODX" => _stage == LifeStage.Seeding,
            "RBL" => _flush == 2,
            "TCH" => hasLeaves && _wasTouched,
            "FRS" => hasLeaves && conditions.IsFreezing,
            "WRN" => hasLeaves && conditions.IsNeighbourStressed,
            _ => false, // RES while awake, and traits whose effect belongs to a later phase
        };
    }

    private void Emit(string kind, JsonObject? detail = null)
    {
        var item = new PlantEvent(AsOf, kind, detail?.ToJsonString());
        _events.Add(item);
        if (!PlantEventKinds.IsSurprise(kind))
        {
            FirstExpectedEvent ??= item;
        }
    }
}
