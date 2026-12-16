using System.Collections.Generic;
using System.Linq;
using Service;

namespace UpgradeWorld;

public class IdParameters : FiltererParameters
{
  private readonly List<string> Include = [];
  public readonly List<string> Ignore = [];
  public HashSet<string> VegIds() => VegetationOperation.GetIds(Include, Ignore);
  public HashSet<string> Ids() => [.. Include];
  public bool RequireId;
  public bool Validate;
  public IdParameters(FiltererParameters pars) : base(pars)
  {
  }
  public IdParameters(Terminal.ConsoleEventArgs args, bool requireId, bool validate) : base(args)
  {
    RequireId = requireId;
    Validate = validate;
    foreach (var par in Unhandled.ToList())
    {
      var split = par.Split('=');
      var name = split[0];
      if (name == "id" && split.Length > 1)
        Include = [.. split[1].Split(',')];
      else if (name == "ignore" && split.Length > 1)
        Ignore = [.. split[1].Split(',')];
      else continue;
      Unhandled.Remove(par);
    }
  }
  public override bool Valid(Terminal terminal)
  {
    Include.AddRange(Unhandled.SelectMany(kvp => Parse.Split(kvp)));
    Unhandled.Clear();
    if (!base.Valid(terminal)) return false;
    if (RequireId && Include.Count() == 0)
    {
      Helper.Print(terminal, "Error: Missing ids.");
      return false;
    }
    // Direct hashes are not validated so that they can be used to target missing prefabs.
    var invalidIds = Include.Where(id => !id.Contains("*") && !int.TryParse(id, out _) && ZNetScene.instance.GetPrefab(id) == null);
    if (Validate && invalidIds.Count() > 0)
    {
      Helper.Print(terminal, $"Error: Entity id {string.Join(", ", invalidIds)} not recognized.");
      return false;
    }
    var invalidIgnores = Ignore.Where(id => !id.Contains("*") && !int.TryParse(id, out _) && ZNetScene.instance.GetPrefab(id) == null);
    if (Validate && invalidIgnores.Count() > 0)
    {
      Helper.Print(terminal, $"Error: Entity id {string.Join(", ", invalidIgnores)} not recognized.");
      return false;
    }
    return true;
  }
  public IdParameters(Terminal.ConsoleEventArgs args) : base(args)
  {
  }
}
