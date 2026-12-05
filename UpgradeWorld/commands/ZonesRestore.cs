namespace UpgradeWorld;

public class ZonesRestoreCommand
{
  public ZonesRestoreCommand()
  {
    FiltererParameters.Register("zones_restore", FiltererParameters.GetAutoComplete("altbiomes", "locations", "chance", "start", "noEdges"));
    Helper.Command("zones_restore", "[...args] - Restores missing zone control objects.", (args) =>
    {
      FiltererParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new RestoreZones(args.Context, pars), pars.Start);
    });
  }
}
