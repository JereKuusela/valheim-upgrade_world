using System.Collections.Generic;
using System.Linq;

namespace UpgradeWorld;
///<summary>Destroys and spawns given locations.</summary>
public class RegenerateLocations : LocationOperation
{
  private readonly HashSet<string> TargetIds;
  public RegenerateLocations(Terminal context, HashSet<string> ids, FiltererParameters args) : base(context, args)
  {
    Operation = "Reset locations";
    InitString = args.Print("Reset locations at");
    Verb = "reseted";
    TargetIds = ids;
    Filterers.RemoveAll(filterer => filterer is not AltBiomeFilterer);
  }

  protected override string OnInit() => InitString + ".";

  protected override void OnStart()
  {
    if (Args.SafeZones > 0) PlayerBaseFilterer.Refresh(Args.SafeZones);
    var zones = Zones.GetZones(Args).Where(IsSelected).ToArray();
    List<string> messages = [];
    foreach (var filterer in Filterers) zones = filterer.FilterZones(zones, ref messages);
    ZonesToUpgrade = [.. zones.Where(_ => Args.Roll())];
  }

  private bool IsSelected(Vector2s zone) => ZoneSystem.instance.m_locationInstances.TryGetValue(zone, out var entry) &&
    entry.m_placed && TargetIds.Contains(Helper.LocationName(entry.m_location)) && Args.FilterPosition(entry.m_position, Args.SafeZones > 0);

  protected override bool ExecuteZone(Vector2s zone)
  {
    if (IsSelected(zone)) return base.ExecuteZone(zone);
    Zones.ReleaseZone(zone);
    return true;
  }

  protected override bool ExecuteLocation(Vector2s zone, ZoneSystem.LocationInstance location)
  {
    if (!CheckLocation(zone, location.m_location)) return false;

    Helper.SetLocation(zone, location.m_location, location.m_position, false);
    if (!SpawnLocation(zone, location, Args.ObjectReset ?? location.m_location.m_exteriorRadius)) return false;
    AddPin(location.m_position);
    if (Settings.Verbose)
      Print("Location " + location.m_location.m_prefab.name + " reseted at " + zone.ToString());
    return true;
  }
}

