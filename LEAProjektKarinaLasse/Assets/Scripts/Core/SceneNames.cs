// =====================================
// SZENENNAMEN AN EINER STELLE
// =====================================
// Alle Szenen aus den Build Settings. Im Code immer diese Konstanten
// benutzen statt den Namen einzutippen, z. B.
//   SceneLoader.Load(SceneNames.Supermarket);
// Wird eine Szene umbenannt, muss nur diese Datei angepasst werden.
// Inspector-Felder (nextScene, sceneName ...) bleiben strings, damit sie
// in der Szene frei einstellbar sind; ihr Startwert kommt von hier.
// Beim Oeffnen des Editors prueft SceneNamesCheck, ob alle Namen in den
// Build Settings stehen.

/// <summary>Namen aller Szenen aus den Build Settings.</summary>
public static class SceneNames
{
    /// <summary>Hauptmenue.</summary>
    public const string Menu = "MenueScene";

    /// <summary>Story 1: Cassys Haus (Start auf der Couch).</summary>
    public const string House = "HouseScene";

    /// <summary>Story 1: Supermarkt.</summary>
    public const string Supermarket = "SupermarketScene";

    /// <summary>Story 1: Cassys Haus nach dem Supermarkt (die zwei Enden).</summary>
    public const string HouseAfterMarket = "HouseSceneAfterMarket";

    /// <summary>Story 2: Jacobs Haus.</summary>
    public const string Story2House = "Story2HouseScene";

    /// <summary>Story 2: Tankstelle.</summary>
    public const string GasStation = "GasStationScene";

    /// <summary>Story 2: Watchtower.</summary>
    public const string Watchtower = "WatchtowerScene";
}
