using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

class Program
{
	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool SetSystemTime(ref SYSTEMTIME st);

	[StructLayout(LayoutKind.Sequential)]
	private struct SYSTEMTIME
	{
		public ushort Year;
		public ushort Month;
		public ushort DayOfWeek;
		public ushort Day;
		public ushort Hour;
		public ushort Minute;
		public ushort Second;
		public ushort Milliseconds;
	}

	static void Main()
	{
		try
		{
			DateTime utcTime = GetNetworkTime();
			Console.WriteLine("Fetched UTC Time: " + utcTime.ToString("yyyy-MM-dd HH:mm:ss"));

			SYSTEMTIME st = new SYSTEMTIME
			{
				Year = (ushort)utcTime.Year,
				Month = (ushort)utcTime.Month,
				Day = (ushort)utcTime.Day,
				Hour = (ushort)utcTime.Hour,
				Minute = (ushort)utcTime.Minute,
				Second = (ushort)utcTime.Second,
				Milliseconds = (ushort)utcTime.Millisecond
			};

			if (SetSystemTime(ref st))
			{
				Console.WriteLine("System time updated successfully.");
			}
			else
			{
				Console.WriteLine("Failed to update system time. Run as Administrator.");
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error: " + ex.Message);
		}
	}

	static DateTime GetNetworkTime()
	{
		const string ntpServer = "time.windows.com";
		byte[] ntpData = new byte[48];
		ntpData[0] = 0x1B;

		var addresses = Dns.GetHostEntry(ntpServer).AddressList;
		var ipEndPoint = new IPEndPoint(addresses[0], 123);

		using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
		{
			socket.Connect(ipEndPoint);
			socket.Send(ntpData);
			socket.ReceiveTimeout = 3000;
			socket.Receive(ntpData);
		}

		const byte serverReplyTime = 40;
		ulong intPart = BitConverter.ToUInt32(ntpData, serverReplyTime);
		ulong fractPart = BitConverter.ToUInt32(ntpData, serverReplyTime + 4);

		intPart = SwapEndianness(intPart);
		fractPart = SwapEndianness(fractPart);

		var milliseconds = (intPart * 1000) + ((fractPart * 1000) / 0x100000000L);
		var networkDateTime = (new DateTime(1900, 1, 1)).AddMilliseconds((long)milliseconds);

		return networkDateTime;
	}

	static uint SwapEndianness(ulong x)
	{
		return (uint)(((x & 0x000000ff) << 24) +
					  ((x & 0x0000ff00) << 8) +
					  ((x & 0x00ff0000) >> 8) +
					  ((x & 0xff000000) >> 24));
	}
}