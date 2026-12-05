using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UpgradeWorld;
///<summary>Filters zones based on whether they include a player base item.</summary>
public class PlayerBaseFilterer(int size) : IZoneFilterer
{
  public static HashSet<Vector2s> ExcludedZones = [];
  public static DateTime LastUpdate = DateTime.MinValue;
  public static int LastSize = 0;
  public int Size = size;

  public void CalculateExcluded()
  {
    if (Size != LastSize || DateTime.Now - LastUpdate > TimeSpan.FromSeconds(10))
      Refresh(Size);
  }
  internal static void Refresh(int size)
  {
    ExcludedZones = CalculateExcluded(size);
    LastUpdate = DateTime.Now;
    LastSize = size;
  }
  private static HashSet<Vector2s> CalculateExcluded(int size)
  {
    HashSet<Vector2s> excludedZones = [];
    if (size == 0) return excludedZones;
    var adjacent = size - 1;
    var ids = Settings.SafeZoneItems;
    var allIds = Settings.SafeZoneObjects;
    var zdos = ZDOMan.instance.m_objectsByID.Values.Where(zdo => IsBaseObject(zdo, ids, allIds));
    foreach (var zdo in zdos)
    {
      var zone = ZoneSystem.GetZone(zdo.GetPosition());
      for (var i = -adjacent; i <= adjacent; i++)
      {
        for (var j = -adjacent; j <= adjacent; j++)
        {
          excludedZones.Add(new(zone.x + i, zone.y + j));
        }
      }
    }
    return excludedZones;
  }
  internal static bool HasBase(Vector2s zone, int size)
  {
    if (size <= 0) return false;
    var ids = Settings.SafeZoneItems;
    var allIds = Settings.SafeZoneObjects;
    for (var i = 1 - size; i < size; i++)
      for (var j = 1 - size; j < size; j++)
        if (Helper.GetZDOs(new(zone.x + i, zone.y + j))?.Any(zdo => IsBaseObject(zdo, ids, allIds)) == true)
          return true;
    return false;
  }
  internal static Func<Vector2s, bool>? Protection(int size) => size > 0 ? zone => HasBase(zone, size) : null;

  private static bool IsBaseObject(ZDO zdo, HashSet<int> ids, HashSet<int> allIds) =>
    allIds.Contains(zdo.m_prefab) || (ids.Contains(zdo.m_prefab) && zdo.GetLong(ZDOVars.s_creator) != 0L);

  public static void Update(int size) => new PlayerBaseFilterer(size).CalculateExcluded();
  public static bool IsExcluded(Vector3 position) => ExcludedZones.Contains(ZoneSystem.GetZone(position));
  public Vector2s[] FilterZones(Vector2s[] zones, ref List<string> messages)
  {
    CalculateExcluded();
    var amount = zones.Length;
    zones = [.. zones.Where(zone => !ExcludedZones.Contains(zone))];
    var skipped = amount - zones.Length;
    if (skipped > 0) messages.Add(skipped + " skipped by having a player base");
    return zones;
  }
}

