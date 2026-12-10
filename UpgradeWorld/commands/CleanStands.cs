namespace UpgradeWorld;

public class CleanStandsCommand
{
  public CleanStandsCommand()
  {
    FiltererParameters.Register("clean_stands", FiltererParameters.GetAutoComplete(FiltererParameters.CleanNames));
    Helper.Command("clean_stands", "[...args] - Removes missing objects from armor and item stands.", (args) =>
    {
      FiltererParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new QueuedOperation(args.Context, pars.Pin, "Clean stands.", () =>
      {
        var zdos = EntityOperation.GetZDOs(pars);
        new CleanStands(args.Context, zdos, pars.Pin, true);
      }), pars.Start);
    });
  }
}
