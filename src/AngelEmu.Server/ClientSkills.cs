// AngelEmu - Perfect World Server Emulator
// Copyright (C) 2018  Marcelo Alencar
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, version 3 of the License.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.
using System.Globalization;
using System.Runtime.InteropServices;
using AngelEmu.Network;

namespace AngelEmu.Server;

/// <summary>
/// The skills, whose numbers are not in the client's data files but in its library
/// elementskill_64.dll, as code. This asks it, so it only works on 64-bit Windows.
/// </summary>
public sealed class ClientSkills
{
    private const int MaxLevels = 20;

    // Of the table of virtual functions of a skill. It has 72.
    private const int VirtualFunctions = 72;

    // More than any of the supported ones has. The rest is garbage, which nobody uses.
    private const int DescriptionNumbers = 8;

    // Of the constant data of a skill, whose address is the second field of the object.
    private const int IdOffset = 0x08;
    private const int ClassOffset = 0x0C;
    private const int MaxLevelOffset = 0x28;
    private const int TypeOffset = 0x2C;

    private readonly Lock _lock = new();
    private readonly Dictionary<int, SkillInfo?> _cache = [];
    private readonly Create _create;
    private readonly GetNumber _getRequiredLevel, _getSpirit, _getMoney;
    private readonly int _mana, _cooldown, _castTime;
    private readonly GetDescription _getDescription;

    // Kept here so that they are not collected while the library has them.
    private readonly FindText _findText;
    private readonly nint _texts;

    private ClientSkills(nint library)
    {
        _create = GetFunction<Create>("?Create@ElementSkill@GNET@@SAPEAV12@IH@Z");
        _getRequiredLevel = GetFunction<GetNumber>("?GetRequiredLevel@ElementSkill@GNET@@SAHIH@Z");
        _getSpirit = GetFunction<GetNumber>("?GetRequiredSp@ElementSkill@GNET@@SAHIH@Z");
        _getMoney = GetFunction<GetNumber>("?GetRequiredMoney@ElementSkill@GNET@@SAHIH@Z");
        _mana = FindVirtual("?GetMpCost@ElementSkill@GNET@@UEAAHXZ");
        _cooldown = FindVirtual("?GetCoolingTime@ElementSkill@GNET@@UEAAHXZ");
        _castTime = FindVirtual("?GetExecuteTime@ElementSkill@GNET@@UEAAHXZ");
        _getDescription = GetFunction<GetDescription>("?GetIntroduction@ElementSkill@GNET@@SAPEB_WIHPEA_WIAEBVSkillStr@2@@Z");

        // The library asks an object of the game for the text of the description, and puts the numbers in it.
        // This one always answers with a text that has only numbers. It has a table with one virtual function.
        nint text = Marshal.StringToHGlobalUni(string.Concat(Enumerable.Repeat("%016I64x", DescriptionNumbers)));
        _findText = (_, _) => text;
        _texts = Marshal.AllocHGlobal(2 * nint.Size);
        Marshal.WriteIntPtr(_texts, _texts + nint.Size);
        Marshal.WriteIntPtr(_texts, nint.Size, Marshal.GetFunctionPointerForDelegate(_findText));
        const int anySkill = 76, anyLevel = 2;
        if (ReadDescription(anySkill, anyLevel)[0] != anyLevel)
            throw new InvalidDataException("elementskill_64.dll is of another version.");

        T GetFunction<T>(string name) => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, name));

        // Each skill replaces the function in the same place of its own table.
        int FindVirtual(string name)
        {
            nint table = NativeLibrary.GetExport(library, "??_7ElementSkill@GNET@@6B@");
            nint function = NativeLibrary.GetExport(library, name);
            int[] places = [.. Enumerable.Range(0, VirtualFunctions).Where(i => Marshal.ReadIntPtr(table, i * nint.Size) == function)];
            return places.Length == 1 ? places[0] : throw new InvalidDataException("elementskill_64.dll is of another version.");
        }
    }

    private delegate nint Create(uint id, int level);

    private delegate int GetNumber(uint id, int level);

    private delegate int GetOwnNumber(nint skill);

    private delegate nint GetDescription(uint id, int level, nint buffer, uint length, nint texts);

    private delegate nint FindText(nint texts, int number);

    /// <param name="clientPath">The same as for <see cref="ClientSignatureReader"/>.</param>
    /// <returns>Null when the library does not exist or can't be used here.</returns>
    /// <exception cref="InvalidDataException">The library is of another version.</exception>
    public static ClientSkills? Load(string clientPath)
    {
        string path = Path.GetFullPath(Path.Combine(ClientSignatureReader.FindDataFolder(clientPath), "..", "elementskill_64.dll"));
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64 || !File.Exists(path))
            return null;
        try
        {
            return new ClientSkills(NativeLibrary.Load(path));
        }
        catch (Exception e) when (e is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            throw new InvalidDataException($"elementskill_64.dll can't be used. {e.Message}");
        }
    }

    /// <returns>Null when it does not exist.</returns>
    public SkillInfo? Find(int id)
    {
        lock (_lock)
        {
            if (!_cache.TryGetValue(id, out SkillInfo? skill))
                _cache[id] = skill = Read(id);
            return skill;
        }
    }

    private SkillInfo? Read(int id)
    {
        nint first = id > 0 ? _create((uint)id, 1) : 0;
        nint data = first == 0 ? 0 : Marshal.ReadIntPtr(first, nint.Size);
        if (data == 0 || Marshal.ReadInt32(data, IdOffset) != id)
            return null;

        SkillLevel[] levels = new SkillLevel[Math.Clamp(Marshal.ReadInt32(data, MaxLevelOffset), 0, MaxLevels)];
        for (int i = 0; i < levels.Length; i++)
        {
            // Never released, but each one is created only once.
            nint skill = _create((uint)id, i + 1);
            if (skill == 0)
                return null;
            levels[i] = new SkillLevel(
                _getRequiredLevel((uint)id, i + 1), Math.Max(0, _getSpirit((uint)id, i + 1)), Math.Max(0, _getMoney((uint)id, i + 1)),
                Math.Max(0, Call(skill, _mana)), TimeSpan.FromMilliseconds(Math.Max(0, Call(skill, _cooldown))),
                TimeSpan.FromMilliseconds(Math.Max(0, Call(skill, _castTime))))
            {
                Support = SupportSkills.Contains(id) ? SupportSkills.Describe(id, ReadDescription(id, i + 1)) : null,
                Attack = AttackSkills.Contains(id) ? AttackSkills.Describe(id, ReadDescription(id, i + 1)) : null
            };
        }
        return new SkillInfo(id, Marshal.ReadInt32(data, ClassOffset), (SkillType)Marshal.ReadByte(data, TypeOffset), levels);
    }

    private SkillNumbers ReadDescription(int id, int level)
    {
        const int digits = 16;
        const int length = DescriptionNumbers * digits + 1;
        nint buffer = Marshal.AllocHGlobal(length * sizeof(char));
        try
        {
            Marshal.WriteInt16(buffer, 0);
            _getDescription((uint)id, level, buffer, length, _texts);
            string text = Marshal.PtrToStringUni(buffer) ?? "";
            if (text.Length != length - 1)
                throw new InvalidDataException("elementskill_64.dll is of another version.");
            return new SkillNumbers([.. text.Chunk(digits).Select(number => long.Parse(number, NumberStyles.HexNumber, CultureInfo.InvariantCulture))]);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static int Call(nint skill, int place)
    {
        nint function = Marshal.ReadIntPtr(Marshal.ReadIntPtr(skill), place * nint.Size);
        return Marshal.GetDelegateForFunctionPointer<GetOwnNumber>(function)(skill);
    }
}
