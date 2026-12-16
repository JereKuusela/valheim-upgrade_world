using System.Collections.Generic;
using System.Linq;
namespace UpgradeWorld;
///<summary>Filters zones based on whether they are close enough to a given zone.</summary>
public class ZoneDistanceFilterer : IZoneFilterer
{
  private Vector2s Center;
  private readonly int MinDistance;
  private readonly int MaxDistance;
  public ZoneDistanceFilterer(Vector2s center, int minDistance, int maxDistance)
  {
    Center = center;
    MinDistance = minDistance;
    MaxDistance = maxDistance;
  }
  public Vector2s[] FilterZones(Vector2s[] zones, ref List<string> messages)
  {
    var amount = zones.Length;
    zones = [.. zones.Where(zone => Zones.IsWithin(Center, zone, MinDistance, MaxDistance))];
    var skipped = amount - zones.Length;
    if (skipped > 0) messages.Add(skipped + " skipped by being at wrong distance");
    return zones;
  }
}

