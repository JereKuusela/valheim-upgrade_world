namespace UpgradeWorld;

public class ObjectsRemoveCommand
{
  public ObjectsRemoveCommand()
  {
    FiltererParameters.Register("objects_remove", DataParameters.GetAutoComplete([.. DataParameters.ObjectNames, "start", "pin"]), CommandWrapper.ObjectIds);
    Helper.Command("objects_remove", "[id1,id2,...] [...args] - Removes objects.", (args) =>
    {
      DataParameters pars = new(args, true);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new RemoveObjects(args.Context, pars.Ids(), pars), pars.Start);

    }, () => ZNetScene.instance.GetPrefabNames());
  }
}
