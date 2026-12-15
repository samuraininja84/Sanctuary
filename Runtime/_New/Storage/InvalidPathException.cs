using System;

namespace Sanctuary.Storage
{
	public class InvalidPathException : Exception
	{
		public InvalidPathException(string message) : base(message) { }
	}
}