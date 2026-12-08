using System;
using GHIElectronics.TinyCLR.Devices.I2c;

namespace HomeLabsOne.TinyCLR.Drivers.Rtc
{
	/// <summary>
	/// Provides access to an RV-3028-C7 real-time clock over I²C.
	/// </summary>
	/// <remarks>Supports reading and setting calendar time and Unix time, configuring alarms, and reading or
	/// clearing status flags. Dispose the instance to release its I²C device.</remarks>
	public sealed partial class Rv3028c7 : IDisposable
	{
		public const int DefaultAddress = 0x52;
		private readonly I2cDevice device;
		private bool disposed;

		/// <summary>
		/// Initializes a new instance of the <see cref="Rv3028c7"/> class.
		/// </summary>
		/// <param name="controller">The I²C controller used to connect to the device.</param>
		/// <param name="address">The device's seven-bit I²C address. Defaults to <see cref="DefaultAddress"/>.</param>
		/// <param name="busSpeed">The I²C bus speed in hertz. Defaults to 100,000 Hz.</param>
		/// <exception cref="ArgumentNullException">The <paramref name="controller"/> is <see langword="null"/>.</exception>
		public Rv3028c7( I2cController controller, int address = DefaultAddress, uint busSpeed = 100_000U )
		{
			if( controller == null )
			{
				throw new ArgumentNullException( nameof( controller ) );
			}

			this.device = controller.GetDevice(
				new I2cConnectionSettings( address, I2cMode.Master, I2cAddressFormat.SevenBit, busSpeed ) );
		}
		
		/// <summary>
		/// Gets the 7-bit I2C address of the RTC.
		/// </summary>
		public int Address => this.device.ConnectionSettings.SlaveAddress;

		/// <summary>
		/// Gets or sets the RTC date and time. The device supports years 2000 through 2099.
		/// </summary>
		/// <remarks>Time and calendar registers are transferred in one I2C transaction. No timezone conversion is performed.</remarks>
		public DateTime Time
		{
			get
			{
				this.ThrowIfDisposed();

				bool is24HourMode = this.Is24HourMode;
				var registers = new byte[ 7 ];
				
				this.ReadRegisters( Register.Seconds, registers );

				int second = FromBcd( (byte)( registers[ 0 ] & 0x7F ) );
				int minute = FromBcd( (byte)( registers[ 1 ] & 0x7F ) );
				int hour = DecodeHour( registers[ 2 ], is24HourMode );
				int day = FromBcd( (byte)( registers[ 4 ] & 0x3F ) );
				int month = FromBcd( (byte)( registers[ 5 ] & 0x1F ) );
				int year = 2000 + FromBcd( registers[ 6 ] );

				if( second > 59 || minute > 59 || month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth( year, month ) )
				{
					throw new InvalidOperationException( "The RTC contains an invalid date or time." );
				}

				return new DateTime( year, month, day, hour, minute, second );
			}
			set
			{
				this.ThrowIfDisposed();

				if( value.Year < 2000 || value.Year > 2099 )
				{
					throw new ArgumentOutOfRangeException( nameof( value ), "The RV-3028-C7 supports years 2000 through 2099." );
				}

				bool is24HourMode = this.Is24HourMode;
				var registers = new byte[ 7 ];

				registers[ 0 ] = ToBcd( value.Second );
				registers[ 1 ] = ToBcd( value.Minute );
				registers[ 2 ] = EncodeHour( value.Hour, is24HourMode );
				registers[ 3 ] = (byte)value.DayOfWeek;
				registers[ 4 ] = ToBcd( value.Day );
				registers[ 5 ] = ToBcd( value.Month );
				registers[ 6 ] = ToBcd( value.Year - 2000 );
				
				this.WriteRegisters( Register.Seconds, registers );
			}
		}

		/// <summary>
		/// Gets or sets the RTC's unsigned 32-bit Unix time counter.
		/// </summary>
		public uint UnixTime
		{
			get
			{
				this.ThrowIfDisposed();

				var registers = new byte[ 4 ];
				
				this.ReadRegisters( Register.UnixTime0, registers );
				
				return (uint)( registers[ 0 ] | ( registers[ 1 ] << 8 ) | ( registers[ 2 ] << 16 ) | ( registers[ 3 ] << 24 ) );
			}
			set
			{
				this.ThrowIfDisposed();
				
				var registers = new byte[ 4 ];
				
				registers[ 0 ] = (byte)value;
				registers[ 1 ] = (byte)( value >> 8 );
				registers[ 2 ] = (byte)( value >> 16 );
				registers[ 3 ] = (byte)( value >> 24 );
				
				this.WriteRegisters( Register.UnixTime0, registers );
			}
		}

		/// <summary>
		/// Gets whether the RTC is currently using 24-hour mode.
		/// </summary>
		public bool Is24HourMode
		{
			get
			{
				this.ThrowIfDisposed();
				
				return ( this.ReadRegister( Register.Control2 ) & 0x02 ) == 0;
			}
		}

		/// <summary>
		/// Gets the currently set status flags.
		/// </summary>
		public StatusFlags Status
		{
			get
			{
				this.ThrowIfDisposed();
				
				return (StatusFlags)( this.ReadRegister( Register.Status ) & 0x7F );
			}
		}

		/// <summary>
		/// Clears the specified latched status flags.
		/// </summary>
		/// <param name="flags">One or more flags to clear.</param>
		public void ClearStatusFlags( StatusFlags flags )
		{
			this.ThrowIfDisposed();
			
			byte flagMask = (byte)flags;

			if( ( flagMask & 0x80 ) != 0 )
			{
				throw new ArgumentOutOfRangeException( nameof( flags ), "Only writable status flags can be cleared." );
			}

			this.WriteRegister( Register.Status, (byte)~flagMask );
		}

		/// <summary>
		/// Configures and enables an alarm for a matching minute, hour, and weekday or date.
		/// </summary>
		/// <param name="alarmTime">The hour, minute, and day to match.</param>
		/// <param name="matchWeekday">True to match the weekday; otherwise, match the day of the month.</param>
		public void SetAlarm( DateTime alarmTime, bool matchWeekday = false )
		{
			this.ThrowIfDisposed();
			
			var registers = new byte[ 3 ];
			
			registers[ 0 ] = ToBcd( alarmTime.Minute );
			registers[ 1 ] = EncodeHour( alarmTime.Hour, this.Is24HourMode );
			registers[ 1 ] |= 0x80;
			registers[ 0 ] |= 0x80;
			registers[ 2 ] = (byte)( ( matchWeekday ? (byte)alarmTime.DayOfWeek : ToBcd( alarmTime.Day ) ) | 0x80 );
			
			this.WriteRegisters( Register.MinutesAlarm, registers );
			this.UpdateRegister( Register.Control1, 0x20, matchWeekday ? (byte)0 : (byte)0x20 );
			this.ClearStatusFlags( StatusFlags.Alarm );
			this.UpdateRegister( Register.Control2, 0x08, 0x08 );
		}

		/// <summary>
		/// Disables the alarm interrupt and all alarm comparisons.
		/// </summary>
		public void DisableAlarm()
		{
			this.ThrowIfDisposed();
			this.WriteRegisters( Register.MinutesAlarm, new byte[] { 0x80, 0x80, 0x80 } );
			this.UpdateRegister( Register.Control2, 0x08, 0x00 );
		}

		/// <summary>
		/// Converts an integer to its packed binary-coded decimal (BCD) representation.
		/// </summary>
		/// <remarks>The value must be between 0 and 99.</remarks>
		/// <param name="value">The integer to convert.</param>
		/// <returns>The packed BCD representation of the integer.</returns>
		private static byte ToBcd( int value ) => (byte)( ( value / 10 << 4 ) | ( value % 10 ) );

		/// <summary>
		/// Converts a packed BCD value to its decimal equivalent.
		/// </summary>
		/// <param name="value">The packed BCD value to convert.</param>
		/// <returns>The decimal value represented by <paramref name="value"/>.</returns>
		/// <exception cref="InvalidOperationException">The value contains a BCD digit greater than 9.</exception>
		private static int FromBcd( byte value )
		{
			int ones = value & 0x0F;
			int tens = ( value >> 4 ) & 0x0F;

			if( ones > 9 || tens > 9 )
			{
				throw new InvalidOperationException( "The RTC contains an invalid BCD value." );
			}

			return tens * 10 + ones;
		}

		/// <summary>
		/// Encodes an hour value in BCD for the selected time format.
		/// </summary>
		/// <param name="hour">The hour to encode, from 0 through 23.</param>
		/// <param name="is24HourMode">true to encode the hour in 24-hour format; otherwise, encode it in 12-hour format.</param>
		/// <returns>The BCD-encoded hour. In 12-hour format, bit 5 is set for PM.</returns>
		private static byte EncodeHour( int hour, bool is24HourMode )
		{
			if( is24HourMode )
			{
				return ToBcd( hour );
			}

			int hour12 = hour % 12;
			if( hour12 == 0 )
			{
				hour12 = 12;
			}

			return (byte)( ToBcd( hour12 ) | ( hour >= 12 ? 0x20 : 0 ) );
		}

		/// <summary>
		/// Decodes an RTC hour value.
		/// </summary>
		/// <param name="value">The BCD-encoded hour value, including the 12-hour mode indicator when applicable.</param>
		/// <param name="is24HourMode">true to decode the value in 24-hour mode; otherwise, decode it in 12-hour mode.</param>
		/// <returns>The decoded hour in the range 0 through 23.</returns>
		/// <exception cref="InvalidOperationException">The encoded hour is outside the valid range for the selected mode.</exception>
		private static int DecodeHour( byte value, bool is24HourMode )
		{
			int hour = FromBcd( (byte)( value & ( is24HourMode ? 0x3F : 0x1F ) ) );

			if( is24HourMode )
			{
				if( hour > 23 )
				{
					throw new InvalidOperationException( "The RTC contains an invalid hour value." );
				}

				return hour;
			}

			if( hour < 1 || hour > 12 )
			{
				throw new InvalidOperationException( "The RTC contains an invalid 12-hour value." );
			}

			return ( hour % 12 ) + ( ( value & 0x20 ) != 0 ? 12 : 0 );
		}

		/// <summary>
		/// Reads the value of a register.
		/// </summary>
		/// <param name="register">The address of the register to read.</param>
		/// <returns>The value stored in the register.</returns>
		private byte ReadRegister( byte register )
		{
			var value = new byte[ 1 ];

			this.ReadRegisters( register, value );
			
			return value[ 0 ];
		}

		/// <summary>
		/// Reads data from the specified register into the buffer.
		/// </summary>
		/// <param name="register">The register address to read from.</param>
		/// <param name="buffer">The buffer that receives the register data.</param>
		private void ReadRegisters( byte register, byte[] buffer )
		{
			this.ThrowIfDisposed();
			this.device.WriteRead( new byte[] { register }, 0, 1, buffer, 0, buffer.Length );
		}

		/// <summary>
		/// Writes a value to a register.
		/// </summary>
		/// <param name="register">The address of the register to write.</param>
		/// <param name="value">The value to write to the register.</param>
		private void WriteRegister( byte register, byte value ) => this.WriteRegisters( register, new byte[] { value } );

		/// <summary>
		/// Writes the specified values beginning at the specified register.
		/// </summary>
		/// <param name="register">The address of the first register to write.</param>
		/// <param name="values">The values to write.</param>
		private void WriteRegisters( byte register, byte[] values )
		{
			this.ThrowIfDisposed();

			var buffer = new byte[ values.Length + 1 ];
			buffer[ 0 ] = register;
			
			Array.Copy( values, 0, buffer, 1, values.Length );
			
			this.device.Write( buffer );
		}

		/// <summary>
		/// Updates the specified register by applying a masked value.
		/// </summary>
		/// <param name="register">The address of the register to update.</param>
		/// <param name="mask">The bit mask specifying which register bits to update.</param>
		/// <param name="value">The value whose masked bits are written to the register.</param>
		private void UpdateRegister( byte register, byte mask, byte value )
		{
			byte current = this.ReadRegister( register );

			this.WriteRegister( register, (byte)( ( current & ~mask ) | ( value & mask ) ) );
		}

		/// <summary>
		/// Flags representing status conditions reported by the RV3028C7.
		/// </summary>
		/// <remarks>The values can be combined to represent multiple status conditions.</remarks>
		[Flags]
		public enum StatusFlags : byte
		{
			ClockOutput = 1 << 6,
			BackupSwitch = 1 << 5,
			TimeUpdate = 1 << 4,
			CountdownTimer = 1 << 3,
			Alarm = 1 << 2,
			Event = 1 << 1,
			PowerOnReset = 1 << 0
		}

		/// <summary>
		/// Throws when the RTC has been disposed.
		/// </summary>
		/// <exception cref="ObjectDisposedException">Thrown when the RTC has already been disposed.</exception>
		private void ThrowIfDisposed()
		{
			if( this.disposed )
			{
				throw new ObjectDisposedException( nameof( Rv3028c7 ) );
			}
		}

		/// <summary>
		/// Releases the resources used by the device.
		/// </summary>
		/// <remarks>Subsequent calls have no effect.</remarks>
		public void Dispose()
		{
			if( this.disposed )
			{
				return;
			}

			this.device.Dispose();
			this.disposed = true;
		}
	}
}
