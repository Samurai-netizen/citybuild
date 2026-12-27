using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.Tests.Properties;

/// <summary>
/// The acceptance property of M1-06: histories that also move and demolish buildings and cancel research (<see cref="CityGenerator.Generate"/>
/// with town management) keep every invariant of <c>04</c> section 10 on every step, and leave no worker, courier or good orphaned (invariant
/// 23). Fewer seeds than the plain property run: each history is replayed step by step.
/// </summary>
/// <param name="output">Receives how many moves, demolitions and cancellations the seeds applied.</param>
public sealed class TownManagementPropertyTests(ITestOutputHelper output)
{
    /// <summary>The minimum seeds per content before checking whether the sample has enough research cancellations.</summary>
    private const int _minSeeds = 120;

    /// <summary>The minimum successful cancellations each content sample must exercise.</summary>
    private const int _minCancellations = 3;

    /// <summary>Every invariant holds on every step of every seed's history, and the seeds really move, demolish and cancel.</summary>
    /// <param name="contentName">The content the seeds run with.</param>
    [Theory]
    [MemberData(nameof(PropertyContent.Names), MemberType = typeof(PropertyContent))]
    public void Observe_TownManagementHistories_KeepEveryInvariant(string contentName)
    {
        GameContent content = PropertyContent.Named(contentName);
        var failures = new List<string>();
        int moves = 0;
        int demolitions = 0;
        int cancels = 0;
        for (int seed = 0; seed < PropertyContent.Seeds && (seed < _minSeeds || cancels < _minCancellations); seed++)
        {
            CityHistory history = CityGenerator.Generate(content, seed, townManagement: true);
            moves += history.Operations.Count(operation => operation is CityOperation.MoveBuilding);
            demolitions += history.Operations.Count(operation => operation is CityOperation.DemolishBuilding);
            cancels += history.Operations.Count(operation => operation is CityOperation.CancelResearch);
            int current = seed;
            var checks = new InvariantChecks(
                content,
                (invariant, failure) => failures.Add($"Invariant {(int)invariant} ({invariant}), seed {current}: {failure}\n{history.Describe()}"),
                _ => { });
            try
            {
                InvariantObserver.Observe(content, history, new SeededRandom(~seed), checks);
            }
            catch (ArgumentException exception)
            {
                // A city the engine left invalid can't be copied for the next step: report it with the seed and the history.
                failures.Add($"Seed {seed}: the replay threw {exception.Message}\n{history.Describe()}");
            }
            if (failures.Count > 0)
            {
                break;
            }
        }

        output.WriteLine($"{contentName}: moves {moves}, demolitions {demolitions}, cancelled research {cancels}");
        Assert.True(failures.Count == 0, failures.FirstOrDefault());
        Assert.True(moves >= 50 && demolitions >= 50 && cancels >= _minCancellations, $"moves {moves}, demolitions {demolitions}, cancels {cancels}");
    }
}
