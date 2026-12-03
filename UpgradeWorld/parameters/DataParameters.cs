using System;
using System.Collections.Generic;
using System.Linq;
using Service;

namespace UpgradeWorld;

public class DataParameters : IdParameters
{
  public Range<int>? Level;
  public List<string> Prints = [];
  public List<string> Datas = [];
  public List<string> Filters = [];
  public bool Log = false;
  public new bool RequireId;
  public List<string[]> Types = [];
  public DataParameters(FiltererParameters pars) : base(pars)
  {
  }
  public DataParameters(Terminal.ConsoleEventArgs args, bool requireId, bool validate = true) : base(args, requireId, validate)
  {
    foreach (var par in Unhandled.ToList())
    {
      var split = par.Split('=');
      var name = split[0];
      if (split.Length == 1 && name != "log") continue;
      var value = string.Join("=", split.Skip(1));
      if (name == "level")
        Level = Parse.IntRange(value);
      else if (name == "log")
        Log = true;
      else if (name == "print")
        Prints.Add(value);
      else if (name == "data")
        Datas.Add(value);
      else if (name == "filter")
        Filters.Add(value);
      else if (name == "type") Types.Add(Parse.Split(split[1]));
      else continue;
      Unhandled.Remove(par);
    }
  }
  public override IEnumerable<ZDO> FilterZdos(IEnumerable<ZDO> zdos, bool checkExcludedZones) =>
    FilterData(base.FilterZdos(zdos, checkExcludedZones), out _);

  internal IEnumerable<ZDO> FilterData(IEnumerable<ZDO> zdos, out bool includeMissing)
  {
    includeMissing = Level == null || Level.Min <= 1;
    if (Level != null)
    {
      var emptyOk = includeMissing;
      zdos = zdos.Where(zdo =>
      {
        if (!ZDOExtraData.s_ints.TryGetValue(zdo.m_uid, out var ints)) return emptyOk;
        if (!ints.TryGetValue(ZDOVars.s_level, out var value)) return emptyOk;
        return Level.Min <= value && value <= Level.Max;
      });
    }
    if (LocationIds.Count > 0)
    {
      var ids = LocationIds.Select(s => s.GetStableHashCode()).ToHashSet();
      zdos = zdos.Where(zdo => ids.Contains(zdo.m_prefab == Helper.LocationProxyHash
        ? BaseOperation.GetProxyLocationHash(zdo) : zdo.GetInt(ZDOVars.s_location)));
    }
    foreach (var filter in Filters)
    {
      var split = Parse.SplitWithEmpty(filter);
      var key = split[0];
      var value = split.Length > 1 ? split[1] : "";
      var includeEmpty = split.Length > 2 && (Parse.Boolean(split[2]) ?? false);
      if (DataHelper.IsDataType(key))
      {
        includeMissing = false;
        zdos = zdos.Where(zdo => DataHelper.HasDataOfType(zdo, key, value));
      }
      else
      {
        includeMissing &= includeEmpty && key != "*";
        zdos = zdos.Where(zdo => DataHelper.HasData(zdo, key, value, includeEmpty));
      }
    }
    return zdos;
  }


  public static readonly string[] ObjectNames = ["limit", "locations", "chance", "noEdges", "level", "filter", "type", "log", "id", "ignore"];
  public static new Dictionary<string, Func<int, List<string>?>> GetAutoComplete(params string[] names) => Filter(CreateAutoComplete(), names);
  protected static new Dictionary<string, Func<int, List<string>?>> CreateAutoComplete()
  {
    List<string> types = ["float", "id", "int", "long", "quat", "string", "vector"];
    List<string> truths = ["true", "false"];
    var autoComplete = FiltererParameters.CreateAutoComplete();
    autoComplete["level"] = index => index == 0 ? CommandWrapper.Info("level=<color=yellow>amount</color> or level=<color=yellow>min-max</color> | Levels of the creature.") : null;
    autoComplete["print"] = index =>
    {
      if (index == 0) return CommandWrapper.Info("print=<color=yellow>key</color>,type | Prints data with a given key. Use key=* to print all data.");
      if (index == 1) return types;
      return null;
    };
    autoComplete["data"] = index =>
    {
      if (index == 0) return CommandWrapper.Info("data=<color=yellow>key</color>,value,type | Sets data to a given key. Type is required for new entries. Empty value clears the key.");
      if (index == 1) return CommandWrapper.Info("data=key,<color=yellow>value</color>,type | Data value.");
      if (index == 2) return types;
      return null;
    };

    autoComplete["filter"] = index =>
    {
      if (index == 0) return CommandWrapper.Info("filter=<color=yellow>key</color>,value,includeEmpty | Filter by a data value. Use key=* to match any key. Key can also be a data type.");
      if (index == 1) return CommandWrapper.Info("filter=key,<color=yellow>value</color>,includeEmpty | Required data value.");
      if (index == 2) return truths;
      return null;
    };
    autoComplete["type"] = index => ParameterComponents;
    autoComplete["log"] = index => CommandWrapper.Flag("log", "Outputs to the log file instead of the console");
    autoComplete["id"] = index => CommandWrapper.ObjectIds();
    autoComplete["ignore"] = index => CommandWrapper.ObjectIds();
    return autoComplete;
  }


  private static List<string> parameterComponents = [];
  public static List<string> ParameterComponents
  {
    get
    {
      if (parameterComponents.Count == 0)
        parameterComponents = [.. ComponentInfo.Types.Select(t => t.Name)];
      return parameterComponents;
    }
  }
}
