using UnityEngine;

namespace UpgradeWorld;
public class UnregisterLocation : BaseOperation
{
  public UnregisterLocation(Terminal context, Vector3 position) : base(context)
  {
    var zone = ZoneSystem.GetZone(position);
    if (Helper.UnregisterLocation(zone, out var instance))
    {
      Print($"Location {Helper.LocationDisplayName(instance.m_location)} removed from {Helper.PrintVectorXZY(instance.m_position)}.");
    }
    else
      Print($"No location registered in zone {zone}.");
  }
}
