using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UpgradeWorld;
/// <summary>Removes missing objects from the world.</summary>
public class CleanDuplicates : EntityOperation
{
  public CleanDuplicates(Terminal context, FiltererParameters args, ZDO[]? selected = null) : base(context, args.Pin)
  {
    Clean(args, selected);
  }

  private void Clean(FiltererParameters args, ZDO[]? selected)
  {
    var generated = ZoneSystem.instance.m_generatedZones;
    var pending = PendingRemovals;
    IEnumerable<ZDO> candidates = selected ?? (IEnumerable<ZDO>)ZDOMan.instance.m_objectsByID.Values;
    var live = candidates.Where(zdo => !pending.Contains(zdo.m_uid));
    if (selected == null) live = FilterZdos(live, args);
    HashSet<ZDO> toRemove = [];
    foreach (var group in live.GroupBy(zdo => zdo.GetSector()))
    {
      if (!generated.Contains(group.Key)) continue;
      var sectorObjects = group.ToList();
      for (var i = 0; i < sectorObjects.Count; i++)
      {
        var zdo = sectorObjects[i];
        for (var j = i + 1; j < sectorObjects.Count; j++)
        {
          var other = sectorObjects[j];
          if (zdo.m_prefab == other.m_prefab && zdo.m_position == other.m_position && zdo.m_rotation == other.m_rotation &&
              (zdo.m_prefab != LocationProxyHash ||
                (GetProxyLocationIds(zdo) == GetProxyLocationIds(other) && zdo.GetInt(ZDOVars.s_seed) == other.GetInt(ZDOVars.s_seed))))
            toRemove.Add(other);
        }
      }
    }
    HashSet<Vector3> pins = [];
    var scene = ZNetScene.instance;
    var removed = 0;
    foreach (var zdo in Helper.RemoveZDOs(toRemove, pending))
    {
      removed++;
      if (pins.Add(zdo.m_position)) AddPin(zdo.m_position);
      if (Settings.Verbose)
        Print($"Removed duplicate object {scene.GetPrefab(zdo.m_prefab)?.name} at {zdo.m_position}.");
    }
    if (selected == null || removed > 0)
      Print($"Removed {removed} duplicated object{S(removed)}.");
  }

}
