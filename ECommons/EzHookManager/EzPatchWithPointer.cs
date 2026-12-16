using ECommons.Logging;
using System;
using static TerraFX.Interop.Windows.PAGE;
using static TerraFX.Interop.Windows.Windows;

namespace ECommons.EzHookManager;

public unsafe class EzPatchWithPointer<T> : EzPatch, IDisposable where T : unmanaged
{
    public readonly T* PointerRaw;

    public T PointerValue
    {
        get => InitializePointer(false) ? *PointerRaw : default;
        set
        {
            if(Enabled && InitializePointer(true))
            {
                *PointerRaw = value;
            }
        }
    }

    private bool RestoreOriginal;

    private uint? OldProtect;
    private uint AppliedProtect;

    public EzPatchWithPointer(nint addr, Data patchData, nint pointerOffset, bool autoEnable = true, bool silent = false, bool restoreOriginal = false) : base(addr, patchData, autoEnable, silent)
    {
        PointerRaw = (T*)(Address + pointerOffset);
        RestoreOriginal = restoreOriginal;
    }

    public EzPatchWithPointer(string signature, nint offset, Data patchData, nint pointerOffset, bool autoEnable = true, bool silent = false, bool restoreOriginal = false) : base(signature, offset, patchData, autoEnable, silent)
    {
        PointerRaw = (T*)(Address + pointerOffset);
        RestoreOriginal = restoreOriginal;
    }

    private bool InitializePointer(bool write)
    {
        var info = MemoryProtectionInfo.QueryRegionFlags(PointerRaw).GetValueOrDefault();
        if(Disposed || Address == 0 || !info.IsCommitted || (nuint)sizeof(T) > info.RegionSize - ((nuint)PointerRaw - info.BaseAddress))
        {
            PluginLog.Error($"Invalid pointer region at 0x{(nuint)PointerRaw:X}.");
            return false;
        }
        if(write && !Silent)
        {
            PluginLog.Verbose($"Writing PointerValue at 0x{(nuint)PointerRaw:X}, address permissions: {info}");
        }
        var allowed = write ? info.IsWritable : info.IsReadable;
        if(allowed && !info.HasGuard)
        {
            return true;
        }

        var protect = info.Protect & ~(uint)PAGE_GUARD;
        if(!allowed)
        {
            var access = write ? PAGE_READWRITE : PAGE_READONLY;
            var exec = write ? PAGE_EXECUTE_READWRITE : PAGE_EXECUTE_READ;
            protect = (uint)(info.IsExecutable ? exec : access);
            protect |= info.Protect & (PAGE_NOCACHE | PAGE_WRITECOMBINE);
        }

        uint oldProtectTemp = 0;
        if(VirtualProtect(PointerRaw, (nuint)sizeof(T), protect, &oldProtectTemp) == 0)
        {
            var errorCode = GetLastError();
            PluginLog.Error($"Failed to change memory protection. Error code: {errorCode} (0x{errorCode:X})");
            return false;
        }
        OldProtect ??= oldProtectTemp;
        AppliedProtect = protect;
        return true;
    }

    public override void Dispose()
    {
        try
        {
            if(OldProtect != null && RestoreOriginal)
            {
                var currentProtect = MemoryProtectionInfo.QueryRegionFlags(PointerRaw)?.Protect;
                uint previous = 0;
                if(currentProtect != AppliedProtect)
                {
                    PluginLog.Error($"Memory protection was changed by something else. Expected: 0x{AppliedProtect:X}, Found: 0x{currentProtect:X}. Restoration cancelled.");
                }
                else if(VirtualProtect(PointerRaw, (nuint)sizeof(T), OldProtect.Value, &previous) == 0)
                {
                    var errorCode = GetLastError();
                    PluginLog.Error($"Failed to restore memory protection. Error code: {errorCode} (0x{errorCode:X})");
                }
                OldProtect = null;
            }
        }
        catch(Exception e)
        {
            e.Log();
        }
        base.Dispose();
    }
}
