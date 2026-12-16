using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using SoftReferenceableAssets;
using UnityEngine;
namespace UpgradeWorld;
///<summary>Moves given locations to the positions of a freshly generated world.</summary>
public class RestoreLocations : ExecutedOperation
{
  readonly HashSet<string> Ids;
  readonly FiltererParameters Args;
  internal readonly Dictionary<Vector2s, ZoneSystem.LocationInstance> LocationsToSpawn = [];
  int Added = 0;
  int Moved = 0;
  int Removed = 0;
  int Replaced = 0;
  int Skipped = 0;

  public RestoreLocations(Terminal context, HashSet<string> ids, FiltererParameters args, bool explored) : base(context, args.Pin)
  {
    Ids = ids;
    Args = new(args) { Explored = explored ? null : false };
  }

  protected override IEnumerator OnExecute(Stopwatch sw)
  {
    var zs = ZoneSystem.instance;
    var before = new Dictionary<Vector2s, ZoneSystem.LocationInstance>(zs.m_locationInstances);
    var temporary = new TemporaryRegistry(zs);
    var allowedZones = Zones.GetAllZones().ToHashSet();
    // Same order and filtering as the vanilla generation.
    IEnumerable<ZoneSystem.ZoneLocation> Definitions() => Helper.GetLocations()
      .Where(loc => loc.m_enable && loc.m_quantity != 0);
    var ordered = Definitions().OrderByDescending(loc => loc.m_prioritized).ToList();
    var targets = ordered.Where(Requested).ToHashSet();
    Print("Generating a temporary location registry. This may take a while...");
    var useLpa = LPA.IsAvailable();
    if (useLpa)
      yield return temporary.Run(LPA.RunCustomPlacement(ordered.ToDictionary(loc => loc, loc => loc.m_quantity), allowedZones));
    else
    {
      Rebuild([]);
      DistributeLocations.AllowedZones = [.. Zones.GetAllZones()];
      // Same order and filtering as the vanilla generation.
      var ordered = Helper.GetLocations()
        .Where(loc => loc.m_enable && loc.m_quantity != 0)
        .OrderByDescending(loc => loc.m_prioritized)
        .ToList();
      Print("Generating a temporary location registry. This may take a while...");
      if (LPA.IsAvailable())
        yield return LPA.RunCustomPlacement(ordered.ToDictionary(loc => loc, loc => loc.m_quantity), DistributeLocations.AllowedZones);
      else
      {
        foreach (var location in ordered)
          yield return DistributeLocations.GenerateLocationsTimeSliced(this, location, sw, DistributeLocations.AllowedZones);
      }
      if (Hud.instance)
        Hud.instance.m_loadingIndicator.SetShowProgress(false);
      var fresh = new Dictionary<Vector2s, ZoneSystem.LocationInstance>(zs.m_locationInstances);
      // Filters that depend on the registry must see the old one.
      zs.m_locationInstances = new(old);
      var merged = Merge(old, fresh);
      Rebuild(merged);
      done = true;
    }
    if (Hud.instance)
      Hud.instance.m_loadingIndicator.SetShowProgress(false);
    if (!targets.SetEquals(Definitions().Where(Requested)))
    {
      Print("Location definitions changed. Run locations_restore again.");
      yield break;
    }
    if (useLpa)
    {
      foreach (var entry in temporary.Locations.Where(entry => Requested(entry.Value.m_location) &&
        !targets.Contains(entry.Value.m_location)).ToArray())
      {
        var instance = entry.Value;
        if (LPA.FindOriginal(instance.m_location, targets) is not { } original)
        {
          Print($"Could not identify the original location definition for {instance.m_location.m_prefab.name}.");
          yield break;
        }
        instance.m_location = original;
        temporary.Locations[entry.Key] = instance;
      }
    }
    ApplyChanges(temporary.Locations, before);
  }

  private bool Requested(ZoneSystem.ZoneLocation? location) => Ids.Contains(Helper.LocationName(location));

  private void ApplyChanges(Dictionary<Vector2s, ZoneSystem.LocationInstance> fresh, Dictionary<Vector2s, ZoneSystem.LocationInstance> before)
  {
    var zs = ZoneSystem.instance;
    var live = zs.m_locationInstances;
    var zones = live.Where(kvp => Requested(kvp.Value.m_location)).Select(kvp => kvp.Key)
      .Concat(fresh.Where(kvp => Requested(kvp.Value.m_location)).Select(kvp => kvp.Key))
      .Distinct().ToArray();
    if (Args.AltBiomes.Count > 0)
    {
      List<string> messages = [];
      zones = new AltBiomeFilterer(Args.AltBiomes).FilterZones(zones, ref messages);
    }
    foreach (var zone in zones)
    {
      var generated = zs.m_generatedZones.Contains(zone);
      if (Args.Explored == false && generated) continue;
      var hasOld = zs.m_locationInstances.TryGetValue(zone, out var oldInstance);
      if (hasOld != before.TryGetValue(zone, out var previous) || hasOld && !oldInstance.Equals(previous)) continue;
      var hasFresh = fresh.TryGetValue(zone, out var freshInstance);
      var oldTarget = hasOld && Requested(oldInstance.m_location);
      var freshTarget = hasFresh && Requested(freshInstance.m_location);
      if (!oldTarget && !freshTarget) continue;
      if (hasOld && !Args.FilterPosition(oldInstance.m_position, false)) continue;
      if (freshTarget && (!zs.m_locations.Contains(freshInstance.m_location) ||
        !Helper.IsLocationAvailable(freshInstance.m_location) || !Args.FilterPosition(freshInstance.m_position, false))) continue;
      var unchanged = oldTarget && freshTarget && oldInstance.m_location == freshInstance.m_location &&
        Utils.DistanceXZ(oldInstance.m_position, freshInstance.m_position) < 1f;
      if (unchanged && (oldInstance.m_placed || !generated)) continue;
      if (hasOld && oldInstance.m_placed && Args.Explored == false)
      {
        if (freshTarget) Skipped++;
        continue;
      }
      if (PlayerBaseFilterer.HasBase(zone, Args.SafeZones)) continue;
      if (!Args.Roll()) continue;
      if (unchanged)
      {
        LocationsToSpawn[zone] = oldInstance;
        continue;
      }
      if (hasOld && oldInstance.m_placed && oldInstance.m_location != null && !RemoveObjects(zone, oldInstance)) continue;
      if (freshTarget)
      {
        freshInstance.m_placed = false;
        Helper.SetLocation(zone, freshInstance.m_location, freshInstance.m_position, false);
        if (generated) LocationsToSpawn[zone] = freshInstance;
        AddPin(freshInstance.m_position);
        if (!hasOld) Added++;
        else if (oldTarget) Moved++;
        else Replaced++;
        if (Settings.Verbose)
          Print($"Location {freshInstance.m_location.m_prefab.name} restored at {zone}.");
      }
      else
      {
        Helper.UnregisterLocation(zone, out _);
        AddPin(oldInstance.m_position);
        Removed++;
        if (Settings.Verbose)
          Print($"Location {Helper.LocationName(oldInstance.m_location)} removed at {zone}.");
      }
    }
  }

  private bool RemoveObjects(Vector2s zone, ZoneSystem.LocationInstance instance)
  {
    var location = instance.m_location;
    var isProtected = PlayerBaseFilterer.Protection(Args.SafeZones);
    ClearLocation(zone, instance, Args.ObjectReset ?? location.m_exteriorRadius, isProtected);
    if (!Helper.IsCurrentLocation(zone, instance)) return false;
    ResetTerrain.Execute(instance.m_position, Args.TerrainReset == 0f ? location.m_exteriorRadius : Args.TerrainReset, PendingRemovals, isProtected);
    return Helper.IsCurrentLocation(zone, instance);
  }

  protected override void OnEnd()
  {
    Print($"Restored locations{LocationOperation.IdString(Ids)}: {Added} added, {Moved} moved, {Replaced} replaced other locations, {Removed} removed.");
    if (Skipped > 0)
      Print($"{Skipped} locations were skipped because the zone has an existing location. Use explored=true to replace them.");
  }

  protected override string OnInit()
  {
    return Args.Print($"Restore locations{LocationOperation.IdString(Ids)} to their original places in");
  }

  private sealed class TemporaryRegistry(ZoneSystem zs)
  {
    public Dictionary<Vector2s, ZoneSystem.LocationInstance> Locations = [];
    private Dictionary<AssetID, List<ZoneSystem.LocationInstance>> ids = [];
    private Dictionary<string, List<ZoneSystem.LocationInstance>> groups = [];
    private Dictionary<string, List<ZoneSystem.LocationInstance>> maxGroups = [];

    public IEnumerator Run(IEnumerator generation)
    {
      try
      {
        while (true)
        {
          object? current;
          Swap();
          try
          {
            if (!generation.MoveNext()) yield break;
            current = generation.Current;
          }
          finally { Swap(); }
          yield return current is IEnumerator child ? Run(child) : current;
        }
      }
      finally
      {
        Swap();
        try { (generation as IDisposable)?.Dispose(); }
        finally { Swap(); }
      }
    }

    private void Swap()
    {
      (zs.m_locationInstances, Locations) = (Locations, zs.m_locationInstances);
      (zs.m_locationIDCache, ids) = (ids, zs.m_locationIDCache);
      (zs.m_locationGroupCache, groups) = (groups, zs.m_locationGroupCache);
      (zs.m_locationMaxGroupCache, maxGroups) = (maxGroups, zs.m_locationMaxGroupCache);
    }
  }
}
