using System;
using System.Collections.Generic;
using System.Linq;

namespace UpgradeWorld;

public class LocationRegisterCommand
{
  public LocationRegisterCommand()
  {
    Dictionary<string, Func<int, List<string>?>> named = new()
    {
      { "pos", subIndex => CommandWrapper.XZY("pos", "Coordinates for the position. If not given, player's position is used", subIndex) }
    };
    CommandWrapper.Register("location_register", (index, subIndex) =>
      {
        if (index == 0) return LocationOperation.AllIds();
        if (index == 1) return CommandWrapper.XZY("pos", "Coordinates for the position. If not given, player's position is used", subIndex);
        return null;
      }, named);
    Helper.Command("location_register", "[id] [x,z,y=player position] - Registers a location without placing it.", (args) =>
    {
      if (args.Length == 0)
      {
        Helper.Print(args.Context, "Error: Missing the location id.");
        return;
      }

      if (Helper.IsClient(args)) return;
      var id = args[1];
      if (!Helper.TryGetPosition(args, 2, out var pos)) return;
      new RegisterLocation(args.Context, id, pos);
    }, LocationOperation.AllIds);
  }
}
