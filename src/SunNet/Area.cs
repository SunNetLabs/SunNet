namespace SunNet;

/// <summary>The stages of the game. The secret courses and the bosses' arenas have numbers too: <see cref="World.KindOf"/> tells what an area is.</summary>
public enum Area
{
    /// <summary>No stage.</summary>
    None = -1,

    /// <summary>Delfino Airstrip.</summary>
    DelfinoAirstrip = 0,

    /// <summary>Delfino Plaza.</summary>
    DelfinoPlaza = 1,

    /// <summary>Bianco Hills.</summary>
    BiancoHills = 2,

    /// <summary>Ricco Harbor.</summary>
    RiccoHarbor = 3,

    /// <summary>Gelato Beach.</summary>
    GelatoBeach = 4,

    /// <summary>The beach of Pinna Park.</summary>
    PinnaBeach = 5,

    /// <summary>Sirena Beach.</summary>
    SirenaBeach = 6,

    /// <summary>Hotel Delfino, in Sirena Beach.</summary>
    HotelDelfino = 7,

    /// <summary>Pianta Village.</summary>
    PiantaVillage = 8,

    /// <summary>Noki Bay.</summary>
    NokiBay = 9,

    /// <summary>The park of Pinna Park.</summary>
    PinnaPark = 13,

    /// <summary>Casino Delfino, in Sirena Beach.</summary>
    CasinoDelfino = 14,

    /// <summary>The plaza of the title screen and the file select.</summary>
    Title = 15,

    /// <summary>The deep waters of Noki Bay.</summary>
    NokiBayDepths = 16,

    /// <summary>Corona Mountain.</summary>
    CoronaMountain = 52,
}
