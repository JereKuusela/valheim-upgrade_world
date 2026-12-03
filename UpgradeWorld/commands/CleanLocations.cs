namespace UpgradeWorld;

public class CleanLocationsCommand
{
  public CleanLocationsCommand()
  {
    FiltererParameters.Register("clean_locations", FiltererParameters.GetAutoComplete("limit", "locations", "chance", "start", "noEdges"));
    Helper.Command("clean_locations", "[...args] - Removes missing locations.", (args) =>
    {
      if (Helper.IsClient(args)) return;
      FiltererParameters pars = new(args);
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new QueuedOperation(args.Context, pars.Pin, "Clean locations.",
        () => new CleanLocations(args.Context, pars, true)), pars.Start);
    });
  }
}
