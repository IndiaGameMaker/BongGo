using System;
using System.Runtime.InteropServices;
using System.Text;
using Steamworks;

namespace BongoCat.Multiplayer;

public static class SteamMultiplayerHelper
{
	public static EResult SendMessage(string message, SteamNetworkingIdentity playerIdentity, bool reliable, int channel = 0)
	{
		if (message.Length == 0)
		{
			return EResult.k_EResultFail;
		}
		byte[] messageBytes = Encoding.UTF8.GetBytes(message);
		IntPtr messagePtr = SteamNetworkingUtils.AllocateMessage(messageBytes.Length);
		Marshal.Copy(messageBytes, 0, messagePtr, messageBytes.Length);
		return SteamNetworkingMessages.SendMessageToUser(ref playerIdentity, messagePtr, (uint)messageBytes.Length, reliable ? 8 : 0, channel);
	}
}
