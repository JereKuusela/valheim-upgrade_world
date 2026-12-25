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
    ProtectedZones = PlayerBaseFilterer.Find(Args.SafeZones);
    var sites = LocationProxies.Sites(LocationProxies.All(), true).ToDictionary(site => site.Zone);
    var zones = Args.FilterAltBiomes([.. sites.Keys.Where(zone => Zones.MatchesExplored(zone, Args.Explored))]);
    var removed = 0;
    foreach (var zone in zones)
    {
      var site = sites[zone];
      foreach (var proxy in site.Unmatched)
      {
        if (Remove(zone, proxy.GetPosition(), LocationProxies.GetLocation(proxy), [proxy], resetTerrain: Args.TerrainReset != 0f)) removed++;
      }
      if (site.Instance is not { } instance || instance.m_location is not { } location ||
        !Helper.IsCurrentLocation(zone, instance) || !Remove(zone, instance.m_position, location, site.Matching)) continue;
      if (Helper.IsCurrentLocation(zone, instance)) Helper.UnregisterLocation(zone, out _);
      removed++;
    }
    Print($"Removed {removed} locations.");
    yield break;
  }

  private bool Remove(Vector2s zone, Vector3 position, ZoneSystem.ZoneLocation? location, IEnumerable<ZDO> proxies, bool resetTerrain = true)
  {
    var name = Helper.LocationName(location);
    if (Ids.Count > 0 && !Ids.Contains(name)) return false;
    if (!Args.FilterPosition(position) || ProtectedZones.Contains(zone) || !Args.Roll()) return false;
    if (location != null)
    {
      Helper.ClearZDOsWithinDistance(zone, position, Args.ObjectRadius(location), location.m_interiorRadius > 0f,
        removeProxy: null, protectedZones: ProtectedZones);
      if (resetTerrain)
        ResetTerrain.Execute(position, Args.TerrainRadius(location), ProtectedZones);
      AddPin(position);
    }
    Helper.RemoveZDOs(proxies, ProtectedZones);
    PrintLocation("removed", location, zone);
    return true;
  }

  protected override string OnInit()
  {
    return Args.Print($"Remove locations{LocationOperation.IdString(Ids)} from");
  }
}
