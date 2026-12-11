using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UpgradeWorld;
///<summary>Base class for all operations. Only provides basic utilities.</summary>
public abstract class BaseOperation(Terminal context, Minimap.PinType? pin = null)
{
  protected static readonly int LocationReferenceHash = "locationreference".GetStableHashCode();
  protected int LocationProxyHash = Helper.LocationProxyHash;
  protected int LocationHash = "location".GetStableHashCode();
  protected Terminal Context = context ?? Console.instance;
  public ZRpc? User = ServerExecution.User;
  protected readonly List<Vector3> Pins = [];
  // Set while a wrapper operation runs nested operations, so their pins are printed by the wrapper.
  protected static List<Vector3>? SharedPins;
  private HashSet<ZDOID>? pendingRemovals;
  protected HashSet<ZDOID> PendingRemovals => pendingRemovals ??= ZDOMan.instance.m_destroySendList.ToHashSet();

  protected bool IsLiveLocationProxy(ZDO zdo) => zdo.m_prefab == LocationProxyHash && !PendingRemovals.Contains(zdo.m_uid);

  protected static (int Native, int Reference) GetProxyLocationIds(ZDO proxy)
  {
    var hash = proxy.GetInt(ZDOVars.s_location);
    var reference = proxy.GetInt(LocationReferenceHash);
    return (hash, reference == 0 ? hash : reference);
  }

  protected internal static int GetProxyLocationHash(ZDO proxy, bool fallbackToNative = false)
  {
    var (hash, reference) = GetProxyLocationIds(proxy);
    if (hash == 0 || hash == reference) return reference;
    var zs = ZoneSystem.instance;
    var clone = zs.GetLocation(reference);
    if (clone == null)
    {
      var pos = proxy.GetPosition();
      if (zs.m_locationInstances.TryGetValue(ZoneSystem.GetZone(pos), out var saved) &&
          Helper.LocationName(saved.m_location) is { Length: > 0 } name && name.GetStableHashCode() == reference &&
          SamePositionXZ(pos, saved.m_position))
        clone = saved.m_location;
    }
    if (clone == null) return fallbackToNative ? hash : reference;
    var prefab = zs.GetLocation(hash);
    return prefab == null || clone.m_prefab.m_assetID.Equals(prefab.m_prefab.m_assetID) ? reference : hash;
  }

  private static bool SamePositionXZ(Vector3 a, Vector3 b) => a.x == b.x && a.z == b.z;

  protected bool MatchesLocationProxy(ZDO proxy, ZoneSystem.LocationInstance instance, bool fallbackToNative = false) =>
    SamePositionXZ(proxy.GetPosition(), instance.m_position) && Helper.LocationName(instance.m_location) is { Length: > 0 } name &&
    GetProxyLocationHash(proxy, fallbackToNative) == name.GetStableHashCode();

  protected void ClearLocation(Vector2s zone, ZoneSystem.LocationInstance location, float radius, Func<Vector2s, bool>? isProtected) =>
    Helper.ClearZDOsWithinDistance(zone, location.m_position, radius, location.m_location.m_interiorRadius > 0f,
      proxy => MatchesLocationProxy(proxy, location), PendingRemovals, isProtected);

  public void Print(string value, bool addDot = true)
  {
    if (addDot && !value.EndsWith(".")) value += ".";
    Helper.Print(Context, User, value);
  }
  protected void Log(IEnumerable<string> values)
  {
    ZLog.Log("\n" + string.Join("\n", values));
  }
  protected void LogResult(IEnumerable<string> values)
  {
    Log(values);
    Print("Output written to the log file instead of the console");
  }
  protected void Print(IEnumerable<string> values, bool addDot = true)
  {
    foreach (var s in values) Print(s, addDot);
  }
  protected void PrintOnce(string value, bool addDot = true, float limiter = 10f)
  {
    if (addDot && !value.EndsWith(".")) value += ".";
    Helper.PrintOnce(Context, User, value, limiter);
  }
  protected void AddPin(Vector3 pos)
  {
    if (pin.HasValue) (SharedPins ?? Pins).Add(pos);
  }
  protected void PrintPins()
  {
    if (!pin.HasValue) return;
    var type = pin.Value;
    if (User != null)
    {
      User.Invoke(ServerExecution.RPC_Pins, string.Join("|", Pins.Select(pos => Helper.PrintPin(pos) + ", " + type)));
    }
    else
    {
      var findPins = Console.instance.m_findPins;
      foreach (var pin in findPins)
        Minimap.instance?.RemovePin(pin);
      findPins.Clear();
      foreach (var pos in Pins)
      {
        var pin = Minimap.instance?.AddPin(pos, type, "", false, false, Player.m_localPlayer.GetPlayerID());
        if (pin != null)
          findPins.Add(pin);
      }
    }
  }
}
