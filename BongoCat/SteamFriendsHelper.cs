using Steamworks;

namespace BongoCat;

public class SteamFriendsHelper
{
	public static string GetFriendName(CSteamID steamID)
	{
		string friendName = SteamFriends.GetPlayerNickname(steamID);
		if (string.IsNullOrEmpty(friendName))
		{
			friendName = SteamFriends.GetFriendPersonaName(steamID);
		}
		return friendName;
	}
}
