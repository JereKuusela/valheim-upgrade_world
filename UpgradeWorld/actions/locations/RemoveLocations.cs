using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
namespace UpgradeWorld;
///<summary>Destroys given locations.</summary>
public class RemoveLocations : ExecutedOperation
{
  readonly HashSet<string> Ids;
  readonly FiltererParameters Args;
  public RemoveLocations(Terminal context, HashSet<string> ids, FiltererParameters args) : base(context, args.Pin)
  {
    Args = new(args);
    Ids = ids;
  }
  protected override IEnumerator OnExecute(Stopwatch sw)
  {
    var zs = ZoneSystem.instance;
    var proxies = ZDOMan.instance.m_objectsByID.Values.Where(IsLiveLocationProxy)
      .ToLookup(zdo => ZoneSystem.GetZone(zdo.GetPosition()));
    var zones = zs.m_locationInstances.Keys.Union(proxies.Select(group => group.Key))
      .Where(zone => Zones.MatchesExplored(zone, Args.Explored)).ToArray();
    if (Args.AltBiomes.Count > 0)
    {
      List<string> messages = [];
      zones = new AltBiomeFilterer(Args.AltBiomes).FilterZones(zones, ref messages);
    }
    var removed = 0;
    foreach (var zone in zones)
    {
      zs.m_locationInstances.TryGetValue(zone, out var instance);
      var location = instance.m_location;
      var matching = location != null && proxies.Contains(zone) ? proxies[zone].ToLookup(zdo => MatchesLocationProxy(zdo, instance)) : null;
      foreach (var proxy in matching?[false] ?? proxies[zone])
      {
        var definition = zs.GetLocation(GetProxyLocationHash(proxy));
        if (Remove(zone, proxy.GetPosition(), definition, [proxy])) removed++;
      }
      if (location == null || !Helper.IsCurrentLocation(zone, instance) ||
        !Remove(zone, instance.m_position, location, matching?[true] ?? [])) continue;
      if (Helper.IsCurrentLocation(zone, instance)) Helper.UnregisterLocation(zone, out _);
      removed++;
    }
    Print($"Removed {removed} locations.");
    yield break;
  }

  private bool Remove(Vector2s zone, Vector3 position, ZoneSystem.ZoneLocation? location, IEnumerable<ZDO> proxies)
  {
    var name = Helper.LocationName(location);
    if (Ids.Count > 0 && !Ids.Contains(name)) return false;
    if (!Args.FilterPosition(position, false) || PlayerBaseFilterer.HasBase(zone, Args.SafeZones) || !Args.Roll()) return false;
    var pending = PendingRemovals;
    var isProtected = PlayerBaseFilterer.Protection(Args.SafeZones);
    if (location != null)
    {
      Helper.ClearZDOsWithinDistance(zone, position, Args.ObjectReset ?? location.m_exteriorRadius, location.m_interiorRadius > 0f,
        removeProxy: null, pending: pending, isProtected: isProtected);
      if (Args.TerrainReset != 0f || !proxies.Any())
        ResetTerrain.Execute(position, Args.TerrainReset == 0f ? location.m_exteriorRadius : Args.TerrainReset, pending, isProtected);
      AddPin(position);
    }
    foreach (var proxy in proxies) Helper.RemoveZDO(proxy, removeLinkedLocationProxies: false, pending: pending, isProtected: isProtected);
    if (Settings.Verbose)
      Print($"Location {(name.Length > 0 ? name : "???")} removed at {zone}.");
    return true;
  }

  protected override string OnInit()
  {
    return Args.Print($"Remove locations{LocationOperation.IdString(Ids)} from");
  }
}
