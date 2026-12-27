namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// Files Steam keeps for the player and brings along to their other computers, such as saves
/// </summary>
/// <remarks>
/// The files are on this computer, so every call is answered right away. Steam sends them to the cloud when the game ends and
/// gets newer ones before it starts. The space has to be set up on the Steamworks site first. Without Steam reads are empty
/// and everything else returns false, so a game that also runs without Steam needs its own files as well. Do not use names that
/// differ only in upper and lower case, Steam can take them for the same file.
/// </remarks>
public interface ISteamCloud
{
  /// <summary>
  /// If files go to the cloud, false when the player turned Steam Cloud off. Files can still be used then, but stay on this
  /// computer
  /// </summary>
  bool IsEnabled { get; }

  /// <summary>
  /// Writes a file, replacing the one there is
  /// </summary>
  /// <param name="name">The file's name, folders are separated by /</param>
  /// <param name="data">What to write</param>
  /// <returns>Will return false if nothing was written: there is no space, Steam does not accept the name, or the data is
  /// empty</returns>
  bool Write(string name, byte[] data);

  /// <summary>
  /// Writes a text file as UTF-8, replacing the one there is
  /// </summary>
  /// <param name="name">The file's name, folders are separated by /</param>
  /// <param name="text">What to write</param>
  /// <returns>Will return false if nothing was written, see <see cref="Write"/></returns>
  bool WriteText(string name, string text);

  /// <summary>
  /// Reads a file
  /// </summary>
  /// <param name="name">The file's name</param>
  /// <returns>Will return what is in it, null if there is no such file or it could not be read</returns>
  byte[]? Read(string name);

  /// <summary>
  /// Reads a text file written by <see cref="WriteText"/>
  /// </summary>
  /// <param name="name">The file's name</param>
  /// <returns>Will return the text, null if there is no such file or it could not be read</returns>
  string? ReadText(string name);

  /// <summary>
  /// If there is a file
  /// </summary>
  /// <param name="name">The file's name</param>
  /// <returns>Will return true if the file is there</returns>
  bool Exists(string name);

  /// <summary>
  /// Deletes a file here and in the cloud, so on the player's other computers too. Cannot be undone
  /// </summary>
  /// <param name="name">The file's name</param>
  /// <returns>Will return false if there was no such file or it could not be deleted</returns>
  bool Delete(string name);

  /// <summary>
  /// Lists every file of the game
  /// </summary>
  /// <returns>Will return the files, empty without Steam</returns>
  IReadOnlyList<SteamCloudFile> GetFiles();

  /// <summary>
  /// Reads how much space there is
  /// </summary>
  /// <returns>Will return the space, all 0 without Steam</returns>
  SteamCloudQuota GetQuota();
}
