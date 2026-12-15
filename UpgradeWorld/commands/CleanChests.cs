namespace UpgradeWorld;

public class CleanChestsCommand
{
  public CleanChestsCommand()
  {
    FiltererParameters.Register("clean_chests", FiltererParameters.GetAutoComplete(FiltererParameters.CleanNames));
    Helper.Command("clean_chests", "[...args] - Removes missing objects from chests.", (args) =>
    {
      FiltererParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new QueuedOperation(args.Context, pars.Pin, "Clean chests.", () =>
      {
        var zdos = EntityOperation.GetZDOs(pars);
        new CleanChests(args.Context, zdos, pars.Pin, true);
      }), pars.Start);
    });
  }
}
