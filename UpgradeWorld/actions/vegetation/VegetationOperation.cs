using Common;
using System.Collections.Generic;
using System.Linq;
namespace UpgradeWorld;

public abstract class VegetationOperation : ZoneOperation
{
  public static List<string> AllIds() => ServerIds.VegetationIds();
  public static HashSet<string> GetIds(List<string> ids, List<string> ignore)
  {
    return [.. AllIds().Where(id => (ids.Count == 0 || ids.Contains(id)) && (ignore.Count == 0 || !ignore.Contains(id)))];
  }
  public HashSet<string> Ids = [];
  private readonly float Amount = 1f;
  private static List<ZoneSystem.ZoneVegetation> OriginalVegetation = [];
  private static List<ZoneSystem.ZoneVegetation> Vegetation = [];
  public VegetationOperation(Terminal context, HashSet<string> ids, FiltererParameters args) : base(context, args)
  {
    args.TargetZones = TargetZones.Generated;
    Amount = args.Amount;
    Ids = ids;
  }
  protected override void OnStart()
  {
    base.OnStart();
    OriginalVegetation = ZoneSystem.instance.m_vegetation;
    Vegetation = [.. ZoneSystem.instance.m_vegetation.Select(veg => veg.Clone())];
    if (Ids.Count > 0)
      Set(GetWithOnlyIds(Ids, true));
    if (Amount != 1f)
      SetAmount(Amount);

  }
  protected void OverrideVegetation()
  {
    ZoneSystem.instance.m_vegetation = Vegetation;
  }
  protected void RestoreVegetation()
  {
    ZoneSystem.instance.m_vegetation = OriginalVegetation;
  }
  private static bool[] GetWithOnlyIds(HashSet<string> ids, bool value) =>
    [.. Vegetation.Select(veg => ids.Contains(veg.m_prefab.name) ? value : !value)];
  private static void Set(bool[] values)
  {
    for (var i = 0; i < Vegetation.Count; i++) Vegetation[i].m_enable = values[i];
  }
  private static void SetAmount(float amount)
  {
    foreach (var veg in Vegetation)
    {
      veg.m_min += amount;
      veg.m_max += amount;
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
