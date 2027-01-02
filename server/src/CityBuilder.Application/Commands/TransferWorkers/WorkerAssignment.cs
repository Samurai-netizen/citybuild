namespace CityBuilder.Application.Commands.TransferWorkers;

/// <summary>An absolute staffing count for one job or project in the acting player's city.</summary>
/// <param name="BuildingId">The building or project id.</param>
/// <param name="Workers">The requested number of residents assigned to this target.</param>
public sealed record WorkerAssignment(int BuildingId, int Workers);
