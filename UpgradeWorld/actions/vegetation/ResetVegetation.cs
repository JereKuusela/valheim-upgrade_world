using System.Collections.Generic;
using System.Linq;

namespace UpgradeWorld;

/// This was combined from remove and add so that chance works correctly with zones.
public class ResetVegetation : VegetationOperation
{
  public int Counter = 0;
  protected int Removed = 0;
  public HashSet<int> Hashes = [];
  public ResetVegetation(Terminal context, HashSet<string> ids, FiltererParameters args) : base(context, ids, args)
  {
    Operation = "Reset vegetation";
    InitString = args.Print($"Reset vegetation{Helper.IdString(ids)} from");
    args.TargetZones = TargetZones.Generated;
    Filterers = FiltererFactory.Create(args);
    // No parameter -> all vegetation.
    if (ids.Count == 0)
      ids = [.. ZoneSystem.instance.m_vegetation.Select(veg => veg.m_prefab.name)];
    // Automatically clean up fractions as well.
    Hashes = [.. ids.Select(id => id.GetStableHashCode())];
    // Automatically clean up fractions as well.
    foreach (var id in ids)
    {
      if (ZNetScene.instance.GetPrefab(id + "_frac"))
        Hashes.Add((id + "_frac").GetStableHashCode());
    }
  }
  protected override bool ExecuteZone(Vector2s zone)
  {
    var zs = ZoneSystem.instance;
    if (zs.IsZoneLoaded(zone))
    {
      Remove(zone);
      SpawnVegetation(zone);
      Zones.ReleaseZone(zone);
      return true;
    }
    Zones.PokeZone(zone);
    return false;
  }
  protected void Remove(Vector2s zone)
  {
    var zdos = Helper.GetZDOs(zone);
    if (zdos == null) return;
    foreach (var zdo in zdos)
    {
      if (!Args.RollAmount()) continue;
      if (!Hashes.Contains(zdo.m_prefab)) continue;
      AddPin(zdo.GetPosition());
      Helper.RemoveZDO(zdo);
      Removed++;
    }
  }
  protected void SpawnVegetation(Vector2s zone) => PlaceVegetation(zone, ref Counter);
  protected override void OnEnd()
  {
    base.OnEnd();
    var text = $"{Operation} completed. {Removed} vegetations removed. {Counter} vegetations added.";
    if (Failed > 0) text += " " + Failed + " errors.";
    Print(text);
  }
}

