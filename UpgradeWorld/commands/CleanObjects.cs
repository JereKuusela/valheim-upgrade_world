namespace UpgradeWorld;

public class CleanObjectsCommand
{
  public CleanObjectsCommand()
  {
    FiltererParameters.Register("clean_objects", FiltererParameters.GetAutoComplete(FiltererParameters.CleanNames));
    Helper.Command("clean_objects", "[...args] - Removes missing objects.", (args) =>
    {
      FiltererParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new QueuedOperation(args.Context, pars.Pin, "Clean objects.", () =>
      {
        var zdos = EntityOperation.GetZDOs(pars);
        new CleanObjects(args.Context, zdos, pars.Pin, true);
      }), pars.Start);
    });
  }
}
