using System.Text.Json.Nodes;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// A plant being walked forward one step at a time. The order of work inside a step is part of the rules (ADR 0017),
/// because changing it changes how plants live. Each value is rounded as it is set, so a saved plant and one never
/// saved can't drift apart. Sports and trait discovery (step 9 of that order) are not built yet.
/// </summary>
internal sealed class PlantWalk
{
    private const double DaysPerStep = 1.0 / 24;
    private const double SecondsPerDay = 86400;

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

    private long _stepsLived;
    private LifeStage _stage;
    private long _age;
    private double _hydration;
    private double _nutrients;
    private ConditionBand _band;
    private double _stress;
    private double _average;
    private double _sizeLoss;
    private int _flush;
    private long _deadheadOffset;
    private long _rebloomOffset;
    private double _spentFlowers;
    private double _damagedGrowth;
    private PlantDormancy? _dormancy;

    public PlantWalk(PlantLife life, PlantCheckpoint from, long stepsLived)
    {
        _life = life;
        _rules = life.Rules;
        _original = from.State;
        _stepsLived = stepsLived;

        AsOf = from.AsOf;
        IsAlive = from.IsAlive;
        _stage = from.Stage;
        _age = from.BiologicalAgeSeconds;
        (_hydration, _nutrients) = _original.Needs;
        (_band, _stress, _average, _sizeLoss) = _original.Condition;
        _flush = _original.Development.Flush;
        _deadheadOffset = _original.Development.DeadheadOffsetSeconds;
        _rebloomOffset = _original.Development.RebloomOffsetSeconds;
        _spentFlowers = _original.Pruning.SpentFlowers;
        _damagedGrowth = _original.Pruning.DamagedGrowth;
        _dormancy = _original.Dormancy;

        var hairs = Gene("TRI");
        var drying = _rules.Needs.Drying;
        _drying = drying.Base * (1 - (drying.DrtEffect * Gene("DRT")) - (drying.TriEffect * hairs));

        var use = life.Form.NutrientUsePerBiologicalDay;
        _nutrientsPerBiologicalDay = use.Base * (use.NutOffset + Gene("NUT"));

        var stress = _rules.Stress;
        var glowCost = life.Phenotype.HasTrait("LUM") ? stress.LumVigourCost * Gene("LUMI") : 0;
        var vigour = Math.Max(0, Gene("VIG") - glowCost);
        _riseFactor = stress.RiseVigour.Base + (stress.RiseVigour.VigEffect * vigour);
        _fall = stress.Fall * (stress.FallVigour.Base + (stress.FallVigour.VigEffect * vigour));

        _trapsFeedBelow = (double?)life.Phenotype.Traits.FirstOrDefault(trait => trait.Code == "CARN")?.SelfFeedsBelow;
        _trapGain = _rules.Traits.Carn.Gain * hairs;
    }

    public DateTimeOffset AsOf { get; private set; }

    public bool IsAlive { get; private set; }

    public IReadOnlyList<PlantEvent> Events => _events;

    private LifePlan Plan => _life.Plan;

    /// <summary>Lives one step, under the conditions at its start.</summary>
    public void Step(EnvironmentSnapshot conditions, IEnumerable<CareEvent> care)
    {
        foreach (var item in care)
        {
            Apply(item.Action);
        }

        Dry(conditions);
        var grown = Grow(conditions);
        UseNutrients(grown, conditions);
        ChangeStress(out var hasUnmetNeed);

        if (IsAlive && _dormancy is null)
        {
            ChangeDamage(hasUnmetNeed);
            ChangeStage(grown);
        }

        _average = PlantState.Round(((_average * _stepsLived) + 1 - _stress) / (_stepsLived + 1));
        _stepsLived++;
        AsOf += StepGrid.Step;
    }

    public PlantCheckpoint ToCheckpoint() => new()
    {
        AsOf = AsOf,
        Stage = _stage,
        IsAlive = IsAlive,
        BiologicalAgeSeconds = _age,
        State = _original with
        {
            Needs = new PlantNeeds(_hydration, _nutrients),
            Condition = new PlantCondition(_band, _stress, _average, _sizeLoss),
            Development = _original.Development with { Flush = _flush, DeadheadOffsetSeconds = _deadheadOffset, RebloomOffsetSeconds = _rebloomOffset },
            Pruning = _original.Pruning with { SpentFlowers = _spentFlowers, DamagedGrowth = _damagedGrowth },
            Dormancy = _dormancy,
        },
    };

    private double Gene(string locus) => (double)_life.Phenotype.GetValue(locus);

    private void Apply(CareAction action)
    {
        switch (action)
        {
            case CareAction.Water:
                var water = _rules.Needs.Water;
                _hydration = PlantState.Round(Math.Min(water.Max, 1 + Math.Max(0, _hydration - water.MoistLine)));
                if (_dormancy is not null)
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
                    var cap = _life.Form.DeadheadCap * Plan.FloweringSeconds;
                    var delay = Math.Min(_spentFlowers * cap, Math.Max(0, cap - _deadheadOffset));
                    _deadheadOffset += (long)Math.Round(delay);
                }

                _spentFlowers = 0;
                break;

            case CareAction.PruneDamage when _damagedGrowth >= _rules.Prune.MinimumTarget:
                _damagedGrowth = 0;
                break;

            case CareAction.PruneSpentFlowers or CareAction.PruneDamage:
                // Nothing to prune, so the cut takes healthy growth. It never kills by itself (ADR 0020, Q2).
                var cut = _rules.Prune.HealthyCut;
                _stress = PlantState.Round(Math.Min(Math.Max(_stress, cut.StressLimit), _stress + cut.Stress));
                LoseSize(cut.SizeLoss);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown care action.");
        }
    }

    private void Revive()
    {
        _dormancy = null;
        _stress = _rules.Traits.Res.ReviveStress;
        _band = ConditionBand.Wilting;
        Emit(PlantEventKinds.Revived);
    }

    private void Dry(EnvironmentSnapshot conditions)
    {
        var before = _hydration;
        _hydration = PlantState.Round(Math.Max(0, before - (_drying * conditions.Evaporation * DaysPerStep)));
        if (before >= _rules.Needs.DryBelow && _hydration < _rules.Needs.DryBelow)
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

        _age += _life.GrowthSecondsPerStep;
        return _life.GrowthSecondsPerStep;
    }

    private void UseNutrients(long grown, EnvironmentSnapshot conditions)
    {
        var before = _nutrients;
        var level = Math.Max(0, before - (_nutrientsPerBiologicalDay * grown / SecondsPerDay));

        if (level > 1)
        {
            level = Math.Max(1, level - (_rules.Needs.NutrientWashOut * DaysPerStep));
        }

        if (level < _trapsFeedBelow
            && conditions.SoilNutrients < _rules.Traits.Carn.PoorSoilBelow
            && _stage >= LifeStage.Seedling
            && _dormancy is null)
        {
            level += _trapGain * DaysPerStep;
        }

        _nutrients = PlantState.Round(level);
        if (before >= _rules.Needs.HungryBelow && _nutrients < _rules.Needs.HungryBelow)
        {
            Emit(PlantEventKinds.NeedsFood);
        }
    }

    private void ChangeStress(out bool hasUnmetNeed)
    {
        var rules = _rules.Stress;
        var isDry = _hydration < _rules.Needs.DryBelow;
        var dry = isDry ? rules.Rise.Dry : 0;
        var waterlogged = _hydration > 1 ? rules.Rise.Waterlogged : 0;
        var hungry = _nutrients < _rules.Needs.HungryBelow ? rules.Rise.Hungry : 0;
        var rootBurn = _nutrients > 1 ? rules.Rise.RootBurn : 0;

        var total = dry + waterlogged + hungry + rootBurn;
        hasUnmetNeed = total > 0;

        if (_dormancy is not null)
        {
            return;
        }

        if (hasUnmetNeed)
        {
            var worst = Math.Max(Math.Max(dry, waterlogged), Math.Max(hungry, rootBurn));
            var rise = (worst + (rules.OtherNeedsFactor * (total - worst))) * _riseFactor;
            rise *= _stress >= rules.SlowFrom ? rules.SlowFactor : 1;
            _stress = PlantState.Round(Math.Min(1, _stress + (rise * DaysPerStep)));
        }
        else
        {
            var fall = _fall * (1 - (rules.DamageSlowsFall * _damagedGrowth));
            _stress = PlantState.Round(Math.Max(0, _stress - (fall * DaysPerStep)));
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
            Die("neglect");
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
                _damagedGrowth = PlantState.Round(Math.Max(0, _damagedGrowth - (damage.ClearsWhenHealthy * DaysPerStep)));
                break;

            case ConditionBand.Wilting when hasUnmetNeed:
                _damagedGrowth = PlantState.Round(Math.Min(1, _damagedGrowth + (damage.Wilting * DaysPerStep)));
                break;

            case ConditionBand.Dying when hasUnmetNeed:
                _damagedGrowth = PlantState.Round(Math.Min(1, _damagedGrowth + (damage.Dying * DaysPerStep)));
                LoseSize(damage.SizeLossDying * DaysPerStep);
                break;
        }
    }

    private void LoseSize(double share) =>
        _sizeLoss = PlantState.Round(Math.Max(_sizeLoss, Math.Min(_rules.Damage.SizeLossMax, _sizeLoss + share)));

    // A fast plant can pass through more than one stage in a step, so each is taken in turn.
    private void ChangeStage(long grown)
    {
        EmitMilestones(grown);
        while (_age >= EndOfStage())
        {
            if (_stage == LifeStage.Flowering && Reblooms())
            {
                _flush = 2;
                _rebloomOffset = (long)Math.Round(_rules.Traits.Rebloom.FlushShare * (Plan.FloweringSeconds + _deadheadOffset));
                continue;
            }

            if (_stage == LifeStage.Senescent)
            {
                Die("old_age");
                return;
            }

            var from = _stage++;
            var detail = new JsonObject { ["from"] = StageCodes.ToCode(from), ["to"] = StageCodes.ToCode(_stage) };
            if (from == LifeStage.Seed)
            {
                detail["germinated"] = true;
            }

            Emit(PlantEventKinds.StageChanged, detail);
            EmitMilestones(grown);
        }

        if (_stage == LifeStage.Flowering)
        {
            _spentFlowers = PlantState.Round(Math.Min(1, _spentFlowers + (_rules.Prune.SpentFlowersPerBiologicalDay * grown / SecondsPerDay)));
        }
    }

    private long EndOfStage() => Plan.EndOf(_stage) + (_stage >= LifeStage.Flowering ? _deadheadOffset + _rebloomOffset : 0);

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

    private void Emit(string kind, JsonObject? detail = null) => _events.Add(new PlantEvent(AsOf, kind, detail?.ToJsonString()));
}
