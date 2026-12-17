using System.Collections.Generic;
using System.Linq;

namespace UpgradeWorld;
/// <summary>Counts locations and returns totals for each location type.</summary>
public class CountLocations : EntityOperation
{
  public CountLocations(Terminal context, HashSet<string> ids, bool log, FiltererParameters args) : base(context, args.Pin)
  {
    CountPositions(ids, log, args);
  }
  private void CountPositions(HashSet<string> ids, bool log, FiltererParameters args)
  {
    var (locs, skippedLocs) = args.SelectLocations(ids);
    var total = locs.Count;
    var totalSkipped = skippedLocs.Count;
    var counts = locs.GroupBy(loc => Helper.LocationName(loc.m_location)).ToDictionary(group => group.Key, group => group.Count());
    var skippedCounts = skippedLocs.GroupBy(loc => Helper.LocationName(loc.m_location)).ToDictionary(group => group.Key, group => group.Count());
    foreach (var loc in locs) AddPin(loc.m_position);
    foreach (var name in skippedCounts.Keys)
      if (!counts.ContainsKey(name)) counts[name] = 0;
    var linq = counts.OrderBy(kvp => kvp.Key).Select(kvp => $"{kvp.Key}: {kvp.Value}{SkippedText(skippedCounts.TryGetValue(kvp.Key, out var count) ? count : 0)}");
    var explored = args.Explored.HasValue ? " in " + FiltererParameters.ZonesText(args.Explored) : "";
    var skipped = SkippedText(totalSkipped);
    string[] texts = [$"Total: {total}{explored}{skipped}", .. linq];
    if (log) LogResult(texts);
    else Print(texts, false);
    PrintPins();
  }
  private static string SkippedText(int skipped) => skipped > 0 ? $" ({skipped} skipped by having a player base)" : "";
}
