using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UpgradeWorld;
/// <summary>Removes missing location objects.</summary>
public class CleanLocations : EntityOperation
{
  internal ZDO[] SelectedObjects { get; }
  public CleanLocations(Terminal context, FiltererParameters args, bool locationsOnly) : base(context, args.Pin)
  {
    SelectedObjects = Clean(args, locationsOnly);
  }

  private ZDO[] Clean(FiltererParameters args, bool locationsOnly)
  {
    var zs = ZoneSystem.instance;
    var pending = PendingRemovals;
    var all = ZDOMan.instance.m_objectsByID.Values.Where(zdo => !pending.Contains(zdo.m_uid));
    var objects = args.FilterZdos(locationsOnly ? all.Where(IsMissingProxy) : all, false).ToArray();
    var proxies = (locationsOnly ? objects : objects.Where(IsMissingProxy)).ToHashSet();
    var proxyZones = proxies.Select(zdo => ZoneSystem.GetZone(zdo.GetPosition())).ToHashSet();
    var reservations = new List<(Vector2s Zone, Vector3 Position, ZDO[] Proxies)>();
    foreach (var entry in zs.m_locationInstances)
    {
      var instance = entry.Value;
      var missing = !Helper.IsLocationAvailable(instance.m_location);
      if ((!missing && !proxyZones.Contains(entry.Key)) || !args.FilterPosition(instance.m_position, false)) continue;
      var matching = Helper.GetZDOs(entry.Key)?.Where(zdo => IsLiveLocationProxy(zdo) &&
        MatchesLocationProxy(zdo, instance, fallbackToNative: true)).ToArray() ?? [];
      if (missing || matching.Length > 0) reservations.Add((entry.Key, instance.m_position, matching));
    }

    var missingEntries = reservations.Where(entry => entry.Proxies.Length == 0 && args.Roll()).ToArray();
    var zones = missingEntries.Select(entry => entry.Zone);
    if (args.Limit > 0)
    {
      var candidates = objects.Select(zdo => (Position: zdo.GetPosition(), Object: (ZDO?)zdo, Zone: default(Vector2s)))
        .Concat(missingEntries.Select(entry => (entry.Position, Object: (ZDO?)null, entry.Zone)));
      var selected = args.LimitResults(candidates, target => target.Position).ToArray();
      objects = selected.Select(target => target.Object).OfType<ZDO>().ToArray();
      proxies.IntersectWith(objects);
      zones = selected.Where(target => target.Object == null).Select(target => target.Zone);
    }
    var toRemove = zones.Concat(reservations.Where(entry => entry.Proxies.Length > 0 && entry.Proxies.All(proxies.Contains))
      .Select(entry => entry.Zone)).ToArray();
    foreach (var zone in toRemove)
      Helper.UnregisterLocation(zone, out _);
    if (locationsOnly || toRemove.Length > 0)
      Print($"Removed {toRemove.Length} missing location entries.");

    var removed = Helper.RemoveZDOs(proxies, pending).Count();
    if (locationsOnly || removed > 0)
      Print($"Removed {removed} missing location object{S(removed)}.");
    return objects;

    bool IsMissingProxy(ZDO zdo) => zdo.m_prefab == LocationProxyHash &&
      !Helper.IsLocationAvailable(zs.GetLocation(GetProxyLocationHash(zdo, fallbackToNative: true)));
  }
}
