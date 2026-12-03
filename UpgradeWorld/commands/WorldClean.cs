using System.Linq;

namespace UpgradeWorld;

public class WorldCleanCommand
{
  public WorldCleanCommand()
  {
    FiltererParameters.Register("world_clean", FiltererParameters.GetAutoComplete(FiltererParameters.CleanNames));
    Helper.Command("world_clean", "[...args] - Removes missing locations and objects.", (args) =>
    {
      if (Helper.IsClient(args)) return;
      FiltererParameters pars = new(args);
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new QueuedOperation(args.Context, pars.Pin, "World clean.", () =>
      {
        var zdos = new CleanLocations(args.Context, pars, false).SelectedObjects;
        new CleanObjects(args.Context, zdos, pars.Pin, false);
        var pendingRemoval = ZDOMan.instance.m_destroySendList.ToHashSet();
        if (pendingRemoval.Count > 0) zdos = [.. zdos.Where(zdo => !pendingRemoval.Contains(zdo.m_uid))];
        new CleanChests(args.Context, zdos, pars.Pin, false);
        new CleanStands(args.Context, zdos, pars.Pin, false);
        new CleanDungeons(args.Context, zdos, pars.Pin, false);
        new CleanSpawns(args.Context, zdos, pars.Pin, false);
        new CleanHealth(args.Context, zdos, pars.Pin, false);
        new CleanDuplicates(args.Context, pars, zdos);
        args.Context.AddString("World cleaned.");
      }), pars.Start);
    });
  }
}
