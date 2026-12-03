namespace UpgradeWorld;

public class LocationsListCommand
{
  public LocationsListCommand()
  {
    LocationOperation.Register("locations_list", ["locations", "safeZones", "force", "pin", "noEdges"], "log", "explored");
    Helper.Command("locations_list", "[id1,id2,...] [...args] - Lists locations showing their position and biome.", (args) =>
    {
      if (Helper.IsClient(args)) return;
      LocationIdParameters pars = new(args) { RequireId = false };
      if (!pars.Valid(args.Context)) return;
      new ListLocationPositions(args.Context, pars.Ids, pars.Log, pars);
    }, LocationOperation.AllIds);
  }
}
