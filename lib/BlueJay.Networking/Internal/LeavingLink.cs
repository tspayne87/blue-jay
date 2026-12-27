using BlueJay.Networking.Connectors;

namespace BlueJay.Networking.Internal;

/// <summary>
/// A link the game already left, kept until the other sides answered the goodbye. That answer means the reliable messages sent before
/// it arrived, which closing right away would lose
/// </summary>
/// <param name="link">The link, disposed when this is done</param>
/// <param name="inbox">What the link reports to</param>
/// <param name="waiting">The connections a goodbye was sent to</param>
/// <param name="deadline">When to stop waiting, a timestamp of the session's clock</param>
/// <param name="reason">What to tell connections that did not answer</param>
internal sealed class LeavingLink(INetworkLink link, NetworkInbox inbox, HashSet<int> waiting, long deadline, SessionReason reason) : IDisposable
{
  /// <summary>
  /// Handles the answers that came in
  /// </summary>
  /// <param name="now">The current timestamp</param>
  /// <returns>Will return true when there is nothing left to wait for</returns>
  public bool Update(long now)
  {
    link.Update();
    for (var count = inbox.Count; count > 0 && inbox.TryTake(out var report); --count)
    {
      switch (report.Kind)
      {
        case ReportKind.Failed:
          waiting.Clear();
          return true;

        case ReportKind.Connected:
          link.Disconnect(report.Connection, reason);
          break;

        case ReportKind.Disconnected:
          waiting.Remove(report.Connection);
          break;

        // They said goodbye at the same time
        case ReportKind.Received when report.Data is [(byte)PacketKind.Goodbye, ..]:
          link.Disconnect(report.Connection, reason);
          waiting.Remove(report.Connection);
          break;

        case ReportKind.Received:
          inbox.Release(report.Connection, report.Data!.Length);
          break;
      }
    }
    return waiting.Count == 0 || now >= deadline;
  }

  /// <summary>
  /// Closes whatever is left
  /// </summary>
  public void Dispose()
  {
    foreach (var connection in waiting)
      link.Disconnect(connection, reason);
    waiting.Clear();
    link.Dispose();
  }
}
