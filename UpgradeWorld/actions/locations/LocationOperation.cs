using System;
using System.Collections.Generic;
using System.Linq;
namespace UpgradeWorld;

public abstract class LocationOperation : ZoneOperation
{
  protected int Operated = 0;
  protected string Verb = "";
  private static List<string>? ServerIds = null;
  private static int ServerIdsHash = 0;
  public LocationOperation(Terminal context, FiltererParameters args) : base(context, args)
  {
    args.TargetZones = TargetZones.Generated;
    Filterers = FiltererFactory.Create(args);
  }
  protected override bool ExecuteZone(Vector2s zone)
  {
    var zs = ZoneSystem.instance;
    var locations = zs.m_locationInstances;
    if (!locations.TryGetValue(zone, out var location)) return true;
    if (zs.IsZoneLoaded(zone))
    {
      if (ExecuteLocation(zone, location)) Operated++;
      Zones.ReleaseZone(zone);
      return true;
    }
    Zones.PokeZone(zone);
    return false;
  }
  protected abstract bool ExecuteLocation(Vector2s zone, ZoneSystem.LocationInstance location);
  protected override void OnEnd()
  {
    var text = $"{Operation} completed. {Operated} locations {Verb}.";
    if (Failed > 0) text += " " + Failed + " errors.";
    Print(text);
  }
  /// <summary>Spawns a location to the game world.</summary>
  protected void SpawnLocation(Vector2s zone, ZoneSystem.LocationInstance location, float clearRadius)
  {
    var zs = ZoneSystem.instance;
    var root = zs.m_zones[zone].m_root;
    var zonePos = ZoneSystem.GetZonePos(zone);
    var heightmap = Zones.GetHeightmap(root);
    Helper.ClearAreaForLocation(zone, location, clearRadius);
    var resetRadius = Args.TerrainReset == 0f ? location.m_location.m_exteriorRadius : Args.TerrainReset;
    ResetTerrain.Execute(location.m_position, resetRadius);
    zs.m_tempSpawnedObjects.Clear();
    zs.m_tempClearAreas.Clear();
    // The old location's terrain may still be applied until the end of the frame.
    var previousArea = ResetTerrain.SpawnArea;
    ResetTerrain.SpawnArea = (location.m_position, resetRadius);
    try
    {
      zs.PlaceLocations(zone, zonePos, root.transform, heightmap, zs.m_tempClearAreas, ZoneSystem.SpawnMode.Ghost, zs.m_tempSpawnedObjects);
    }
    finally
    {
      ResetTerrain.SpawnArea = previousArea;
    }
    foreach (var obj in zs.m_tempSpawnedObjects)
      UnityEngine.Object.Destroy(obj);
    zs.m_tempSpawnedObjects.Clear();
  }
  public static HashSet<string> Ids(IEnumerable<string> ids, IEnumerable<string> ignore)
  {
    // Safeguard against missing the argument.
    if (ids.Count() == 0) return [];
    return [.. AllIds().Where(id => ids.Any(pattern => Helper.IsIncluded(pattern, id)) && !ignore.Any(pattern => Helper.IsIncluded(pattern, id)))];
  }
  public static List<string> AllIds()
  {
    if (ServerIds != null) return ServerIds;
    return [.. Helper.GetLocations().Select(location => location.m_prefab.name).Distinct()];
  }
  public static void SetServerIds(string? data)
  {
    if (data == null)
    {
      ServerIds = null;
      ServerIdsHash = 0;
      return;
    }
    var hash = data.GetStableHashCode();
    if (ServerIdsHash == hash) return;
    ServerIdsHash = hash;
    ServerIds = [.. data.Split('|').Where(s => !string.IsNullOrEmpty(s))];
  }
  public static int GetServerIdsHash() => ServerIdsHash;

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
  };

  /// <summary>Registers a command. Extras are optional named parameters: "log", "explored".</summary>
  public static void Register(string name, string[] names, params string[] extras)
  {
    var named = FiltererParameters.GetAutoComplete(names);
    named["ignore"] = index => AllIds();
    foreach (var extra in extras) named[extra] = Extras[extra];
    FiltererParameters.Register(name, named, AllIds);
  }
}

