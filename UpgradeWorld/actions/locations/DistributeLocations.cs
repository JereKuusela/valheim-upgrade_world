using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace UpgradeWorld;
// Distributes given location ids to already generated zones
public class DistributeLocations : ExecutedOperation
{
  private readonly HashSet<string> RequestedIds;
  private HashSet<string> Ids = [];
  public float Chance = 1f;
  internal double AttemptMultiplier = 1;
  public int Added = 0;
  private int Total = 0;
  public static HashSet<Vector2s> AllowedZones = [];
  private readonly FiltererParameters Args;
  internal readonly Dictionary<Vector2s, ZoneSystem.LocationInstance> LocationsToSpawn = [];
  [ThreadStatic] private static DistributeLocations? Allocating;
  private readonly Dictionary<Vector2s, ZoneSystem.LocationInstance> Allocations = [];
  public DistributeLocations(Terminal context, HashSet<string> ids, FiltererParameters args, bool? explored = null) : base(context, args.Pin)
  {
    RequestedIds = ids;
    Chance = args.Chance;
    Args = new(args)
    {
      Chance = 1f,
      Explored = explored,
      TargetZones = explored switch
      {
        true => TargetZones.Generated,
        false => TargetZones.Ungenerated,
        _ => TargetZones.All
      }
    };
  }
  protected override IEnumerator OnExecute(Stopwatch sw)
  {
    var zs = ZoneSystem.instance;
    var locations = Helper.GetLocations()
      .Where(loc => RequestedIds.Contains(loc.m_prefab.name) && loc.m_enable && loc.m_quantity != 0 &&
        (loc.m_biome & Args.BiomeMask) != Heightmap.Biome.None)
      .Distinct().OrderByDescending(loc => loc.m_prioritized).ToArray();
    if (locations.Length == 0)
    {
      Print("No locations to generate.");
      yield break;
    }
    Ids = locations.Select(loc => loc.m_prefab.name).ToHashSet();
    Total = Count();
    List<string> messages = [];
    var allowedZones = FiltererFactory.Create(Args).Aggregate(Zones.GetZones(Args),
      (zones, filterer) => filterer.FilterZones(zones, ref messages)).ToHashSet();
    if (allowedZones.Count == 0) yield break;
    ClearNotSpawned(allowedZones);
    foreach (var entry in UnplacedLocations(allowedZones))
      Allocations[entry.Key] = entry.Value;

    var lpaAvailable = LPA.IsAvailable();
    var useLpa = lpaAvailable && AttemptMultiplier == 1;
    if (useLpa)
    {
      Print("LPA detected. Handing off spatial allocation.");
      yield return CapturePlacements(LPA.RunCustomPlacement(locations.ToDictionary(loc => loc, loc => loc.m_quantity), allowedZones));
    }
    else
    {
      if (lpaAvailable) Print("Using built-in placement to apply the attempts multiplier.");
      foreach (var location in locations)
      {
        Print($"Generating locations {location.m_prefab.name}. This may take a while...");
        yield return CapturePlacements(GenerateLocationsTimeSliced(this, location, sw, allowedZones, AttemptMultiplier));
      }
    }

    foreach (var entry in UnplacedLocations(allowedZones).ToArray())
    {
      if (!Allocations.TryGetValue(entry.Key, out var allocation) || !Helper.IsCurrentLocation(entry.Key, allocation)) continue;
      if (Chance < 1f && FiltererParameters.random.NextDouble() >= Chance)
      {
        Helper.UnregisterLocation(entry.Key, out _);
        continue;
      }
      if (useLpa && !zs.m_locations.Contains(allocation.m_location))
      {
        var original = LPA.FindOriginal(allocation.m_location, locations);
        if (original == null || !zs.m_locations.Contains(original))
        {
          Helper.UnregisterLocation(entry.Key, out _);
          continue;
        }
        allocation.m_location = original;
        Helper.SetLocation(entry.Key, original, allocation.m_position, false);
      }
      AddPin(allocation.m_position);
      if (zs.IsZoneGenerated(entry.Key)) LocationsToSpawn[entry.Key] = allocation;
    }
    var total = Count();
    Added = total - Total;
    Total = total;

    // Needed to indicate end of generation for some mods.
    if (Hud.instance)
      Hud.instance.m_loadingIndicator.SetShowProgress(false);
  }
  private IEnumerable<KeyValuePair<Vector2s, ZoneSystem.LocationInstance>> UnplacedLocations(HashSet<Vector2s> allowedZones) =>
    ZoneSystem.instance.m_locationInstances.Where(entry => !entry.Value.m_placed && allowedZones.Contains(entry.Key) &&
      Ids.Contains(Helper.LocationName(entry.Value.m_location)));

  private void ClearNotSpawned(HashSet<Vector2s> allowedZones)
  {
    var zs = ZoneSystem.instance;
    var zones = UnplacedLocations(allowedZones).Select(entry => entry.Key).ToArray();
    foreach (var zone in zones)
      Helper.UnregisterLocation(zone, out _);
    // Better Continents adds its own locations after ClearNonPlacedLocations is called.
    // So a workaround is to make a dummy call.
    var wasSkipping = DummyClearNonPlacedLocations.Skip;
    DummyClearNonPlacedLocations.Skip = true;
    try { zs.ClearNonPlacedLocations(); }
    finally { DummyClearNonPlacedLocations.Skip = wasSkipping; }
  }
  private int Count() => ZoneSystem.instance.m_locationInstances.Values.Count(instance => Ids.Contains(Helper.LocationName(instance.m_location)));
  protected override void OnEnd()
  {
    if (Added >= 0)
      Print($"{Added} locations{LocationOperation.IdString(Ids)} added to the world (total amount in the world: {Total}).");
    else
      Print($"{Math.Abs(Added)} locations{LocationOperation.IdString(Ids)} removed from the world (total amount in the world: {Total}).");
  }


  protected override string OnInit()
  {
    return $"Generate locations{LocationOperation.IdString(RequestedIds)}{(Args.Explored.HasValue ? " in " + FiltererParameters.ZonesText(Args.Explored) : "")}.";
  }

  private IEnumerator CapturePlacements(IEnumerator operation)
  {
    using var cleanup = operation as IDisposable;
    while (true)
    {
      object? current;
      var previous = Allocating;
      Allocating = this;
      try
      {
        if (!operation.MoveNext()) yield break;
        current = operation.Current;
      }
      finally
      {
        Allocating = previous;
      }
      yield return current is IEnumerator nested ? CapturePlacements(nested) : current;
    }
  }

  [HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.RegisterLocation))]
  private static class TrackRegistration
  {
    private static void Prefix(ZoneSystem __instance, Vector3 __1, out DistributeLocations? __state)
    {
      __state = Allocating ?? Executor.GetOperations().FirstOrDefault() as DistributeLocations;
      if (__state != null && __instance.m_locationInstances.ContainsKey(ZoneSystem.GetZone(__1)))
        __state = null;
    }

    private static void Postfix(ZoneSystem __instance, ZoneSystem.ZoneLocation __0, Vector3 __1, DistributeLocations? __state)
    {
      if (__state == null) return;
      var zone = ZoneSystem.GetZone(__1);
      if (!__instance.m_locationInstances.TryGetValue(zone, out var instance) ||
        instance.m_location != __0 || !instance.m_position.Equals(__1)) return;
      if (__state == Allocating && !instance.m_placed)
        __state.Allocations[zone] = instance;
      else
        __state.Allocations.Remove(zone);
    }
  }

  internal static IEnumerator GenerateLocationsTimeSliced(BaseOperation op, ZoneSystem.ZoneLocation location,
    Stopwatch timeSliceStopwatch, HashSet<Vector2s> allowedZones, double attemptMultiplier = 1)
  {
    var seed = WorldGenerator.instance.GetSeed() + location.m_prefab.name.GetStableHashCode();
    using var generation = GenerateLocations(op, location, timeSliceStopwatch, allowedZones, attemptMultiplier);
    UnityEngine.Random.State? placementState = null;
    while (true)
    {
      var state = UnityEngine.Random.state;
      try
      {
        if (placementState.HasValue)
          UnityEngine.Random.state = placementState.Value;
        else
          UnityEngine.Random.InitState(seed);
        if (!generation.MoveNext()) yield break;
        placementState = UnityEngine.Random.state;
      }
      finally
      {
        UnityEngine.Random.state = state;
      }
      yield return generation.Current;
    }
  }

  // Copy of vanilla (keep in sync) using AllowedZones instead of IsZoneGenerated and different logging.
  private static IEnumerator<object?> GenerateLocations(BaseOperation op, ZoneSystem.ZoneLocation location,
    Stopwatch timeSliceStopwatch, HashSet<Vector2s> allowedZones, double attemptMultiplier)
  {
    void Print(string value) => op.Print(value);
    var zs = ZoneSystem.instance;
    int errorLocationInZone = 0;
    int errorCenterDistance = 0;
    int errorBiome = 0;
    int errorBiomeArea = 0;
    int errorAlt = 0;
    int errorForest = 0;
    int errorSimilar = 0;
    int errorNotSimilar = 0;
    int errorTerrainDelta = 0;
    int errorVegetation = 0;
    int errorAltBiomeMissing = 0;
    int errorAltBiomeBlock = 0;
    float maxRadius = Mathf.Max(location.m_exteriorRadius, location.m_interiorRadius);
    int attempts = (int)Math.Min(int.MaxValue, Math.Ceiling((location.m_prioritized ? 60000 : 12000) * attemptMultiplier));
    int iterations = 0;
    int placed = zs.CountNrOfLocation(location);
    float maxRange = 10000f;
    List<float> vegetationSamples = [];
    if (!location.m_unique || placed <= 0)
    {
      if (location.m_centerFirst)
      {
        maxRange = location.m_minDistance;
      }
      int i = 0;
      while (i < attempts && placed < location.m_quantity)
      {
        if (timeSliceStopwatch.Elapsed.TotalSeconds >= zs.m_timeSlicedGenerationTimeBudget)
        {
          yield return null;
          timeSliceStopwatch.Restart();
        }
        Vector2s zoneID = location.m_centerFirst
          ? ZoneSystem.GetRandomZone(maxRange)
          : ZoneSystem.GetZone(AltBiomeWorldData.MapSpaceToWorldSpace(location.m_minAltitude < 0f
            ? ZNet.World.m_biomeData.GetRandomPointByBiomes(location.m_biome)
            : ZNet.World.m_biomeData.GetRandomPointByBiomesAboveSeaLevel(location.m_biome)));
        if (location.m_centerFirst)
        {
          maxRange += 1f;
        }
        int num;
        if (zs.m_locationInstances.ContainsKey(zoneID))
        {
          num = errorLocationInZone + 1;
          errorLocationInZone = num;
        }
        else if (allowedZones.Contains(zoneID))
        {
          var zoneCenter = ZoneSystem.GetZoneCenter(zoneID);
          Heightmap.BiomeArea biomeArea = WorldGenerator.instance.GetBiomeArea(zoneCenter);
          if ((location.m_biomeArea & biomeArea) == 0)
          {
            num = errorBiomeArea + 1;
            errorBiomeArea = num;
          }
          else
          {
            for (int j = 0; j < 6; j++)
            {
              if (timeSliceStopwatch.Elapsed.TotalSeconds >= zs.m_timeSlicedGenerationTimeBudget)
              {
                yield return null;
                timeSliceStopwatch.Restart();
              }
              num = iterations + 1;
              iterations = num;
              Vector3 randomPointInZone = ZoneSystem.GetRandomPointInZone(zoneID, maxRadius);
              if (ZoneSystem.GetZone(randomPointInZone) != zoneID) continue;
              float magnitude = randomPointInZone.magnitude;
              if (location.m_minDistance != 0f && magnitude < location.m_minDistance)
              {
                errorCenterDistance++;
                continue;
              }
              if (location.m_maxDistance != 0f && magnitude > location.m_maxDistance)
              {
                errorCenterDistance++;
                continue;
              }
              Heightmap.Biome biome = WorldGenerator.instance.GetBiome(randomPointInZone);
              if ((location.m_biome & biome) == Heightmap.Biome.None)
              {
                errorBiome++;
                continue;
              }
              randomPointInZone.y = WorldGenerator.instance.GetHeight(randomPointInZone.x, randomPointInZone.z, out var mask);
              float altitude = (float)(randomPointInZone.y - 30.0);
              if (altitude < location.m_minAltitude || altitude > location.m_maxAltitude)
              {
                errorAlt++;
                continue;
              }
              if (location.m_inForest)
              {
                float forestFactor = WorldGenerator.GetForestFactor(randomPointInZone);
                if (forestFactor < location.m_forestTresholdMin || forestFactor > location.m_forestTresholdMax)
                {
                  errorForest++;
                  continue;
                }
              }
              if (location.m_minDistanceFromCenter > 0f || location.m_maxDistanceFromCenter > 0f)
              {
                float fromCenter = Utils.LengthXZ(randomPointInZone);
                if ((location.m_minDistanceFromCenter > 0f && fromCenter < location.m_minDistanceFromCenter) || (location.m_maxDistanceFromCenter > 0f && fromCenter > location.m_maxDistanceFromCenter))
                  continue;
              }
              WorldGenerator.instance.GetTerrainDelta(randomPointInZone, location.m_exteriorRadius, out var delta, out _);
              if (delta > location.m_maxTerrainDelta || delta < location.m_minTerrainDelta)
              {
                errorTerrainDelta++;
                continue;
              }
              if (location.m_minDistanceFromSimilar > 0f && zs.HaveLocationInRange(location.m_prefab.m_assetID, location.m_group, randomPointInZone, location.m_minDistanceFromSimilar))
              {
                errorSimilar++;
                continue;
              }
              if (location.m_maxDistanceFromSimilar > 0f && !zs.HaveLocationInRange(location.m_prefab.m_assetID, location.m_groupMax, randomPointInZone, location.m_maxDistanceFromSimilar, maxGroup: true))
              {
                errorNotSimilar++;
                continue;
              }
              float vegetation = mask.a;
              if (location.m_minimumVegetation > 0f && vegetation <= location.m_minimumVegetation)
              {
                errorVegetation++;
                continue;
              }
              if (location.m_maximumVegetation < 1f && vegetation >= location.m_maximumVegetation)
              {
                errorVegetation++;
                continue;
              }
              var biomeSector = WorldGenerator.instance.GetBiomeSector(randomPointInZone);
              if (location.AltBiomeParent != null && !biomeSector.AltBiomes.Any(x => x.m_name == location.AltBiomeParent))
              {
                errorAltBiomeMissing++;
                continue;
              }
              if (biomeSector.AltBiomes.Any(x => x.m_blockLocationNames.Contains(location.m_name)))
              {
                errorAltBiomeBlock++;
                continue;
              }
              if (location.m_surroundCheckVegetation)
              {
                float surround = 0f;
                for (int k = 0; k < location.m_surroundCheckLayers; k++)
                {
                  float distance = (k + 1) / (float)location.m_surroundCheckLayers * location.m_surroundCheckDistance;
                  for (int l = 0; l < 6; l++)
                  {
                    float f = (float)((double)l / 6.0 * (double)Mathf.PI * 2.0);
                    Vector3 point = randomPointInZone + new Vector3(Mathf.Sin(f) * distance, 0f, Mathf.Cos(f) * distance);
                    WorldGenerator.instance.GetHeight(point.x, point.z, out var mask2);
                    float weight = (float)(((double)location.m_surroundCheckDistance - (double)distance) / ((double)location.m_surroundCheckDistance * 2.0));
                    surround += mask2.a * weight;
                  }
                }
                vegetationSamples.Add(surround);
                if (vegetationSamples.Count < 10)
                  continue;
                float max = vegetationSamples.Max();
                float average = vegetationSamples.Average();
                float cutoff = average + (max - average) * location.m_surroundBetterThanAverage;
                if (surround < cutoff)
                  continue;
              }
              if (zs.m_locationInstances.ContainsKey(zoneID)) break;
              if (!zs.m_locations.Contains(location)) yield break;
              zs.RegisterLocation(location, randomPointInZone, false);
              placed++;
              break;
            }
          }
        }
        num = i + 1;
        i = num;
      }
      if (placed < location.m_quantity)
      {
        Print($"Failed to place all {location.m_prefab.name}, placed {placed} out of {location.m_quantity}.");
        if (Settings.VerboseLocations)
        {
          if (errorLocationInZone > 0)
            Print("Failed " + errorLocationInZone + " times because the zone already had a location.");
          if (errorCenterDistance > 0)
            Print("Failed " + errorCenterDistance + " times because the location had wrong distance from the world center.");
          if (errorBiome > 0)
            Print("Failed " + errorBiome + " times because the biome was wrong.");
          if (errorBiomeArea > 0)
            Print("Failed " + errorBiomeArea + " times because the biome area was wrong.");
          if (errorAlt > 0)
            Print("Failed " + errorAlt + " times because the altitude was wrong.");
          if (errorForest > 0)
            Print("Failed " + errorForest + " times because the forest factor was wrong.");
          if (errorSimilar > 0)
            Print("Failed " + errorSimilar + " times because there was a similar location too close.");
          if (errorNotSimilar > 0)
            Print("Failed " + errorNotSimilar + " times because there was no similar location close enough.");
          if (errorTerrainDelta > 0)
            Print("Failed " + errorTerrainDelta + " times because the terrain delta was too high.");
          if (errorVegetation > 0)
            Print("Failed " + errorVegetation + " times because the vegetation factor was wrong.");
          if (errorAltBiomeMissing > 0)
            Print("Failed " + errorAltBiomeMissing + " times because the required alt biome was missing.");
          if (errorAltBiomeBlock > 0)
            Print("Failed " + errorAltBiomeBlock + " times because the alt biome blocked the location.");
        }
      }
    }
  }
}

[HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.ClearNonPlacedLocations))]
public class DummyClearNonPlacedLocations
{
  public static bool Skip = false;
  static bool Prefix() => !Skip;
}
