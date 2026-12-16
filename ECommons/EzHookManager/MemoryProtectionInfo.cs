using ECommons;
using System.Collections.Generic;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.Windows.MEM;
using static TerraFX.Interop.Windows.PAGE;
using static TerraFX.Interop.Windows.Windows;

namespace ECommons.EzHookManager;

public static unsafe class MemoryProtectionInfo
{
    private static readonly uint Modifiers = PAGE_GUARD | PAGE_NOCACHE | PAGE_WRITECOMBINE;

    public readonly record struct MemoryRegionFlags(nuint BaseAddress, nuint RegionSize, string State, string BaseProtection, bool IsReadable, bool IsWritable, bool IsExecutable, bool HasGuard, bool HasNoCache, bool HasWriteCombine, bool IsCommitted, uint Protect)
    {
        public List<string> ActiveFlags => MakeFlagList(Protect & ~Modifiers, HasGuard, HasNoCache, HasWriteCombine);

        public override string ToString()
        {
            return $"""
                Base address : 0x{BaseAddress:X}
                Region size  : {RegionSize} bytes
                State        : {State}
                Protection   : {BaseProtection}
                Readable     : {IsReadable}
                Writable     : {IsWritable}
                Executable   : {IsExecutable}
                Guard        : {HasGuard}
                Active flags : {ActiveFlags.Print()}
                """;
        }
    }

    public static MemoryRegionFlags? QueryRegionFlags(void* address)
    {
        MEMORY_BASIC_INFORMATION mbi = new();
        var result = VirtualQuery(address, &mbi, (nuint)sizeof(MEMORY_BASIC_INFORMATION));

        if(result == nuint.Zero)
        {
            return null;
        }

        var baseProtect = mbi.Protect & ~Modifiers;

        var readable = IsReadable(baseProtect);
        var writable = IsWritable(baseProtect);
        var executable = IsExecutable(baseProtect);
        var guard = (mbi.Protect & PAGE_GUARD) != 0;
        var noCache = (mbi.Protect & PAGE_NOCACHE) != 0;
        var writeComb = (mbi.Protect & PAGE_WRITECOMBINE) != 0;
        var committed = mbi.State == MEM_COMMIT;

        return new MemoryRegionFlags((nuint)mbi.BaseAddress, mbi.RegionSize, GetStateString(mbi.State), GetProtectionString(baseProtect), readable, writable, executable, guard, noCache, writeComb, committed, mbi.Protect);
    }

    private static bool IsReadable(uint p)
    {
        return (p & (PAGE_READONLY | PAGE_READWRITE | PAGE_WRITECOPY | PAGE_EXECUTE_READ | PAGE_EXECUTE_READWRITE | PAGE_EXECUTE_WRITECOPY)) != 0;
    }

    private static bool IsWritable(uint p)
    {
        return (p & (PAGE_READWRITE | PAGE_WRITECOPY | PAGE_EXECUTE_READWRITE | PAGE_EXECUTE_WRITECOPY)) != 0;
    }

    private static bool IsExecutable(uint p)
    {
        return (p & (PAGE_EXECUTE | PAGE_EXECUTE_READ | PAGE_EXECUTE_READWRITE | PAGE_EXECUTE_WRITECOPY)) != 0;
    }

    private static string GetProtectionString(uint p)
    {
        return p switch
        {
            PAGE_NOACCESS => nameof(PAGE_NOACCESS),
            PAGE_READONLY => nameof(PAGE_READONLY),
            PAGE_READWRITE => nameof(PAGE_READWRITE),
            PAGE_WRITECOPY => nameof(PAGE_WRITECOPY),
            PAGE_EXECUTE => nameof(PAGE_EXECUTE),
            PAGE_EXECUTE_READ => nameof(PAGE_EXECUTE_READ),
            PAGE_EXECUTE_READWRITE => nameof(PAGE_EXECUTE_READWRITE),
            PAGE_EXECUTE_WRITECOPY => nameof(PAGE_EXECUTE_WRITECOPY),
            0 => "NONE / FREE",
            _ => $"UNKNOWN (0x{p:X})"
        };
    }

    private static string GetStateString(uint s)
    {
        return s switch
        {
            MEM_COMMIT => nameof(MEM_COMMIT),
            MEM_RESERVE => nameof(MEM_RESERVE),
            MEM_FREE => nameof(MEM_FREE),
            _ => $"UNKNOWN (0x{s:X})"
        };
    }

    private static List<string> MakeFlagList(uint baseProtect, bool guard, bool noCache, bool writeCombine)
    {
        var list = new List<string>();
        if(baseProtect != 0)
        {
            list.Add(GetProtectionString(baseProtect));
        }

        if(guard)
        {
            list.Add(nameof(PAGE_GUARD));
        }

        if(noCache)
        {
            list.Add(nameof(PAGE_NOCACHE));
        }

        if(writeCombine)
        {
            list.Add(nameof(PAGE_WRITECOMBINE));
        }

        return list;
    }
}
