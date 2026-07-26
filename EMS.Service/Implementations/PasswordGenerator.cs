using System.Security.Cryptography;
using EMS.Service.Interfaces;

//function to produce random password
//this function is called by the userservice when the admin creates a user
namespace EMS.Service.Services;

public class PasswordGenerator : IPasswordGenerator
{
    private const string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
    private const string Numbers = "0123456789";
    private const string SpecialCharacters = "!@#$%^&*()-_=+[]{}|;:,.<>?";

    private static readonly string AllCharacters =
        Uppercase + Lowercase + Numbers + SpecialCharacters;

    public string GenerateTemporaryPassword()
    {
        const int passwordLength = 8;

        var password = new char[passwordLength];

        // Ensure required character types
        password[0] = GetRandomCharacter(Uppercase);
        password[1] = GetRandomCharacter(Lowercase);
        password[2] = GetRandomCharacter(Numbers);
        password[3] = GetRandomCharacter(SpecialCharacters);

        // Fill remaining characters
        for (int i = 4; i < passwordLength; i++)
        {
            password[i] = GetRandomCharacter(AllCharacters);
        }

        // Shuffle to randomize positions
        Shuffle(password);

        return new string(password);
    }

    private static char GetRandomCharacter(string characters)
    {
        int index = RandomNumberGenerator.GetInt32(characters.Length);
        return characters[index];
    }

    private static void Shuffle(char[] array)
    {
        for (int i = array.Length - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (array[i], array[j]) = (array[j], array[i]);
        }
    }
}