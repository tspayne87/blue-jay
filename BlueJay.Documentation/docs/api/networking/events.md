# Networking Events
A view gets these when it has the *NetworkSystem*.

| Event | Sent when | Values |
| --- | --- | --- |
| PeerStartedEvent | A session was started or joined. *Players* has everyone who is in it | *Player* |
| PeerFailedEvent | Hosting or joining did not work | *Reason* |
| PeerEndedEvent | This player is not in the session anymore, also after *Leave* | *Reason* |
| PlayerJoinedEvent | Someone else joined | *Player* |
| PlayerLeftEvent | Someone else left | *Player*, *Reason* |
| PlayerChangedEvent | A player is ready, or not anymore | *Player* |
| HostChangedEvent | Another player became the host | *OldHost*, *NewHost* |
| NetworkErrorEvent | A message could not be sent or read, or was not allowed | *Exception*, *Player* |
| SessionsFoundEvent | A search ended | *Connector*, *Sessions* |
| InviteAcceptedEvent | The player accepted an invite | *Address* |

## SessionReason
| Reason | Means |
| --- | --- |
| Left | The player left |
| Kicked | The host removed the player |
| HostLeft | The host left, and nobody took over or they could not be reached |
| Full | There is no room |
| NotJoinable | The host does not let anyone join right now. Steam gives *NotAllowed* instead |
| WrongGame | The host runs another game |
| WrongVersion | The host runs another version of the game, or of this library |
| NotAllowed | The player may not join |
| NotFound | There is no session at the address |
| TimedOut | The other side stopped answering |
| Unavailable | The connector stopped working, such as when Steam was closed |
| Error | Something else went wrong |
