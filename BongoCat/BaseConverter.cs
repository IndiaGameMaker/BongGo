using System;
using System.Linq;
using System.Numerics;
using UnityEngine;

namespace BongoCat;

public class BaseConverter
{
	public static string EncodeToBase59(ulong number)
	{
		string encoded = string.Empty;
		while (number != 0)
		{
			encoded = "0123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz"[(int)(number % (ulong)"0123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz".Length)] + encoded;
			number /= (ulong)"0123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz".Length;
		}
		return encoded;
	}

	public static ulong DecodeFromBase59(string number)
	{
		ulong decoded = 0uL;
		if (string.IsNullOrEmpty(number))
		{
			return 0uL;
		}
		if (number.Any((char c) => !"0123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz".Contains(c)))
		{
			Debug.LogError("BaseConverter | Invalid value in " + number);
			return 0uL;
		}
		try
		{
			for (int i = 0; i < number.Length; i++)
			{
				decoded += (ulong)((long)"0123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz".IndexOf(number[i]) * (long)(ulong)BigInteger.Pow("0123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz".Length, number.Length - i - 1));
			}
			return decoded;
		}
		catch (OverflowException)
		{
			Debug.LogWarning("Value overflow in BaseConverter. Can't convert to valid long number. Returning 0.");
			return 0uL;
		}
	}
}
