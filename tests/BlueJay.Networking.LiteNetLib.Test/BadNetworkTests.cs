namespace BlueJay.Networking.Test;

// The same tests again, while one in ten packets is lost and half of them arrive late and out of order

public class BadNetworkJoiningTests : JoiningTests
{
  private protected override NetworkWorld NewWorld() => new(new TestNetwork(isBad: true));
}

public class BadNetworkMessageTests : MessageTests
{
  private protected override NetworkWorld NewWorld() => new(new TestNetwork(isBad: true));
}

public class BadNetworkBrokenPacketTests : BrokenPacketTests
{
  private protected override NetworkWorld NewWorld() => new(new TestNetwork(isBad: true));
}

public class BadNetworkLeavingTests : LeavingTests
{
  private protected override NetworkWorld NewWorld() => new(new TestNetwork(isBad: true));
}

public class BadNetworkHostChangeTests : HostChangeTests
{
  private protected override NetworkWorld NewWorld() => new(new TestNetwork(isBad: true));
}
