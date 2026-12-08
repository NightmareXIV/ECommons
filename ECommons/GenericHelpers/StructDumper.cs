using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace ECommons;

public static unsafe partial class GenericHelpers
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static string DumpStructure<T>(this T value, bool includeRaw = true) where T : unmanaged
    {
        var sb = new StringBuilder();
        DumpObject(sb, typeof(T), value, 0);

        if(includeRaw)
        {
            var raw = new ReadOnlySpan<byte>(&value, sizeof(T));
            sb.Append("raw: ").Append(Convert.ToHexString(raw)).AppendLine();
        }
        return sb.ToString();
    }

    public static string DumpStructureAt<T>(nint address, bool includeRaw = true) where T : unmanaged
    {
        return DumpStructure(*(T*)address, includeRaw);
    }

    private static void DumpObject(StringBuilder sb, Type type, object value, int indent)
    {
        string pad = new(' ', indent * 2);
        sb.Append(pad).Append(type.Name).Append(" (size ").Append(Marshal.SizeOf(type)).AppendLine(")");

        var fields = type.GetFields(Flags).Select(f => (Field: f, Offset: f.GetCustomAttribute<FieldOffsetAttribute>()?.Value)).OrderBy(x => x.Offset ?? int.MaxValue); 

        foreach(var (f, offset) in fields)
        {
            var name = f.Name.StartsWith('<') ? f.Name[1..f.Name.IndexOf('>')] : f.Name;
            var offs = offset is int o ? $"+0x{o:X2} " : "";
            var raw = f.GetValue(value);
            Type ft = f.FieldType;

            var fAttr = f.GetCustomAttribute<FixedBufferAttribute>();
            if(fAttr != null)
            {
                sb.Append(pad).Append("  ").Append(offs).Append(name).Append($" ({fAttr.ElementType.Name}[{fAttr.Length}]) = ").AppendLine(FormatFixed(raw!, fAttr.ElementType, fAttr.Length));
            }
            else if(ft.IsValueType && !ft.IsPrimitive && !ft.IsEnum && ft.Namespace != "System.Numerics" && ft != typeof(nint) && ft != typeof(nuint))
            {
                sb.Append(pad).Append("  ").Append(offs).Append(name).AppendLine(":");
                DumpObject(sb, ft, raw!, indent + 2);
            }
            else
            {
                sb.Append(pad).Append("  ").Append(offs).Append(name).Append(" (").Append(ft.IsPointer ? "ptr" : ft.Name).Append(") = ").AppendLine(FormatValue(raw, ft));
            }
        }
    }

    private static string FormatValue(object? v, Type t)
    {
        if(v == null)
        {
            return "null";
        }

        if(t.IsPointer)
        {
            return $"0x{(long)Pointer.Unbox(v):X}";
        }

        if(v is nint ip)
        {
            return $"0x{ip:X}";
        }

        if(v is nuint up)
        {
            return $"0x{up:X}";
        }

        return t.IsEnum? $"{v} (0x{Convert.ToUInt64(v):X})": v switch
            {
                byte or sbyte or short or ushort or int or uint or long or ulong => $"{v} (0x{Convert.ToUInt64(v is long l ? (ulong)l : v is int i ? (ulong)i : v is short s ? (ulong)s : v is sbyte sb ? (ulong)sb : v):X})",
                float f => f.ToString("R"),
                double d => d.ToString("R"),
                _ => v.ToString() ?? "null",
            };
    }

    private static string FormatFixed(object boxedBuffer, Type elem, int length)
    {
        var h = GCHandle.Alloc(boxedBuffer, GCHandleType.Pinned);
        try
        {
            var p = h.AddrOfPinnedObject();
            if(elem == typeof(byte))
            {
                var bytes = new byte[length];
                Marshal.Copy(p, bytes, 0, length);
                return BitConverter.ToString(bytes).Replace('-', ' ');
            }

            var size = Marshal.SizeOf(elem);
            var parts = new string[length];
            for(var i = 0; i < length; i++)
            {
                parts[i] = FormatValue(Marshal.PtrToStructure(p + (i * size), elem), elem);
            }

            return "[" + string.Join(", ", parts) + "]";
        }
        finally 
        { 
            h.Free(); 
        }
    }
}
