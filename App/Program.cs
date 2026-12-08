using System;
using System.Diagnostics;
using GHIElectronics.TinyCLR.Pins;
using GHIElectronics.TinyCLR.Devices.I2c;
using HomeLabsOne.TinyCLR.Drivers.Rtc;

internal class Program
{
	private static void Main()
	{
		I2cController i2cController = I2cController.FromName( FEZFeather.I2cBus.I2c1 );

		using var rv3028c7 = new Rv3028c7( i2cController, 0x52 );

		Debug.WriteLine( $"RV3028C7 I2C Address: 0x{rv3028c7.Address:X2}" );
		Debug.WriteLine( $"RV3028C7 Time: {rv3028c7.Time}" );
	}
}
