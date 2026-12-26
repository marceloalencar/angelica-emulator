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
using System.Security.Cryptography;
using System.Text;
using AngelEmu.Persistence;

namespace AngelEmu.Server;

/// <summary>AngelEmu.Server create-account &lt;name&gt; [password]</summary>
internal static class CreateAccountCommand
{
    public const string Name = "create-account";
    public const string Usage = "Usage: AngelEmu.Server " + Name + " <name> [password]";

    private const int MaxNameLength = 32;

    /// <returns>The process exit code.</returns>
    public static int Run(string[] args, string databasePath)
    {
        if (args.Length < 1 || args.Length > 2)
            return Fail(Usage);

        string name = args[0];
        // The login packet carries the name as ASCII.
        if (name.Length == 0 || name.Length > MaxNameLength || !name.All(char.IsAsciiLetterOrDigit))
            return Fail("The name must have 1 to " + MaxNameLength + " letters or digits, without accents.");

        string? password = args.Length == 2 ? args[1] : ReadPassword();
        if (string.IsNullOrEmpty(password) || !password.All(c => c > ' ' && c <= '~'))
            return Fail("The password cannot be empty or have spaces or accents.");

        // The client sends the SHA-256 of the password.
        byte[] hash = SHA256.HashData(Encoding.ASCII.GetBytes(password));
        using AccountStore accounts = new(databasePath);
        if (!accounts.TryCreate(name, hash))
            return Fail("Account \"" + name + "\" already exists.");

        Console.WriteLine("Account \"{0}\" created.", name);
        return 0;
    }

    private static string? ReadPassword()
    {
        if (Console.IsInputRedirected)
            return Console.ReadLine();

        Console.Write("Password: ");
        StringBuilder password = new StringBuilder();
        ConsoleKeyInfo key;
        while ((key = Console.ReadKey(true)).Key != ConsoleKey.Enter)
        {
            if (key.Key == ConsoleKey.Backspace)
                password.Length = Math.Max(0, password.Length - 1);
            else if (key.KeyChar != '\0')
                password.Append(key.KeyChar);
        }
        Console.WriteLine();
        return password.ToString();
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}
