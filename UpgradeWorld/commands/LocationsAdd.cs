namespace UpgradeWorld;

public class LocationsAddCommand
{
  public LocationsAddCommand()
  {
    LocationOperation.Register("locations_add", FiltererParameters.ResetNames, "explored", "attempts");
    Helper.Command("locations_add", "[id1,id2,...] [attempts=1] [...args] - Adds missing locations to generated areas.", (args) =>
    {
      LocationIdParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.TryReadAttemptMultiplier(args.Context, out var attemptMultiplier) || !pars.Valid(args.Context)) return;
      var spawn = pars.Explored != false;
      var distribution = new DistributeLocations(args.Context, pars.Ids, pars, pars.Explored) { AttemptMultiplier = attemptMultiplier };
      Executor.AddOperation(distribution, !spawn && pars.Start);
      if (spawn)
        Executor.AddOperation(new SpawnLocations(args.Context, pars.Ids, pars) { SelectedLocations = distribution.LocationsToSpawn }, pars.Start);
    }, LocationOperation.AllIds);
  }
}
