using CityBuilder.Simulation.Settlement;

namespace CityBuilder.Simulation.Tests.Properties;

/// <summary>
/// The sum of one or more settlement reports, so the reports of an advance split into pieces can be compared with the report of one advance
/// over the whole time: seconds and quantities add up, the completed buildings, research and goals and the tired couriers of all pieces are listed
/// together (sorted, as one report lists them), and the era changed if it changed in any piece. The courier seconds are left out: they are
/// the most one courier spent, which doesn't add up over pieces (a courier's spending is checked step by step, invariant 14).
/// </summary>
internal sealed class ReportTotals
{
    /// <summary>The seconds that passed, over all reports.</summary>
    private readonly long _elapsedSeconds;
    /// <summary>The quantity produced per item, over all reports.</summary>
    private readonly SortedDictionary<ItemId, long> _produced = [];
    /// <summary>The quantity consumed per item, over all reports.</summary>
    private readonly SortedDictionary<ItemId, long> _consumed = [];
    /// <summary>The quantity delivered to projects per item, over all reports.</summary>
    private readonly SortedDictionary<ItemId, long> _delivered = [];
    /// <summary>The quantity moved into stores per item, over all reports.</summary>
    private readonly SortedDictionary<ItemId, long> _moved = [];
    /// <summary>The quantity refunded by delivered upgrades per item, over all reports.</summary>
    private readonly SortedDictionary<ItemId, long> _refunded = [];
    /// <summary>The ids of the buildings that completed in any report, sorted.</summary>
    private readonly List<int> _completedBuildings = [];
    /// <summary>The research that completed in any report, sorted.</summary>
    private readonly List<ResearchId> _completedResearch = [];
    /// <summary>The Chronicle goals that completed in any report, sorted (M1-04).</summary>
    private readonly List<GoalId> _completedGoals = [];
    /// <summary>The couriers that got tired in any report, as <c>station/slot@second</c>, sorted.</summary>
    private readonly List<string> _tiredCouriers = [];
    /// <summary>Whether the era changed in any report.</summary>
    private readonly bool _eraChanged;

    /// <summary>Adds up the reports.</summary>
    private ReportTotals(IEnumerable<SettlementReport> reports)
    {
        foreach (SettlementReport report in reports)
        {
            _elapsedSeconds = checked(_elapsedSeconds + report.ElapsedSeconds);
            Add(_produced, report.Produced);
            Add(_consumed, report.Consumed);
            Add(_delivered, report.Delivered);
            Add(_moved, report.Moved);
            Add(_refunded, report.Refunded);
            _completedBuildings.AddRange(report.CompletedBuildings);
            _completedResearch.AddRange(report.CompletedResearch);
            _completedGoals.AddRange(report.CompletedGoals);
            _tiredCouriers.AddRange(report.TiredCouriers.Select(tired => StructuralEquality.Text(tired.StationId) + "/" + StructuralEquality.Text(tired.Slot) + "@" + StructuralEquality.Text(tired.At)));
            _eraChanged |= report.EraChanged;
        }

        _completedBuildings.Sort();
        _completedResearch.Sort();
        _completedGoals.Sort();
        _tiredCouriers.Sort(StringComparer.Ordinal);
    }

    /// <summary>The totals of the reports, in any number (none gives zeros and empty lists).</summary>
    public static ReportTotals Sum(params IEnumerable<SettlementReport> reports) => new(reports);

    /// <summary>Every value, as a path and a value: seconds, the quantities per item (produced, consumed, delivered, moved, refunded), the completions, the tired couriers, the era flag.</summary>
    public IReadOnlyList<(string Path, string Value)> Fields()
    {
        var fields = new List<(string Path, string Value)>
        {
            ("elapsedSeconds", StructuralEquality.Text(_elapsedSeconds)),
        };
        fields.AddRange(_produced.Select(item => ($"produced[{item.Key}]", StructuralEquality.Text(item.Value))));
        fields.AddRange(_consumed.Select(item => ($"consumed[{item.Key}]", StructuralEquality.Text(item.Value))));
        fields.AddRange(_delivered.Select(item => ($"delivered[{item.Key}]", StructuralEquality.Text(item.Value))));
        fields.AddRange(_moved.Select(item => ($"moved[{item.Key}]", StructuralEquality.Text(item.Value))));
        fields.AddRange(_refunded.Select(item => ($"refunded[{item.Key}]", StructuralEquality.Text(item.Value))));
        fields.Add(("completedBuildings", string.Join(",", _completedBuildings)));
        fields.Add(("completedResearch", string.Join(",", _completedResearch)));
        fields.Add(("completedGoals", string.Join(",", _completedGoals)));
        fields.Add(("tiredCouriers", string.Join(",", _tiredCouriers)));
        fields.Add(("eraChanged", _eraChanged ? "true" : "false"));
        return fields;
    }

    /// <summary>Adds each item's quantity to its total; an overflow throws.</summary>
    private static void Add(SortedDictionary<ItemId, long> totals, IReadOnlyDictionary<ItemId, long> quantities)
    {
        foreach (KeyValuePair<ItemId, long> quantity in quantities)
        {
            totals[quantity.Key] = checked(totals.GetValueOrDefault(quantity.Key) + quantity.Value);
        }
    }
}
