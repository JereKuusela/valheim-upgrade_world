using Service;

namespace UpgradeWorld;

public class LocationUnregisterCommand
{
  public LocationUnregisterCommand()
  {
    CommandWrapper.Register("location_unregister", (index, subIndex) =>
    {
      if (index == 0 && subIndex == 0) return CommandWrapper.Info("<color=yellow>X</color>,Z,Y | Coordinates for the position. If not given, player's position is used.");
      if (index == 0 && subIndex == 1) return CommandWrapper.Info("X,<color=yellow>Z</color>,Y | Coordinates for the position. If not given, player's position is used.");
      if (index == 0 && subIndex == 2) return CommandWrapper.Info("X,Z,<color=yellow>Y</color> | Coordinates for the position. If not given, player's position is used.");
      return null;
    });
    Helper.Command("location_unregister", "[x,z,y=player position] - Removes location registration.", (args) =>
    {
      if (Helper.IsClient(args)) return;
      var pos = Helper.GetPlayerPosition();
      if (args.Length > 1) pos = Parse.VectorXZY(Parse.SplitWithEmpty(args[1]));
      new UnregisterLocation(args.Context, pos);
    });
  }
}
