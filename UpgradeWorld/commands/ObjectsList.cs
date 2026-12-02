namespace UpgradeWorld;
public class ObjectsListCommand
{
  public ObjectsListCommand()
  {
    FiltererParameters.Register("objects_list", DataParameters.GetAutoComplete([.. DataParameters.ObjectNames, "pin", "print"]), CommandWrapper.ObjectIds);
    Helper.Command("objects_list", "[id1,id2,...] [...args] - Lists objects showing their position and biome.", (args) =>
    {
      DataParameters pars = new(args, false);
      if (!pars.Valid(args.Context)) return;
      if (Helper.IsClient(args)) return;
      new ListObjectPositions(args.Context, pars.Ids(), pars);
    }, () => ZNetScene.instance.GetPrefabNames());
  }
}
