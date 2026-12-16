using System;
using System.Collections.Generic;
using System.Linq;
namespace UpgradeWorld;
///<summary>Filters zones based on whether they include a player base item.</summary>
public class PlayerBaseFilterer(int size) : IZoneFilterer
{
  // Note: Cache means that protection changes during operations are not immediately reflected.
  private static HashSet<Vector2s>? cached;
  private static int cachedSize = 0;
  private static DateTime cachedAt;

  /// <summary>Zones near player bases. Empty when disabled. Reused for a few seconds, so it must not be modified.</summary>
  internal static HashSet<Vector2s> Find(int size)
  {
    if (size <= 0) return [];
    if (cached == null || size != cachedSize)
    {
      cached = Calculate(size);
      cachedSize = size;
      cachedAt = DateTime.Now;
    }
    return cached;
  }
  /// <summary>Frees the cache once it is old. Called every frame.</summary>
  internal static void Expire()
  {
    if (cached != null && DateTime.Now - cachedAt > TimeSpan.FromSeconds(10)) cached = null;
  }
  private static HashSet<Vector2s> Calculate(int size)
  {
    HashSet<Vector2s> zones = [];
    var adjacent = size - 1;
    var ids = Settings.SafeZoneItems;
    var allIds = Settings.SafeZoneObjects;
    var zdos = ZDOMan.instance.m_objectsByID.Values.Where(zdo => IsBaseObject(zdo, ids, allIds));
    foreach (var zdo in zdos)
    {
      var zone = ZoneSystem.GetZone(zdo.GetPosition());
      for (var i = -adjacent; i <= adjacent; i++)
        for (var j = -adjacent; j <= adjacent; j++)
          zones.Add(new(zone.x + i, zone.y + j));
    }
    return zones;
  }

  private static bool IsBaseObject(ZDO zdo, HashSet<int> ids, HashSet<int> allIds) =>
    allIds.Contains(zdo.m_prefab) || (ids.Contains(zdo.m_prefab) && zdo.GetLong(ZDOVars.s_creator) != 0L);

  public Vector2s[] FilterZones(Vector2s[] zones, ref List<string> messages)
  {
    var excluded = Find(size);
    var amount = zones.Length;
    zones = [.. zones.Where(zone => !excluded.Contains(zone))];
    var skipped = amount - zones.Length;
    if (skipped > 0) messages.Add(skipped + " skipped by having a player base");
    return zones;
  }
}

