namespace UpgradeWorld;

public class WorldResetCommand
{
  public WorldResetCommand()
  {
    var named = FiltererParameters.GetAutoComplete(FiltererParameters.ResetNames);
    var parameters = FiltererParameters.GetParameters(named);
    FiltererParameters.Register("world_reset", named);
    Helper.Command("world_reset", "[...args] - Resets zones and locations.", (args) =>
    {
      FiltererParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      var ids = LocationOperation.AllIds();
      Executor.AddOperation(new RemoveLocations(args.Context, [.. LocationOperation.AllIds()], pars), false);
      Executor.AddOperation(new DistributeLocations(args.Context, [.. LocationOperation.AllIds()], pars), false);
      Executor.AddOperation(new ResetZones(args.Context, pars), pars.Start);
    }, () => parameters);
  }
}
