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
    var hasLocation = zs.m_locationInstances.TryGetValue(zone, out var location);
    if (hasLocation && !zs.IsZoneLoaded(zone))
    {
      Zones.PokeZone(zone);
      return false;
    }
    try
    {
      if (hasLocation && !PlayerBaseFilterer.HasBase(zone, Args.SafeZones) && ExecuteLocation(zone, location)) Operated++;
      return true;
    }
    finally { Zones.ReleaseZone(zone); }
  }
  protected abstract bool ExecuteLocation(Vector2s zone, ZoneSystem.LocationInstance location);

  protected bool CheckLocation(Vector2s zone, ZoneSystem.ZoneLocation? location)
  {
    if (Helper.IsLocationAvailable(location)) return true;
    var name = Helper.LocationName(location);
    Print($"Location {(name.Length > 0 ? name : "???")} is missing at {zone}");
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
    var isProtected = PlayerBaseFilterer.Protection(Args.SafeZones);
    ClearLocation(zone, location, clearRadius, isProtected);
    location.m_placed = false;
    if (!Helper.IsCurrentLocation(zone, location)) return false;
    var resetRadius = Args.TerrainReset == 0f ? location.m_location.m_exteriorRadius : Args.TerrainReset;
    var protectedZones = isProtected == null ? null : new HashSet<Vector2s>();
    ResetTerrain.Execute(location.m_position, resetRadius, PendingRemovals, isProtected, protectedZones);
    if (!Helper.IsCurrentLocation(zone, location) || PlayerBaseFilterer.HasBase(zone, Args.SafeZones) ||
      !CheckLocation(zone, location.m_location)) return false;
    List<UnityEngine.GameObject> spawnedObjects = [];
    // The old location's terrain may still be applied until the end of the frame.
    var previousArea = ResetTerrain.SpawnArea;
    var wasGhostInit = ZNetView.m_ghostInit;
    ResetTerrain.SpawnArea = (location.m_position, resetRadius, protectedZones);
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

