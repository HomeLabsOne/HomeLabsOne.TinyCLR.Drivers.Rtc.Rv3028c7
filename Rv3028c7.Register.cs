namespace HomeLabsOne.TinyCLR.Drivers.Rtc
{
	public sealed partial class Rv3028c7
	{
		public static class Register
		{
			public const byte Seconds = 0x00;
			public const byte Minutes = 0x01;
			public const byte Hours24 = 0x02;
			public const byte Hours12 = Hours24;
			public const byte Weekday = 0x03;
			public const byte Date = 0x04;
			public const byte Month = 0x05;
			public const byte Year = 0x06;
			public const byte MinutesAlarm = 0x07;
			public const byte HoursAlarm24 = 0x08;
			public const byte HoursAlarm12 = HoursAlarm24;
			public const byte WeekdayAlarm = 0x09;
			public const byte DateAlarm = WeekdayAlarm;
			public const byte TimerValue0 = 0x0A;
			public const byte TimerValue1 = 0x0B;
			public const byte TimerStatus0 = 0x0C;
			public const byte TimerStatus1 = 0x0D;
			public const byte Status = 0x0E;
			public const byte Control1 = 0x0F;
			public const byte Control2 = 0x10;
			public const byte GPBits = 0x11;
			public const byte ClockIntMask = 0x12;
			public const byte EventControl = 0x13;
			public const byte CountTS = 0x14;
			public const byte SecondsTS = 0x15;
			public const byte MinutesTS = 0x16;
			public const byte HoursTS24 = 0x17;
			public const byte HoursTS12 = HoursTS24;
			public const byte DateTS = 0x18;
			public const byte MonthTS = 0x19;
			public const byte YearTS = 0x1A;
			public const byte UnixTime0 = 0x1B;
			public const byte UnixTime1 = 0x1C;
			public const byte UnixTime2 = 0x1D;
			public const byte UnixTime3 = 0x1E;
			public const byte UserRAM1 = 0x1F;
			public const byte UserRAM2 = 0x20;
			public const byte Password0 = 0x21;
			public const byte Password1 = 0x22;
			public const byte Password2 = 0x23;
			public const byte Password3 = 0x24;
			public const byte EEAddress = 0x25;
			public const byte EEData = 0x26;
			public const byte EECommand = 0x27;
			public const byte ID = 0x28;
		}
	}
}
