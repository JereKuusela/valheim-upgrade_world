namespace UpgradeWorld;

public class VegetationAddCommand
{
  public VegetationAddCommand()
  {
    VegetationOperation.Register("vegetation_add", "terrain");
    Helper.Command("vegetation_add", "[id1,id2,...] [...args] - Adds vegetation to generated areas.", (args) =>
    {
      VegetationIdParameters pars = new(args);
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new AddVegetation(args.Context, pars.Ids, pars), pars.Start);
    }, VegetationOperation.AllIds);
  }
}
