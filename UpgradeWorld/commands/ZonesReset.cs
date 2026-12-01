namespace UpgradeWorld;

public class ZonesResetCommand
{
  public ZonesResetCommand()
  {
    var named = FiltererParameters.GetAutoComplete("altbiomes", "locations", "safeZones", "chance", "start", "force", "noEdges");
    var parameters = FiltererParameters.GetParameters(named);
    FiltererParameters.Register("zones_reset", named);
    Helper.Command("zones_reset", "[...args] - Destroys areas making them ungenerated. These areas will be generated when visited.", (args) =>
    {
      FiltererParameters pars = new(args);
      if (!pars.Valid(args.Context)) return;
      if (Helper.IsClient(args)) return;
      Executor.AddOperation(new ResetZones(args.Context, pars), pars.Start);
    }, () => parameters);
  }
}
