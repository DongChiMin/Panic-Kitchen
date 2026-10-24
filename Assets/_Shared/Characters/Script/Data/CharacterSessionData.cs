namespace DongChiMin.Shared
{
    // Local character preview only. The host roster and player NetworkVariable hold shared state.
    public static class CharacterSessionData
    {
        public static int LocalCharacterIndex { get; set; } = 0;

        public static void Clear()
        {
            LocalCharacterIndex = 0;
        }
    }
}
