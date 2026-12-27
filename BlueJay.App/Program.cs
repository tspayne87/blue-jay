
using BlueJay.Networking.Steam;

// Before the game, so the game is disposed first. 480 is Spacewar, Valve's test game
using var steam = SteamSession.Start(new SteamOptions { AppId = 480 });
if (steam.Status == SteamStatus.RestartRequired)
  return;

using var game = new BlueJay.Shared.BlueJayAppGame(steam);
game.Run();
