using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UpgradeWorld;

/// <summary>A zone with its location entry and the location proxy objects found in it.</summary>
internal readonly record struct LocationSite(Vector2s Zone, ZoneSystem.LocationInstance? Instance, ZDO[] Matching, ZDO[] Unmatched);

/// <summary>Helpers for the location proxy objects (named plural to not clash with the game's LocationProxy).</summary>
internal static class LocationProxies
{
  internal static readonly int ReferenceHash = "locationreference".GetStableHashCode();

  internal static bool IsLive(ZDO zdo) => zdo.m_prefab == Helper.LocationProxyHash && !Helper.IsDestroyed(zdo.m_uid);

  internal static IEnumerable<ZDO> All() => ZDOMan.instance.m_objectsByID.Values.Where(IsLive);

  internal static IEnumerable<ZDO> In(Vector2s zone) => Helper.GetZDOs(zone)?.Where(IsLive) ?? [];

  internal static (int Native, int Reference) GetIds(ZDO proxy)
  {
    var hash = proxy.GetInt(ZDOVars.s_location);
    var reference = proxy.GetInt(ReferenceHash);
    return (hash, reference == 0 ? hash : reference);
  }

  internal static int GetHash(ZDO proxy, bool fallbackToNative = false)
  {
    var (hash, reference) = GetIds(proxy);
    if (hash == 0 || hash == reference) return reference;
    var zs = ZoneSystem.instance;
    var clone = zs.GetLocation(reference);
    if (clone == null)
    {
      var pos = proxy.GetPosition();
      if (zs.m_locationInstances.TryGetValue(ZoneSystem.GetZone(pos), out var saved) &&
          Helper.LocationName(saved.m_location) is { Length: > 0 } name && name.GetStableHashCode() == reference &&
          SamePositionXZ(pos, saved.m_position))
        clone = saved.m_location;
    }
    if (clone == null) return fallbackToNative ? hash : reference;
    var prefab = zs.GetLocation(hash);
    return prefab == null || clone.m_prefab.m_assetID.Equals(prefab.m_prefab.m_assetID) ? reference : hash;
  }

  internal static ZoneSystem.ZoneLocation? GetLocation(ZDO proxy, bool fallbackToNative = false) =>
    Helper.GetLocation(GetHash(proxy, fallbackToNative));

  private static bool SamePositionXZ(Vector3 a, Vector3 b) => a.x == b.x && a.z == b.z;

  internal static bool Matches(ZDO proxy, ZoneSystem.LocationInstance instance, bool fallbackToNative = false) =>
    SamePositionXZ(proxy.GetPosition(), instance.m_position) && Helper.LocationName(instance.m_location) is { Length: > 0 } name &&
    GetHash(proxy, fallbackToNative) == name.GetStableHashCode();

  /// <summary>Makes the proxy point to the location.</summary>
  internal static void Set(ZDO proxy, ZoneSystem.ZoneLocation location)
  {
    var hash = location.Hash;
    var nativeHash = location.m_prefab.IsValid ? location.m_prefab.name.Split(':')[0].GetStableHashCode() : 0;
    proxy.Set(ZDOVars.s_location, nativeHash);
    proxy.Set(ReferenceHash, nativeHash == hash ? 0 : hash);
    proxy.DataRevision += 100;
  }

  /// <summary>Groups proxies by zone and pairs them with the registered location of the zone.</summary>
  internal static List<LocationSite> Sites(IEnumerable<ZDO> proxies, bool includeEntries, bool fallbackToNative = false)
  {
    var zs = ZoneSystem.instance;
    var byZone = proxies.ToLookup(zdo => ZoneSystem.GetZone(zdo.GetPosition()));
    IEnumerable<Vector2s> zones = byZone.Select(group => group.Key);
    if (includeEntries) zones = zones.Union(zs.m_locationInstances.Keys);
    List<LocationSite> sites = [];
    foreach (var zone in zones)
    {
      ZDO[] inZone = [.. byZone[zone]];
      if (!zs.m_locationInstances.TryGetValue(zone, out var instance))
      {
        sites.Add(new(zone, null, [], inZone));
        continue;
      }
      var matching = inZone.Where(proxy => Matches(proxy, instance, fallbackToNative)).ToArray();
      sites.Add(new(zone, instance, matching, [.. inZone.Except(matching)]));
    }
    return sites;
  }
}
