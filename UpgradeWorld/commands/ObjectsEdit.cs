namespace UpgradeWorld;

public class ObjectsEditCommand
{
  public ObjectsEditCommand()
  {
    FiltererParameters.Register("objects_edit", DataParameters.GetAutoComplete([.. DataParameters.ObjectNames, "start", "pin", "data"]), CommandWrapper.ObjectIds);
    Helper.Command("objects_edit", "[id1,id2,...] [...args] - Edits objects.", (args) =>
    {
      DataParameters pars = new(args, true);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new EditObjects(args.Context, pars.Ids(), pars), pars.Start);
    }, () => ZNetScene.instance.GetPrefabNames());
  }
}
