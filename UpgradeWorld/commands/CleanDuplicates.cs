namespace UpgradeWorld;

public class CleanDuplicatesCommand
{
  public CleanDuplicatesCommand()
  {
    FiltererParameters.Register("clean_duplicates", FiltererParameters.GetAutoComplete(FiltererParameters.CleanNames));
    Helper.Command("clean_duplicates", "[...args] - Removes duplicated objects.", (args) =>
    {
      FiltererParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new QueuedOperation(args.Context, pars.Pin, "Clean duplicates.", () =>
      {
        new CleanDuplicates(args.Context, pars.Pin, true, pars);
      }), pars.Start);
    });
  }
}
