namespace UpgradeWorld;

public class CleanLocationsCommand
{
  public CleanLocationsCommand()
  {
    FiltererParameters.Register("clean_locations", FiltererParameters.GetAutoComplete("limit", "locations", "chance", "start", "noEdges"));
    Helper.Command("clean_locations", "[...args] - Removes missing locations.", (args) =>
    {
      FiltererParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new QueuedOperation(args.Context, pars.Pin, "Clean locations.", () =>
      {
        var zdos = EntityOperation.GetZDOs(pars);
        new CleanLocations(args.Context, zdos, pars.Pin, true);
      }), pars.Start);
    });
  }
}
