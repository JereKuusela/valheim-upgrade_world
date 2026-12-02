namespace UpgradeWorld;

public class ObjectsSwapCommand
{
  public ObjectsSwapCommand()
  {
    FiltererParameters.Register("objects_swap", DataParameters.GetAutoComplete([.. DataParameters.ObjectNames, "start", "pin"]), CommandWrapper.ObjectIds);
    Helper.Command("objects_swap", "[new id,id1,id2,...] [...args] - Swaps objects to a different one.", (args) =>
    {
      DataParameters pars = new(args, true);
      if (!pars.Valid(args.Context)) return;
      if (Helper.IsClient(args)) return;
      Executor.AddOperation(new SwapObjects(args.Context, pars.Ids(), pars), pars.Start);
    }, () => ZNetScene.instance.GetPrefabNames());
  }
}
