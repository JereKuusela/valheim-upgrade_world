namespace UpgradeWorld;

public class LocationsAddCommand
{
  public LocationsAddCommand()
  {
    LocationOperation.Register("locations_add", FiltererParameters.ResetNames, "explored");
    Helper.Command("locations_add", "[id1,id2,...] [...args] - Adds missing locations to generated areas.", (args) =>
    {
      LocationIdParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      var spawn = pars.Explored != false;
      var distribution = new DistributeLocations(args.Context, pars.Ids, pars, pars.Explored);
      Executor.AddOperation(distribution, !spawn && pars.Start);
      if (spawn)
        Executor.AddOperation(new SpawnLocations(args.Context, pars.Ids, pars) { SelectedLocations = distribution.LocationsToSpawn }, pars.Start);
    }, LocationOperation.AllIds);
  }
}
