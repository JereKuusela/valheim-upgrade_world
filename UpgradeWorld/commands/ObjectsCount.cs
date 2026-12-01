namespace UpgradeWorld;
public class ObjectsCountCommand
{
  public ObjectsCountCommand()
  {
    FiltererParameters.Register("objects_count", CountParameters.GetAutoComplete([.. DataParameters.ObjectNames, "count"]), CommandWrapper.ObjectIds);
    Helper.Command("objects_count", "[id1,id2,...] [...args] - Counts objects.", (args) =>
    {
      CountParameters pars = new(args);
      if (!pars.Valid(args.Context)) return;
      if (Helper.IsClient(args)) return;
      new CountObjects(args.Context, pars.Ids(), pars, pars.Count);
    }, () => ZNetScene.instance.GetPrefabNames());
  }
}
