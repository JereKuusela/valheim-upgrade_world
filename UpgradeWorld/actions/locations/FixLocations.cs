namespace UpgradeWorld;
///<summary>Spawns locations in explored areas.</summary>
public class FixLocations : BaseOperation
{
  private int Fixed = 0;
  public FixLocations(Terminal context, FiltererParameters args) : base(context, args.Pin)
  {
    Execute();
  }

  void Execute()
  {
    // Iterate over all objects, find location proxies and check if the registered location is still valid.
    var zs = ZoneSystem.instance;
    var zdos = ZDOMan.instance.m_objectsByID.Values;
    foreach (var zdo in zdos)
    {
      if (!IsLiveLocationProxy(zdo)) continue;
      var location = Helper.GetLocation(GetProxyLocationHash(zdo));
      if (location == null) continue;
      var zone = ZoneSystem.GetZone(zdo.m_position);
      // If something already exists, no need to fix it.
      if (zs.m_locationInstances.ContainsKey(zone)) continue;
      zs.RegisterLocation(location, zdo.m_position, true);
      Fixed++;
      AddPin(zdo.m_position);
      if (Settings.Verbose)
        Print($"Fixed location {location.m_prefabName} at {zone}");
    }
    Print($"{Fixed} locations fixed.");
    PrintPins();
  }

}
