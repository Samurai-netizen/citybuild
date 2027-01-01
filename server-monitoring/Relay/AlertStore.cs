using System.Text.Json;

namespace Relay;

/// <summary>Owns validated rules, recent events and their atomic local persistence.</summary>
public sealed class AlertStore
{
    /// <summary>File exclusive to a Relay installation's alert state.</summary>
    private readonly string _file;

    /// <summary>Registry supplying definitions and live readings.</summary>
    private readonly MetricCatalog _catalog;

    /// <summary>Protects evaluation and concurrent operator updates.</summary>
    private readonly Lock _gate = new();

    /// <summary>Latest successfully persisted rules and events.</summary>
    private AlertSnapshot _state;

    /// <summary>In-memory consecutive intervals. Intervals restart after a service interruption.</summary>
    private readonly Dictionary<Guid, SustainedThreshold> _thresholds = [];

    /// <summary>Opens the private alert state file without starting evaluation.</summary>
    public AlertStore(string file, MetricCatalog catalog)
    {
        _file = Path.GetFullPath(file);
        _catalog = catalog;
        _state = File.Exists(_file)
            ? JsonSerializer.Deserialize<AlertSnapshot>(File.ReadAllText(_file)) ?? new([], [])
            : new([], []);
    }

    /// <summary>Returns the current immutable rule and event snapshot.</summary>
    public AlertSnapshot Read()
    {
        lock (_gate)
        {
            return _state;
        }
    }

    /// <summary>Creates or replaces a rule, validating its live metric and supported threshold.</summary>
    public AlertRule? Save(Guid id, AlertRule rule)
    {
        if (!double.IsFinite(rule.Threshold) || rule.DurationMinutes is < 1 or > 1440 ||
            rule.Direction is not ("above" or "below") ||
            !_catalog.Definitions().Any(metric => metric.Id == rule.MetricId && metric.Mode == "live"))
        {
            return null;
        }

        lock (_gate)
        {
            AlertRule? previous = _state.Rules.SingleOrDefault(item => item.Id == id);
            if ((id != Guid.Empty && previous is null) || (id == Guid.Empty && _state.Rules.Length >= 100))
            {
                return null;
            }

            // Pause/resume alone retains a latched breach. Changing the condition starts a new rule interval.
            AlertRule next = rule with { Id = id == Guid.Empty ? Guid.NewGuid() : id, Fired = false };
            if (previous is not null && next with { Enabled = previous.Enabled, Fired = previous.Fired } == previous)
            {
                next = next with { Fired = previous.Fired };
            }

            Persist(_state with { Rules = [.. _state.Rules.Where(item => item.Id != id), next] });
            _thresholds.Remove(next.Id);
            return next;
        }
    }

    /// <summary>Deletes a rule without erasing its recorded events.</summary>
    public bool Remove(Guid id)
    {
        lock (_gate)
        {
            AlertRule[] remaining = [.. _state.Rules.Where(rule => rule.Id != id)];
            if (remaining.Length == _state.Rules.Length)
            {
                return false;
            }

            Persist(_state with { Rules = remaining });
            _thresholds.Remove(id);
            return true;
        }
    }

    /// <summary>Marks an event read without changing the state of its threshold.</summary>
    public bool Acknowledge(Guid id)
    {
        lock (_gate)
        {
            if (!_state.Events.Any(item => item.Id == id))
            {
                return false;
            }

            Persist(_state with
            {
                Events = [.. _state.Events.Select(item => item.Id == id
                ? item with { Acknowledged = true } : item)]
            });
            return true;
        }
    }

    /// <summary>Checks each enabled rule against its metric's latest fresh sample.</summary>
    public void Evaluate(DateTimeOffset now)
    {
        lock (_gate)
        {
            if (!_state.Rules.Any(rule => rule.Enabled))
            {
                return;
            }

            var definitions = _catalog.Definitions().ToDictionary(metric => metric.Id);
            Dictionary<string, MetricSample?> observed = [];
            List<AlertEvent> events = [.. _state.Events];
            AlertRule[] rules = [.. _state.Rules];
            Dictionary<Guid, SustainedThreshold> transitions = [];
            bool changed = false;
            for (int index = 0; index < rules.Length; index++)
            {
                AlertRule rule = rules[index];
                if (!rule.Enabled || !definitions.TryGetValue(rule.MetricId, out MetricDefinition? metric) ||
                    metric.Mode != "live")
                {
                    continue;
                }

                if (!observed.TryGetValue(rule.MetricId, out MetricSample? sample))
                {
                    sample = _catalog.Read(rule.MetricId, now, 1)?.Samples.LastOrDefault();
                    observed.Add(rule.MetricId, sample);
                }

                SustainedThreshold next = _thresholds.TryGetValue(rule.Id, out SustainedThreshold? existing)
                    ? existing.Copy() : new() { Fired = rule.Fired };
                if (sample is null || sample.At > now || now - sample.At > TimeSpan.FromSeconds(metric.SampleSeconds * 2))
                {
                    next.BreakInterval();
                }
                else if (next.Observe(sample.At, sample.Value, rule.Direction == "above", rule.Threshold,
                    rule.DurationMinutes * 60, metric.SampleSeconds))
                {
                    events.Add(new AlertEvent(Guid.NewGuid(), rule.Id, rule.MetricId, sample.At, sample.Value!.Value));
                }

                if (next.Fired != rule.Fired)
                {
                    changed = true;
                    rules[index] = rule with { Fired = next.Fired };
                }

                transitions.Add(rule.Id, next);
            }

            if (changed)
            {
                Persist(new AlertSnapshot(rules, [.. events.OrderByDescending(item => item.At).Take(250)]));
            }

            foreach ((Guid id, SustainedThreshold threshold) in transitions)
            {
                _thresholds[id] = threshold;
            }
        }
    }

    /// <summary>Replaces the file atomically and adopts the state only after writing it.</summary>
    private void Persist(AlertSnapshot snapshot)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        string temporary = _file + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(snapshot));
        File.Move(temporary, _file, overwrite: true);
        _state = snapshot;
    }
}
