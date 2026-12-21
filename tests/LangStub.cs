namespace CasinoHeist
{
    // The rule tests run outside the game: always English.
    internal static class Lang
    {
        public static bool French => false;
        public static string T(string en, string fr) => en;
    }
}
