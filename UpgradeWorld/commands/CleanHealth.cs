namespace UpgradeWorld;

public class CleanHealthCommand
{
  public CleanHealthCommand()
  {
    FiltererParameters.Register("clean_health", FiltererParameters.GetAutoComplete("limit", "locations", "chance", "start", "noEdges"));
    Helper.Command("clean_health", "[...args] - Removes excess health data from creatures and structures.", (args) =>
    {
      FiltererParameters pars = new(args);
      if (!pars.Valid(args.Context)) return;
      if (Helper.IsClient(args)) return;
      Executor.AddOperation(new QueuedOperation(args.Context, pars.Pin, "Clean health.", () =>
      {
        var zdos = EntityOperation.GetZDOs(pars);
        new CleanHealth(args.Context, zdos, pars.Pin, true);
      }), pars.Start);
    });
  }
}
