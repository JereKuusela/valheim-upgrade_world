using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UpgradeWorld;

public abstract class VegetationOperation : ZoneOperation
{
  private static List<string>? ServerIds = null;
  private static int ServerIdsHash = 0;
  public static List<string> AllIds()
  {
    if (ServerIds != null) return ServerIds;
    return [.. ZoneSystem.instance.m_vegetation.Select(veg => veg.m_prefab.name).Distinct()];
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
  public static HashSet<string> GetIds(List<string> ids, List<string> ignore)
  {
    return [.. AllIds().Where(id => (ids.Count == 0 || ids.Contains(id)) && (ignore.Count == 0 || !ignore.Contains(id)))];
  }
  public HashSet<string> Ids = [];
  private readonly float Amount = 1f;
  private List<ZoneSystem.ZoneVegetation> Vegetation = [];
  private readonly List<GameObject> Spawned = [];
  public VegetationOperation(Terminal context, HashSet<string> ids, FiltererParameters args) : base(context, args)
  {
    args.TargetZones = TargetZones.Generated;
    Amount = args.Amount;
    Ids = ids;
  }
  protected override void OnStart()
  {
    base.OnStart();
    Vegetation = [.. ZoneSystem.instance.m_vegetation.Select(veg => veg.Clone())];
    var filter = Ids.Count > 0;
    foreach (var vegetation in Vegetation)
    {
      if (filter) vegetation.m_enable = Ids.Contains(vegetation.m_prefab.name);
      if (Amount == 1f) continue;
      vegetation.m_min += Amount;
      vegetation.m_max += Amount;
    }
  }
  protected void PlaceVegetation(Vector2s zone, ref int counter)
  {
    var zs = ZoneSystem.instance;
    var root = zs.m_zones[zone].m_root;
    var zonePos = ZoneSystem.GetZonePos(zone);
    var heightmap = Zones.GetHeightmap(root);
    var clearAreas = AddVegetation.GetClearAreas(zone);
    var vegetation = zs.m_vegetation;
    var terrainReset = ResetTerrain.Active;
    var ghostInit = ZNetView.m_ghostInit;
    var randomState = Random.state;
    try
    {
      ResetTerrain.Active = Args.TerrainReset != 0f;
      zs.m_vegetation = Vegetation;
      try
      {
        zs.PlaceVegetation(zone, zonePos, root.transform, heightmap, clearAreas, ZoneSystem.SpawnMode.Ghost, Spawned);
      }
      finally
      {
        zs.m_vegetation = vegetation;
        ZNetView.m_ghostInit = ghostInit;
        Random.state = randomState;
      }
      counter += Spawned.Count;
      foreach (var obj in Spawned)
      {
        ResetTerrain.Execute(obj.transform.position, Args.TerrainReset);
        AddPin(obj.transform.position);
      }
    }
    finally
    {
      ResetTerrain.Active = terrainReset;
      foreach (var obj in Spawned) Object.Destroy(obj);
      Spawned.Clear();
    }
  }

  public static void Register(string name, params string[] extras)
  {
    var named = FiltererParameters.GetAutoComplete(["altbiomes", "locations", "safeZones", "chance", "amount", "start", "force", "pin", "noEdges", .. extras]);
    named["id"] = index => AllIds();
    named["ignore"] = index => AllIds();
    FiltererParameters.Register(name, named, AllIds);
  }
}
