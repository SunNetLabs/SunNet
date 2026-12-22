namespace SunNet;

/// <summary>A level the player added to the game.</summary>
/// <param name="Id">Its id.</param>
/// <param name="Name">Its name.</param>
/// <param name="Author">Who made it.</param>
/// <param name="Description">What it says of itself.</param>
/// <param name="Folder">Its folder.</param>
/// <param name="Shines">How many Shines it has, 0 when it does not say.</param>
/// <param name="BlueCoins">How many blue coins it has.</param>
/// <param name="ShinesFound">How many of its Shines the save file has.</param>
/// <param name="BlueCoinsFound">How many of its blue coins the save file has.</param>
public sealed record CustomLevel(
    string Id, string Name, string Author, string Description, string Folder, int Shines, int BlueCoins, int ShinesFound, int BlueCoinsFound);
