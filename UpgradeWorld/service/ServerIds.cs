// Shared code: keep identical in EWD, UW and SD (only the namespace differs).
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace Common;

// Server pushes location/vegetation ids to clients on connect and on change; state is shared between mods through AppDomain data.
public static class ServerIds
{
  const int Version = 1;
  const string RPC_Sync = "ServerIds_Sync";
  const string RPC_Request = "ServerIds_Request";
  const string VersionKey = "ServerIds.Version";
  const string OwnerKey = "ServerIds.Owner";
  const string LocationsKey = "ServerIds.Locations";
  const string VegetationKey = "ServerIds.Vegetation";

  static string Self => typeof(ServerIds).Assembly.FullName;
  static bool IsOwner => AppDomain.CurrentDomain.GetData(OwnerKey) as string == Self;

  // Call from plugin Awake. Highest version claims ownership of the RPC handling.
  public static void Init()
  {
    var domain = AppDomain.CurrentDomain;
    if (domain.GetData(VersionKey) is int stored && stored >= Version) return;
    domain.SetData(VersionKey, Version);
    domain.SetData(OwnerKey, Self);
  }

  // Call from plugin Start, once every Awake has finished and the owner is final.
  public static void Patch(Harmony harmony)
  {
    if (!IsOwner) return;
    harmony.Patch(AccessTools.Method(typeof(ZNet), nameof(ZNet.RPC_PeerInfo)), postfix: new HarmonyMethod(typeof(ServerIds), nameof(OnPeerInfo)));
    harmony.Patch(AccessTools.Method(typeof(ZNet), nameof(ZNet.OnDestroy)), prefix: new HarmonyMethod(typeof(ServerIds), nameof(Clear)));
  }

  static List<ZoneSystem.ZoneLocation>? locationSource;
  static List<string> locationCache = [];
  static List<ZoneSystem.ZoneVegetation>? vegetationSource;
  static List<string> vegetationCache = [];

  public static List<string> LocationIds()
  {
    if (AppDomain.CurrentDomain.GetData(LocationsKey) is List<string> received) return received;
    var zs = ZoneSystem.instance;
    if (!zs) return [];
    if (!ReferenceEquals(locationSource, zs.m_locations))
    {
      locationSource = zs.m_locations;
      locationCache = [.. zs.m_locations.Where(IsValid).Select(l => l.m_prefab.name).Distinct().OrderBy(id => id, StringComparer.OrdinalIgnoreCase)];
    }
    return locationCache;
  }
  public static List<string> VegetationIds()
  {
    if (AppDomain.CurrentDomain.GetData(VegetationKey) is List<string> received) return received;
    var zs = ZoneSystem.instance;
    if (!zs) return [];
    if (!ReferenceEquals(vegetationSource, zs.m_vegetation))
    {
      vegetationSource = zs.m_vegetation;
      vegetationCache = [.. zs.m_vegetation.Where(IsValid).Select(v => v.m_prefab.name).Distinct().OrderBy(id => id, StringComparer.OrdinalIgnoreCase)];
    }
    return vegetationCache;
  }
  // Important to be like this because vanilla includes invalid locations.
  public static bool IsValid(ZoneSystem.ZoneLocation loc) => loc != null && (!string.IsNullOrEmpty(loc.m_prefab.m_name) || loc.m_prefab.IsValid);
  public static bool IsValid(ZoneSystem.ZoneVegetation veg) => veg != null && veg.m_prefab != null && !string.IsNullOrEmpty(veg.m_prefab.name);

  // Call on server when ids change.
  public static void Send()
  {
    var zNet = ZNet.instance;
    if (!zNet || !zNet.IsServer()) return;
    foreach (var peer in zNet.GetPeers())
    {
      if (peer.IsReady()) SendTo(peer.m_rpc);
    }
  }
  static void SendTo(ZRpc rpc) => rpc.Invoke(RPC_Sync, [string.Join("|", LocationIds()), string.Join("|", VegetationIds())]);

  static void Receive(ZRpc rpc, string locations, string vegetation)
  {
    var domain = AppDomain.CurrentDomain;
    domain.SetData(LocationsKey, Split(locations));
    domain.SetData(VegetationKey, Split(vegetation));
  }
  static List<string> Split(string data) => [.. data.Split('|').Where(s => !string.IsNullOrEmpty(s))];

  // Pull instead of push: ServerSync buffers the server's PeerInfo, so a push here could arrive before the client has registered.
  static void OnPeerInfo(ZNet __instance, ZRpc rpc)
  {
    if (__instance.IsServer())
      rpc.Register(RPC_Request, SendTo);
    else if (__instance.GetPeer(rpc)?.m_server == true)
    {
      rpc.Register<string, string>(RPC_Sync, Receive);
      rpc.Invoke(RPC_Request);
    }
  }

  static void Clear(ZNet __instance)
  {
    if (__instance != ZNet.instance) return;
    AppDomain.CurrentDomain.SetData(LocationsKey, null);
    AppDomain.CurrentDomain.SetData(VegetationKey, null);
  }
}
