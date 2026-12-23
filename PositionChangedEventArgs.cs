using System;

public class PositionChangedEventArgs : EventArgs
{
	private int _position;

	public int newPosition => _position;

	public PositionChangedEventArgs(int num)
	{
		_position = num;
	}
}
