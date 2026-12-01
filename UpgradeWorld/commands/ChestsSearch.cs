namespace UpgradeWorld;
public class ChestsSearchCommand
{
  public ChestsSearchCommand()
  {
    FiltererParameters.Register("chests_search", DataParameters.GetAutoComplete([.. DataParameters.ObjectNames, "pin"]), CommandWrapper.ObjectIds);
    Helper.Command("chests_search", "[id1,id2,...] [...args] - Searchs contents of chests and stands.", (args) =>
    {
      DataParameters pars = new(args, true);
      if (!pars.Valid(args.Context)) return;
      if (Helper.IsClient(args)) return;
      new SearchChests(args.Context, pars.Ids(), pars);
    }, () => ZNetScene.instance.GetPrefabNames());
  }
}
