using Common;
using System;
using System.Collections.Generic;
using System.Linq;
namespace UpgradeWorld;

public abstract class LocationOperation : ZoneOperation
{
  protected int Operated = 0;
  protected string Verb = "";
  public LocationOperation(Terminal context, FiltererParameters args) : base(context, args)
  {
    args.TargetZones = TargetZones.Generated;
    Filterers = FiltererFactory.Create(args);
  }
  protected override bool ExecuteZone(Vector2s zone)
  {
    var zs = ZoneSystem.instance;
    var hasLocation = zs.m_locationInstances.TryGetValue(zone, out var location);
    if (hasLocation && !zs.IsZoneLoaded(zone))
    {
      Zones.PokeZone(zone);
      return false;
    }
    try
    {
      if (hasLocation && !ProtectedZones.Contains(zone) && ExecuteLocation(zone, location)) Operated++;
      return true;
    }
    finally { Zones.ReleaseZone(zone); }
  }
  protected abstract bool ExecuteLocation(Vector2s zone, ZoneSystem.LocationInstance location);

  protected bool CheckLocation(Vector2s zone, ZoneSystem.ZoneLocation? location)
  {
    if (Helper.IsLocationAvailable(location)) return true;
    Print($"Location {Helper.LocationDisplayName(location)} is missing at {zone}");
    return false;
  }

  protected override void OnEnd()
  {
    var text = $"{Operation} completed. {Operated} locations {Verb}.";
    if (Failed > 0) text += " " + Failed + " errors.";
    Print(text);
  }
  /// <summary>Spawns a location to the game world.</summary>
  protected bool SpawnLocation(Vector2s zone, ZoneSystem.LocationInstance location, float clearRadius)
  {
    var zs = ZoneSystem.instance;
    var root = zs.m_zones[zone].m_root;
    var zonePos = ZoneSystem.GetZonePos(zone);
    var heightmap = Zones.GetHeightmap(root);
    location.m_placed = false;
    var resetRadius = Args.TerrainRadius(location.m_location);
    if (!ClearLocationArea(zone, location, clearRadius, resetRadius) || !CheckLocation(zone, location.m_location)) return false;
    List<UnityEngine.GameObject> spawnedObjects = [];
    // The old location's terrain may still be applied until the end of the frame.
    var previousArea = ResetTerrain.SpawnArea;
    var wasGhostInit = ZNetView.m_ghostInit;
    ResetTerrain.SpawnArea = (location.m_position, resetRadius, ProtectedZones);
    try
    {
      zs.PlaceLocations(zone, zonePos, root.transform, heightmap, [], ZoneSystem.SpawnMode.Ghost, spawnedObjects);
    }
    finally
    {
      ResetTerrain.SpawnArea = previousArea;
      ZNetView.m_ghostInit = wasGhostInit;
      foreach (var obj in spawnedObjects)
        UnityEngine.Object.Destroy(obj);
    }
    if (!zs.m_locationInstances.TryGetValue(zone, out var placed) || !placed.m_placed) return false;
    Helper.SetLocation(zone, placed.m_location, placed.m_position, true);
    return true;
  }
  public static HashSet<string> Ids(IEnumerable<string> ids, IEnumerable<string> ignore)
  {
    // Safeguard against missing the argument.
    if (ids.Count() == 0) return [];
    return [.. AllIds().Where(id => ids.Any(pattern => Helper.IsIncluded(pattern, id)) && !ignore.Any(pattern => Helper.IsIncluded(pattern, id)))];
  }
  public static List<string> AllIds() => ServerIds.LocationIds();

  public static string IdString(IEnumerable<string> ids)
  {
    if (ids.Count() == AllIds().Count) return "";
    if (ids.Count() == 0) return "";
    return " " + Helper.JoinRows(ids);
  }
  private static readonly Dictionary<string, Func<int, List<string>?>> Extras = new()
  {
    ["log"] = index => CommandWrapper.Flag("log", "Outputs to the log file instead of the console"),
    ["explored"] = index => index == 0 ? ["true", "false"] : null,
    ["attempts"] = index => index == 0 ? CommandWrapper.Info("attempts=<color=yellow>multiplier</color> | Scales the placement attempt budget (default 1).") : null,
  };

  /// <summary>Registers a command with optional named parameters from Extras.</summary>
  public static void Register(string name, string[] names, params string[] extras)
  {
    var named = FiltererParameters.GetAutoComplete(names);
    named["ignore"] = index => AllIds();
    foreach (var extra in extras) named[extra] = Extras[extra];
    FiltererParameters.Register(name, named, AllIds);
  }
}

