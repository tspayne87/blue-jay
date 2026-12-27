using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using BlueJay.Networking.Connectors;

namespace BlueJay.Networking.Internal;

/// <summary>
/// What a <see cref="NetworkReport"/> is about
/// </summary>
internal enum ReportKind
{
  /// <summary>See <see cref="INetworkLinkEvents.Started"/></summary>
  Started,

  /// <summary>See <see cref="INetworkLinkEvents.Failed"/></summary>
  Failed,

  /// <summary>See <see cref="INetworkLinkEvents.Connected"/></summary>
  Connected,

  /// <summary>See <see cref="INetworkLinkEvents.Received"/></summary>
  Received,

  /// <summary>See <see cref="INetworkLinkEvents.Disconnected"/></summary>
  Disconnected,

  /// <summary>A reliable message did not fit, so the connection cannot go on</summary>
  Overflowed,

  /// <summary>See <see cref="INetworkLinkEvents.Error"/></summary>
  Error
}

/// <summary>
/// One thing a link reported
/// </summary>
internal readonly record struct NetworkReport(
  ReportKind Kind, int Connection = 0, SessionReason Reason = default, byte[]? Data = null, string? Address = null, Exception? Exception = null);

/// <summary>
/// Takes what one link reports, from any thread, until the game thread handles it. Limits how much each connection can leave here
/// </summary>
/// <param name="limit">The bytes that may wait for a connection that is trusted</param>
internal sealed class NetworkInbox(int limit) : INetworkLinkEvents
{
  /// <summary>
  /// The bytes that may wait for a connection that did not say hello yet, enough for that and nothing else
  /// </summary>
  private const int UntrustedLimit = 4096;

  /// <summary>
  /// Counted on top of each message, so that many tiny ones do not count as nothing
  /// </summary>
  private const int Overhead = 64;

  /// <summary>
  /// What was reported and not handled yet, in order
  /// </summary>
  private readonly ConcurrentQueue<NetworkReport> _reports = new();

  /// <summary>
  /// What is waiting for each connection the session still wants to hear from
  /// </summary>
  private readonly ConcurrentDictionary<int, Waiting> _waiting = new();

  /// <summary>
  /// How many reports are waiting
  /// </summary>
  public int Count => _reports.Count;

  /// <summary>
  /// Takes the oldest report
  /// </summary>
  public bool TryTake([MaybeNullWhen(false)] out NetworkReport report) => _reports.TryDequeue(out report);

  /// <summary>
  /// Gives a connection the full limit
  /// </summary>
  public void Trust(int connection)
  {
    if (_waiting.TryGetValue(connection, out var waiting))
      waiting.Limit = limit;
  }

  /// <summary>
  /// A message was handled, so there is room again
  /// </summary>
  public void Release(int connection, int size)
  {
    if (_waiting.TryGetValue(connection, out var waiting))
      Interlocked.Add(ref waiting.Bytes, -(size + Overhead));
  }

  /// <summary>
  /// Ignores everything else a connection sends
  /// </summary>
  public void Forget(int connection) => _waiting.TryRemove(connection, out _);

  /// <inheritdoc />
  public void Started(string address) => _reports.Enqueue(new NetworkReport(ReportKind.Started, Address: address));

  /// <inheritdoc />
  public void Failed(SessionReason reason) => _reports.Enqueue(new NetworkReport(ReportKind.Failed, Reason: reason));

  /// <inheritdoc />
  public void Connected(int connection)
  {
    _waiting[connection] = new Waiting { Limit = UntrustedLimit };
    _reports.Enqueue(new NetworkReport(ReportKind.Connected, connection));
  }

  /// <inheritdoc />
  public void Received(int connection, ReadOnlySpan<byte> data)
  {
    if (!_waiting.TryGetValue(connection, out var waiting) || waiting.Overflowed)
      return;

    // Checked before adding, so a message of any size fits when HasRoom was true
    if (Interlocked.Read(ref waiting.Bytes) >= waiting.Limit)
    {
      if (!data.IsEmpty && (data[0] & (byte)PacketKind.Unreliable) != 0)
        return;
      waiting.Overflowed = true;
      _reports.Enqueue(new NetworkReport(ReportKind.Overflowed, connection));
      return;
    }

    Interlocked.Add(ref waiting.Bytes, data.Length + Overhead);
    _reports.Enqueue(new NetworkReport(ReportKind.Received, connection, Data: data.ToArray()));
  }

  /// <inheritdoc />
  public bool HasRoom(int connection)
    => !_waiting.TryGetValue(connection, out var waiting) || Interlocked.Read(ref waiting.Bytes) < waiting.Limit;

  /// <inheritdoc />
  public void Disconnected(int connection, SessionReason reason)
    => _reports.Enqueue(new NetworkReport(ReportKind.Disconnected, connection, reason));

  /// <inheritdoc />
  public void Error(Exception exception) => _reports.Enqueue(new NetworkReport(ReportKind.Error, Exception: exception));

  /// <summary>
  /// What is waiting for one connection
  /// </summary>
  private sealed class Waiting
  {
    /// <summary>
    /// The bytes waiting, changed from any thread
    /// </summary>
    public long Bytes;

    /// <summary>
    /// The most bytes that may wait
    /// </summary>
    public volatile int Limit;

    /// <summary>
    /// If a reliable message was already refused, only used by the thread reporting
    /// </summary>
    public bool Overflowed;
  }
}
