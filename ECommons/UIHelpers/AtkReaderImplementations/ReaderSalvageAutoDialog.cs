using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ECommons.UIHelpers.AtkReaderImplementations;

public unsafe class ReaderSalvageAutoDialog(AtkUnitBase* Addon) : AtkReader(Addon)
{
    public string DesynthItemName => ReadSeString(7)?.TextValue ?? string.Empty;
    public string Progress => ReadString(8) ?? string.Empty;
    public string DesynthJob => ReadString(10) ?? string.Empty;
    public string DesynthSkill => ReadString(11) ?? string.Empty;
    public bool Salvaging => ReadBool(27) ?? false;
}
