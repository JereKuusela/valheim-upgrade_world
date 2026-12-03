namespace UpgradeWorld;

public class LocationsCountCommand
{
  public LocationsCountCommand()
  {
    LocationOperation.Register("locations_count", ["locations", "safeZones", "force", "pin", "noEdges"], "log", "explored");
    Helper.Command("locations_count", "[id1,id2,...] [...args] - Counts locations and returns totals for each location type.", (args) =>
    {
      if (Helper.IsClient(args)) return;
      LocationIdParameters pars = new(args) { RequireId = false };
      if (!pars.Valid(args.Context)) return;
      new CountLocations(args.Context, pars.Ids, pars.Log, pars);
    }, LocationOperation.AllIds);
  }
}
