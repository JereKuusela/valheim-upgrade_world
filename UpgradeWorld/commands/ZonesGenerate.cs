using System;
using System.Linq;
using Service;

namespace UpgradeWorld;

public class ZonesGenerateCommand
{
  public ZonesGenerateCommand()
  {
    var named = FiltererParameters.GetAutoComplete("altbiomes", "locations", "chance", "start", "noEdges");
    named["empty"] = index => CommandWrapper.Flag("empty", "Generates empty zones instantly");
    FiltererParameters.Register("zones_generate", named);
    Helper.Command("zones_generate", "[...args] [empty] - Pre-generates areas without having to visit them.", (args) =>
    {
      FiltererParameters pars = new(args)
      {
        TargetZones = TargetZones.Ungenerated,
        SafeZones = 0
      };
      var empty = Parse.Flag(pars.Unhandled, "empty");
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      Executor.AddOperation(new Generate(args.Context, pars, empty), pars.Start);
    }, () => [.. Enum.GetNames(typeof(Heightmap.Biome))]);
  }
}
