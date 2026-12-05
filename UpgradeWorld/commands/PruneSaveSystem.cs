namespace UpgradeWorld;

public class PruneSaveSystemCommand
{
  public PruneSaveSystemCommand()
  {
    FiltererParameters.Register("prune_savesystem", FiltererParameters.GetAutoComplete(FiltererParameters.CleanNames));
    Helper.Command("prune_savesystem", "[...args] - Removes objects and persistent events from non-generated zones (fix for old save system issues).", (args) =>
    {
      FiltererParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new QueuedOperation(args.Context, pars.Pin, "Prune save system.", () =>
      {
        var zdos = EntityOperation.GetZDOs(pars);
        new PruneSaveSystem(args.Context, zdos, pars);
      }), pars.Start);
    });
  }
}
