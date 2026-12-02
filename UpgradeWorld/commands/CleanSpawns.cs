namespace UpgradeWorld;

public class CleanSpawnsCommand
{
  public CleanSpawnsCommand()
  {
    FiltererParameters.Register("clean_spawns", FiltererParameters.GetAutoComplete(FiltererParameters.CleanNames));
    Helper.Command("clean_spawns", "[...args] - Removes timtestamps from the spawn system.", (args) =>
    {
      FiltererParameters pars = new(args);
      if (!pars.Valid(args.Context)) return;
      if (Helper.IsClient(args)) return;
      Executor.AddOperation(new QueuedOperation(args.Context, pars.Pin, "Clean spawns.", () =>
      {
        var zdos = EntityOperation.GetZDOs(pars);
        new CleanSpawns(args.Context, zdos, pars.Pin, true);
      }), pars.Start);
    });
  }
}
