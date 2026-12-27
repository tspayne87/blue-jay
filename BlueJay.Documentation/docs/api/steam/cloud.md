# ISteamCloud Interface
Files that Steam brings along to the player's other computers, such as saves. The files are on this computer, so every call
is answered right away and there are no events.

::: tip
Set the space and number of files on the Steamworks site first, expect writes to be refused until then.
:::

```csharp
  if (!cloud.WriteText("saves/slot1.json", json))
    ShowSaveFailed();

  var json = cloud.ReadText("saves/slot1.json");
```

## Writing
Returns false when nothing was written, such as when there is no space. The old file is kept then. Empty data is refused.
Do not use names that differ only in upper and lower case.

```csharp
    bool Write(string name, byte[] data);
    bool WriteText(string name, string text);
```

## Reading
Returns null when there is no such file.

```csharp
    byte[]? Read(string name);
    string? ReadText(string name);
    bool Exists(string name);
    IReadOnlyList<SteamCloudFile> GetFiles();
```

## Delete
Deletes the file on the player's other computers too.

```csharp
    bool Delete(string name);
```

## IsEnabled
False when the player turned Steam Cloud off. Files still work then, but stay on this computer.

## GetQuota
How much space there is, with *TotalBytes*, *AvailableBytes* and *UsedBytes*.

## Without Steam
Nothing is saved. A game that also runs without Steam needs its own save files.
