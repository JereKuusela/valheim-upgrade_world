using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
namespace UpgradeWorld;
/// <summary>Swaps locations with another one.</summary>
public class SwapLocations : EntityOperation
{
  public SwapLocations(Terminal context, IEnumerable<string> ids, DataParameters args) : base(context, args.Pin)
  {
    Swap(ids, args);
  }
  private void Swap(IEnumerable<string> ids, DataParameters args)
  {
    var targetId = ids.FirstOrDefault() ?? "";
    var location = Helper.GetLocation(targetId);
    if (location == null)
    {
      Print($"Location {targetId} is missing");
      return;
    }
    var prefabs = ids.Skip(1).Select(id => id.GetStableHashCode()).ToHashSet();
    var zs = ZoneSystem.instance;
    var proxies = ZDOMan.instance.m_objectsByID.Values
      .Where(zdo => IsLiveLocationProxy(zdo) && prefabs.Contains(GetProxyLocationHash(zdo)))
      .ToLookup(ReservationZone);
    var filtered = args.FilterData(proxies.SelectMany(group => group), out var includeMissing).ToHashSet();
    var selected = args.LimitResults(Targets().Where(target => args.FilterPosition(target.Position, false) && args.Roll()),
      target => target.Position).ToArray();
    var zdos = selected.SelectMany(target => target.Proxies).ToArray();
    var hash = location.Hash;
    var nativeHash = location.m_prefab.IsValid
      ? location.m_prefab.name.Split(':')[0].GetStableHashCode() : 0;
    foreach (var zdo in zdos)
    {
      zdo.Set(LocationHash, nativeHash);
      zdo.Set(LocationReferenceHash, nativeHash == hash ? 0 : hash);
      zdo.DataRevision += 100;
      AddPin(zdo.GetPosition());
    }
    var swappedEntries = 0;
    foreach (var target in selected)
    {
      if (target.Zone is not { } zone) continue;
      Helper.SetLocation(zone, location, target.Position, target.Placed);
      swappedEntries++;
    }
    foreach (var zdo in zdos) Refresh(zdo);
    Print($"Swapped {zdos.Length} location objects and {swappedEntries} location entries.", false);
    PrintPins();

    Vector2s? ReservationZone(ZDO proxy)
    {
      var zone = ZoneSystem.GetZone(proxy.GetPosition());
      return zs.m_locationInstances.TryGetValue(zone, out var instance) && MatchesLocationProxy(proxy, instance) ? zone : null;
    }

    IEnumerable<(Vector3 Position, Vector2s? Zone, bool Placed, IEnumerable<ZDO> Proxies)> Targets()
    {
      foreach (var proxy in proxies[null])
        if (filtered.Contains(proxy)) yield return (proxy.GetPosition(), null, false, [proxy]);
      foreach (var entry in zs.m_locationInstances)
      {
        var instance = entry.Value;
        if (Helper.LocationName(instance.m_location) is not { Length: > 0 } name || !prefabs.Contains(name.GetStableHashCode())) continue;
        var matching = proxies[entry.Key];
        if (matching.Any() ? matching.All(filtered.Contains) : includeMissing)
          yield return (instance.m_position, entry.Key, instance.m_placed, matching);
      }
    }
  }

  private static void Refresh(ZDO zdo)
  {
    var scene = ZNetScene.instance;
    if (!scene || !scene.m_instances.TryGetValue(zdo, out var view) || !view) return;
    var state = (ZNetView.m_useInitZDO, ZNetView.m_initZDO, UnityEngine.Random.state);
    GameObject replacement;
    try { replacement = scene.CreateObject(zdo); }
    finally { (ZNetView.m_useInitZDO, ZNetView.m_initZDO, UnityEngine.Random.state) = state; }
    if (scene.m_instances.TryGetValue(zdo, out var current) && current && current != view)
      UnityEngine.Object.Destroy(view.gameObject);
    else if (replacement)
      UnityEngine.Object.Destroy(replacement);
  }

  [HarmonyPatch(typeof(ZDO), nameof(ZDO.Deserialize))]
  private static class RefreshOnSync
  {
    private static void Prefix(ZDO __instance, out (int Native, int Reference)? __state)
    {
      __state = null;
      if (__instance.m_prefab != Helper.LocationProxyHash || !ZNet.instance || ZNet.instance.IsServer()) return;
      var scene = ZNetScene.instance;
      if (scene && scene.m_instances.ContainsKey(__instance)) __state = GetProxyLocationIds(__instance);
    }

    private static void Postfix(ZDO __instance, (int Native, int Reference)? __state)
    {
      if (!__state.HasValue || __instance.m_prefab != Helper.LocationProxyHash ||
        __state.Value == GetProxyLocationIds(__instance)) return;
      try { Refresh(__instance); }
      catch (Exception e) { UpgradeWorld.Log.LogWarning(e); }
    }
  }
}
