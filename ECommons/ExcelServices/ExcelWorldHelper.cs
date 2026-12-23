using ECommons.DalamudServices;
using Lumina.Excel.Sheets;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using static FFXIVClientStructs.FFXIV.Client.UI.Misc.DataCenterHelper;

namespace ECommons.ExcelServices;
#nullable disable

public static class ExcelWorldHelper
{
    [Obsolete("Please use Get")]
    public static World? GetWorldByName(string name) => Get(name);

    private static Dictionary<string, World?> NameCache = [];

    public static bool IsPublic(this World w)
    {
        if(w.IsPublic) return true;
        if(Svc.ClientState.ClientLanguage >= (Dalamud.Game.ClientLanguage)4)
        {
            //TODO: somehow differentiate CN, KR, TW
            //104	豆豆柴	8	104	5	False
#pragma warning disable RS0030
            // KR case
            if(w.RowId > 2000 && w.UserType.Equals(201))
            {
                var internalName = w.InternalName.ToString();
                return internalName.StartsWith("Kr") && !internalName.Equals("KrOmega");
            }
            // RowId 1200 (Amaurot / 亚马乌罗提) is an unused reserved CN world row that was never opened
            if(w.RowId > 1000 && w.RowId != 1200 && w.UserType.Equals(101)) return true;
            //.EqualsAny<uint>(1180, 1183, 1186, 1192, 1200, 1201)
#pragma warning restore RS0030
        }
        return false;//w.RowId.EqualsAny<uint>(408, 409, 410, 411, 415);
    }

    public static World? Get(string name, bool onlyPublic = false)
    {
        if(name == null) return null;
        if(NameCache.TryGetValue(name, out var world)) return world;
        if(Svc.Data.GetExcelSheet<World>().OrderBy(x => !x.RowId.EqualsAny<uint>(1180, 1183, 1186, 1192, 1200, 1201)).TryGetFirst(x => x.Name.ToString().EqualsIgnoreCase(name) && (!onlyPublic || x.GetRegion().EqualsAny(Enum.GetValues<Region>())), out var result))
        {
            NameCache[name] = result;
            return result;
        }
        return null;
    }

    public static World? Get(uint id, bool onlyPublic = false)
    {
        var result = Svc.Data.GetExcelSheet<World>().GetRowOrDefault(id);
        if(result != null && (!onlyPublic || result.Value.GetRegion().EqualsAny(Enum.GetValues<Region>().Select(z => z))))
        {
            return result;
        }
        return null;
    }

    [Obsolete("Please use TryGet")]
    public static bool TryGetWorldByName(string name, out World result) => TryGet(name, out result);

    public static bool TryGet(string name, out World result)
    {
        var r = Get(name);
        result = r ?? default;
        return r != null;
    }

    public static bool TryGet(uint id, out World result)
    {
        var r = Get(id);
        result = r ?? default;
        return r != null;
    }

    public static World[] GetPublicWorlds(Region? region = null)
    {
        return Svc.Data.GetExcelSheet<World>().Where(x => x.IsPublic() && (region == null || x.GetRegion() == region.Value)).ToArray();
    }
    public static World[] GetVisualPublicWorlds(Region? region = null)
    {
        return GetPublicWorlds(region);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="dataCenter">0 - all data centers</param>
    /// <returns></returns>
    public static World[] GetPublicWorlds(uint dataCenter)
    {
        return Svc.Data.GetExcelSheet<World>().Where(x => x.IsPublic() && (dataCenter == 0 || x.DataCenter.RowId == dataCenter)).ToArray();
    }

    public static World[] GetVisualPublicWorlds(uint dataCenter)
    {
        return Svc.Data.GetExcelSheet<World>().Where(x => x.IsPublic() && (dataCenter == 0 || x.Unknown0 == dataCenter)).ToArray();
    }

    public static WorldDCGroupType[] GetDataCenters(Region? region = null, bool checkForPublicWorlds = false)
    {
        return Svc.Data.GetExcelSheet<WorldDCGroupType>().Where(x => (region == null || (Region)x.Region.RowId == region.Value) && (!checkForPublicWorlds || GetPublicWorlds(x.RowId).Length > 0)).ToArray();
    }

    public static WorldDCGroupType[] GetVisualDataCenters(Region? region = null, bool checkForPublicWorlds = false)
    {
        return Svc.Data.GetExcelSheet<WorldDCGroupType>().Where(x => (region == null || (Region)x.Region.RowId == region.Value) && (!checkForPublicWorlds || GetVisualPublicWorlds(x.RowId).Length > 0)).ToArray();
    }

    public static WorldDCGroupType[] GetDataCenters(System.Collections.Generic.IEnumerable<Region> regions, bool checkForPublicWorlds = false)
    {
        return Svc.Data.GetExcelSheet<WorldDCGroupType>().Where(x => regions.Contains((Region)x.Region.RowId) && (!checkForPublicWorlds || GetPublicWorlds(x.RowId).Length > 0)).ToArray();
    }

    [Obsolete("Please use Get")]
    public static World? GetWorldById(uint id) => Get(id);
    public static World? Get(uint id)
    {
        return Svc.Data.GetExcelSheet<World>().GetRowOrDefault(id);
    }
    public static World? Get(int id) => Get((uint)id);

    [Obsolete("Please use GetName")]
    public static string GetWorldNameById(uint id) => GetName(id);
    [OverloadResolutionPriority(0)]
    public static string GetName(int id) => GetName((uint)id, false);
    [OverloadResolutionPriority(1)]
    public static string GetName(uint id) => GetName((uint)id, false);
    [OverloadResolutionPriority(0)]
    public static string GetName(int id, bool includeId) => GetName((uint)id, includeId);
    [OverloadResolutionPriority(1)]
    public static string GetName(uint id, bool includeId)
    {
        return Get(id)?.Name.ToString() + (includeId?$"#{id}":"");
    }

    [Obsolete("Please use Get")]
    public static World? GetPublicWorldById(uint id) => Get(id, true);

    [Obsolete("Please use GetName")]
    public static string GetPublicWorldNameById(uint id) => Get(id, true)?.Name.ToString();

    [Obfuscation(Exclude = true)]
    public enum Region
    {
        JP = 1,
        NA = 2,
        EU = 3,
        OC = 4,
    }

    public static Region GetRegion(this World world)
    {
        var dc = world.DataCenter;
        var dcg = Svc.Data.GetExcelSheet<WorldDCGroupType>().GetRowOrDefault(dc.Value.RowId);
        if(dcg == null) return 0;
        return (Region)dcg.Value.Region.RowId;
    }
}
