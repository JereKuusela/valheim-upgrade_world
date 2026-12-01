namespace UpgradeWorld;

public class ObjetsRefreshCommand
{
  public ObjetsRefreshCommand()
  {
    FiltererParameters.Register("objects_refresh", DataParameters.GetAutoComplete([.. DataParameters.ObjectNames, "start", "pin"]), CommandWrapper.ObjectIds);
    Helper.Command("objects_refresh", "[id1,id2,...] [...args] - Refreshes / respawn objects.", (args) =>
    {
      DataParameters pars = new(args, false);
      if (!pars.Valid(args.Context)) return;
      if (Helper.IsClient(args)) return;
      Executor.AddOperation(new RefreshObjects(args.Context, pars.Ids(), pars), pars.Start);
    }, () => ZNetScene.instance.GetPrefabNames());
  }
}
