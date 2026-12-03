using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
namespace UpgradeWorld;

// First step of the upgrader: Get an array of zones determined by the upgrade command.
public static class Zones
{
  public static Heightmap GetHeightmap(GameObject root)
  {
    return root.GetComponentInChildren<Heightmap>();
  }

  public static bool MatchesExplored(Vector2s zone, bool? explored) => !explored.HasValue || ZoneSystem.instance.m_generatedZones.Contains(zone) == explored.Value;
  private static Vector2s[] Sort(IEnumerable<Vector2s> zones) => [.. zones.OrderBy(zone => zone.Magnitude())];
  public static Vector2s[] GetZones(FiltererParameters args)
  {
    var zs = ZoneSystem.instance;
    if (args.Zone.HasValue && args.MaxDistance == 0f && args.MinDistance == 0f)
    {
      if (args.TargetZones == TargetZones.Generated && !zs.m_generatedZones.Contains(args.Zone.Value))
        return [];
      if (args.TargetZones == TargetZones.Ungenerated && zs.m_generatedZones.Contains(args.Zone.Value))
        return [];
      return [args.Zone.Value];
    }
    return GetZones(args.TargetZones);
  }
  private static Vector2s[] GetZones(TargetZones zones)
  {
    if (zones == TargetZones.All) return GetAllZones();
    var zs = ZoneSystem.instance;
    if (zones == TargetZones.Generated) return Sort(zs.m_generatedZones);
    return [.. GetAllZones().Where(zone => !zs.m_generatedZones.Contains(zone))];
  }
  private static Vector2s[]? AllZones;
  public static Vector2s[] GetAllZones() => AllZones ??= GetWorldZones();
  public static void ResetAllZones() => AllZones = null;
  // Returns an array of all zones.
  private static Vector2s[] GetWorldZones()
  {
    var zs = ZoneSystem.instance;
    var zones = zs.m_generatedZones.ToHashSet();
    var limit = (int)Math.Ceiling(Settings.WorldRadius / zs.m_zoneSize);
    for (var i = -limit; i <= limit; i++)
    {
      for (var j = -limit; j <= limit; j++)
      {
        if (i * i + j * j > limit * limit) continue;
        zones.Add(new(i, j));
      }
    }
    return Sort(zones);
  }

  public static int Distance(Vector2s a, Vector2s b) => Math.Max(Math.Abs(a.x - b.x), Math.Abs(a.y - b.y));
  public static bool IsWithin(Vector2s a, Vector2s b, int min, int max)
  {
    var distance = Distance(a, b);
    if (max == 0 && min > 0) max = int.MaxValue;
    return distance >= min && distance <= max;
  }
  private static readonly ConditionalWeakTable<ZoneSystem, Dictionary<Vector2s, GameObject>> LoadedZones = new();

  public static void PokeZone(Vector2s zone)
  {
    var zones = ZoneSystem.instance;
    if (zones.PokeLocalZone(zone))
      LoadedZones.GetOrCreateValue(zones)[zone] = zones.m_zones[zone].m_root;
  }
  public static void ReleaseZone(Vector2s zone)
  {
    var zones = ZoneSystem.instance;
    if (!LoadedZones.TryGetValue(zones, out var loaded) || !loaded.TryGetValue(zone, out var root)) return;
    loaded.Remove(zone);
    if (!root || !zones.m_zones.TryGetValue(zone, out var current) || current.m_root != root) return;
    var scene = ZNetScene.instance;
    if (!scene.OutsideActiveArea(ZoneSystem.GetZonePos(zone)) || scene.HaveInstanceInSector(zone)) return;
    UnityEngine.Object.Destroy(root);
    zones.m_zones.Remove(zone);
  }

  internal static void ReleaseTemporaryZones()
  {
    var zones = ZoneSystem.instance;
    if (!zones || !ZNetScene.instance || !LoadedZones.TryGetValue(zones, out var loaded)) return;
    foreach (var zone in loaded.Keys.ToArray()) ReleaseZone(zone);
  }
}

