using System.Security.Cryptography;

namespace OnlineHotelBooking.Application.Services;

public static class PasswordGenerator
{
    // Letters and numbers that look alike (I, l, 1, O, 0) are left out.
    private const string Upper = "ABCDEFGHJKMNPQRSTUVWXYZ";
    private const string Lower = "abcdefghjkmnpqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "#@!?%";

    /// <summary>A random password of 12 characters that respects the password rules.</summary>
    public static string Create()
    {
        // One of each kind, then 8 of any kind, then mix them.
        char[] characters =
        [
            .. RandomNumberGenerator.GetItems<char>(Upper, 1),
            .. RandomNumberGenerator.GetItems<char>(Lower, 1),
            .. RandomNumberGenerator.GetItems<char>(Digits, 1),
            .. RandomNumberGenerator.GetItems<char>(Symbols, 1),
            .. RandomNumberGenerator.GetItems<char>(Upper + Lower + Digits, 8)
        ];
        RandomNumberGenerator.Shuffle<char>(characters);

        return new string(characters);
    }
}
