using BlueJay.Component.System;
using BlueJay.Core;
using BlueJay.Core.Containers;
using BlueJay.Core.Interfaces;
using BlueJay.Events;
using BlueJay.Interfaces;
using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Internal;
using BlueJay.Networking.Steam.Services;
using BlueJay.Networking.Steam.Systems;
using BlueJay.Views;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// The services of a game with two real views that use Steam, without a window
/// </summary>
internal sealed class SteamGame : IDisposable
{
  public readonly FakeSteamClient Client;
  public readonly SteamSession Session;
  public readonly ServiceProvider Root;
  public readonly FakeSteamStats Stats = new();
  public readonly FakeSteamFriends Friends = new();
  public readonly FakeSteamLeaderboards Leaderboards = new();
  public readonly FakeSteamCloud Cloud = new();
  public readonly FakeGraphicsDevice Graphics = new();

  public SteamGame(FakeSteamClient? client = null)
  {
    Client = client ?? new FakeSteamClient();
    Session = new SteamSession(new SteamOptions { AppId = 480 }, Client);
    Root = new ServiceCollection()
      .AddSingleton<IDeltaService>(new DeltaService())
      .AddBlueJayEvents()
      .AddBlueJaySystem()
      .AddBlueJay()
      .AddBlueJaySteam(Session)
      .AddSingleton<ISteamStatsApi>(Stats)
      .AddSingleton<ISteamFriendsApi>(Friends)
      .AddSingleton<ISteamCloudApi>(Cloud)
      .AddSingleton<ISteamLeaderboardsApi>(Leaderboards)
      .AddSingleton<IGraphicsDeviceContainer>(Graphics)
      .BuildServiceProvider();
  }

  /// <summary>
  /// Runs frames of the current view. Events are handled the frame after the callback that sent them
  /// </summary>
  public void Frames(int count = 2)
  {
    for (var i = 0; i < count; ++i)
      Root.GetRequiredService<IViewCollection>().Current!.Update();
  }

  public void Dispose()
  {
    Root.Dispose();
    Session.Dispose();
  }
}

/// <summary>
/// Records the Steam events that reach it
/// </summary>
public abstract class RecordingView : View
{
  public readonly List<object> Events = new();
  public int? EventThread;
  public Action? OnLeave;
  internal ISteamFriends Friends => ServiceProvider!.GetRequiredService<ISteamFriends>();
  internal ISteamLeaderboards Leaderboards => ServiceProvider!.GetRequiredService<ISteamLeaderboards>();
  internal IServiceProvider Services => ServiceProvider!;
  internal SteamRequests Requests => ServiceProvider!.GetRequiredService<SteamRequests>();

  protected override void ConfigureProvider(IServiceProvider provider)
  {
    provider.AddSystem<SteamSystem>();
    Record<SteamOverlayEvent>(provider);
    Record<SteamConnectionEvent>(provider);
    Record<SteamShutdownEvent>(provider);
    Record<SteamErrorEvent>(provider);
    Record<SteamStatsStoredEvent>(provider);
    Record<SteamAchievementStoredEvent>(provider);
    Record<SteamFriendChangedEvent>(provider);
    Record<SteamJoinRequestedEvent>(provider);
    Record<SteamAvatarLoadedEvent>(provider);
    Record<SteamLeaderboardFoundEvent>(provider);
    Record<SteamScoreUploadedEvent>(provider);
    Record<SteamLeaderboardEntriesEvent>(provider);
    Record<string>(provider);
  }

  public override void Leave() => OnLeave?.Invoke();

  /// <summary>
  /// Sends an event through the view's own queue, like a Steam service does with an answer
  /// </summary>
  public void Send(string evt) => ServiceProvider!.GetRequiredService<BlueJay.Events.Interfaces.IEventQueue>().DispatchEvent(evt);

  private void Record<T>(IServiceProvider provider) where T : notnull
    => provider.AddEventListener<T>(evt =>
    {
      Events.Add(evt);
      EventThread = Environment.CurrentManagedThreadId;
      return true;
    });
}

public class FirstView : RecordingView { }

public class SecondView : RecordingView { }
