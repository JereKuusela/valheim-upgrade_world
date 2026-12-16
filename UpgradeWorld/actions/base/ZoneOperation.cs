using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
namespace UpgradeWorld;
///<summary>Base class for all zone based operations. Provides the "zone by zone" execution logic.</summary>
public abstract class ZoneOperation(Terminal context, FiltererParameters args) : ExecutedOperation(context, args.Pin)
{
  public string Operation = "BaseOperation";
  protected Vector2s[] ZonesToUpgrade = Zones.GetZones(args);
  protected int ZoneIndex = 0;
  protected FiltererParameters Args = args;
  protected List<IZoneFilterer> Filterers = [];
  protected string InitString = "";
  protected override void OnStart() => ProtectedZones = PlayerBaseFilterer.Find(Args.SafeZones);
  protected override string OnInit()
  {
    List<string> messages = [];
    ZonesToUpgrade = Filterers.Aggregate(ZonesToUpgrade, (zones, filterer) => filterer.FilterZones(zones, ref messages));
    InitString += $" {ZonesToUpgrade.Length} zones";
    if (messages.Count > 0)
      InitString += $": {Helper.JoinRows(messages)}";
    InitString += $".";
    return InitString;
  }
  protected abstract bool ExecuteZone(Vector2s zone);
  protected override IEnumerator OnExecute(Stopwatch sw)
  {
    UpdateConsole(true);
    if (ZonesToUpgrade == null || ZonesToUpgrade.Length == 0)
      yield break;

    LastSuccessTimer.Restart();
    while (ZoneIndex < ZonesToUpgrade.Length)
    {
      var zone = ZonesToUpgrade[ZoneIndex];
      var success = ExecuteZone(zone);
      MoveToNextZone(success);

      if (success)
      {
        // Yield periodically to avoid freezing.
        var currentTime = sw.ElapsedMilliseconds;
        if (currentTime >= Executor.ProgressMin)
        {
          UpdateConsole();
          yield return null;
          sw.Restart();
        }
      }
      // Also yield on failure to allow zone loading to complete.
      else
      {
        UpdateConsole();
        yield return null;
        sw.Restart();
      }
    }

    UpdateConsole(true);
  }

  private readonly Stopwatch LastSuccessTimer = Stopwatch.StartNew();
  private void MoveToNextZone(bool success)
  {
    if (success)
    {
      LastSuccessTimer.Restart();
      ZoneIndex++;
    }
    else
    {
      // 10 seconds waiting may seem long, but it's only purpose is to avoid complete stalling.
      if (LastSuccessTimer.ElapsedMilliseconds >= 10000)
      {
        Failed++;
        LastSuccessTimer.Restart();
        ZoneIndex++;
      }
    }
  }
  private void UpdateConsole(bool force = false)
  {
    if (Settings.Verbose)
    {
      var totalString = ZonesToUpgrade.Length.ToString();
      var updatedString = ZoneIndex.ToString().PadLeft(totalString.Length, '0');
      PrintOnce(Operation + ": " + updatedString + "/" + totalString, false, force ? 0f : 2f);
    }
    else
    {
      var percent = Math.Min(100, ZonesToUpgrade.Length == 0 ? 100 : (int)Math.Floor(100.0 * ZoneIndex / ZonesToUpgrade.Length));
      PrintOnce(Operation + ": " + percent + "%", false, force ? 0f : 2f);
    }
  }
}

