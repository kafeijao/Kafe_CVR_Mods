using MelonLoader;

namespace Kafe.PersistentConsole;

public static class ModConfig
{
    private static MelonPreferences_Category _melonCategory;
    internal static MelonPreferences_Entry<float> MeCheckIntervalSeconds;
    internal static MelonPreferences_Entry<bool> MeHasSavedPlacement;
    internal static MelonPreferences_Entry<int> MeX;
    internal static MelonPreferences_Entry<int> MeY;
    internal static MelonPreferences_Entry<int> MeWidth;
    internal static MelonPreferences_Entry<int> MeHeight;
    internal static MelonPreferences_Entry<bool> MeMaximized;

    public static void LoadMelonPrefs()
    {
        _melonCategory = MelonPreferences.CreateCategory(nameof(PersistentConsole));

        MeCheckIntervalSeconds = _melonCategory.CreateEntry("CheckIntervalSeconds", 1f,
            description: "How many seconds to wait between checks of the console position and size.");

        // The placement entries are filled in by the plugin, so they're hidden from mod settings menus
        MeHasSavedPlacement = _melonCategory.CreateEntry("HasSavedPlacement", false,
            display_name: "Has Saved Placement",
            description: "Whether the console position was saved yet. Set to false to stop restoring it.",
            is_hidden: true);

        MeX = _melonCategory.CreateEntry("X", 0, description: "Console left edge in pixels.", is_hidden: true);
        MeY = _melonCategory.CreateEntry("Y", 0, description: "Console top edge in pixels.", is_hidden: true);
        MeWidth = _melonCategory.CreateEntry("Width", 0, description: "Console width in pixels.", is_hidden: true);
        MeHeight = _melonCategory.CreateEntry("Height", 0, description: "Console height in pixels.", is_hidden: true);
        MeMaximized = _melonCategory.CreateEntry("Maximized", false, description: "Whether the console is maximized.", is_hidden: true);
    }

    public static void SavePlacement(int x, int y, int width, int height, bool maximized)
    {
        if (MeHasSavedPlacement.Value
            && MeX.Value == x
            && MeY.Value == y
            && MeWidth.Value == width
            && MeHeight.Value == height
            && MeMaximized.Value == maximized) return;

        MeX.Value = x;
        MeY.Value = y;
        MeWidth.Value = width;
        MeHeight.Value = height;
        MeMaximized.Value = maximized;
        MeHasSavedPlacement.Value = true;

        _melonCategory.SaveToFile(false);
    }
}
