using System;
using System.Buffers.Binary;

namespace Chatter.MessageBrokers.Sending
{
    /// <summary>
    /// A <see cref="IMessageIdGenerator{TId}"/> that generates <see cref="Guid"/> values 
    /// using a strategy suggested in Jimmy Nilsson's 
    /// <a href="http://www.informit.com/articles/article.asp?p=25862">article</a>
    /// on <a href="http://www.informit.com">informit.com</a>. 
    /// </summary>
    /// <remarks>Code source: https://github.com/nhibernate/nhibernate-core/blob/master/src/NHibernate/Id/GuidCombGenerator.cs</remarks>
    public class CombGuidIdGenerator : IMessageIdGenerator
    {
		private static readonly long BaseDateTicks = new DateTime(1900, 1, 1).Ticks;

		public Guid GenerateId(byte[] seedData = null) => GenerateComb(Guid.NewGuid(), DateTime.UtcNow);

		/// <summary>
		/// Generate a new <see cref="Guid"/> using the comb algorithm.
		/// </summary>
		internal static Guid GenerateComb(Guid random, DateTime now)
		{
			Span<byte> guid = stackalloc byte[16];
			random.TryWriteBytes(guid);

			TimeSpan days = new TimeSpan(now.Ticks - BaseDateTicks);
			TimeSpan msecs = now.TimeOfDay;

			// Low 2 bytes of the day count and low 4 bytes of the 1/300 s count, big-endian to match
			// SQL Server's uniqueidentifier sort order. SQL Server is accurate to 1/300th of a millisecond.
			BinaryPrimitives.WriteInt16BigEndian(guid[10..], (short)days.Days);
			BinaryPrimitives.WriteInt32BigEndian(guid[12..], (int)(long)(msecs.TotalMilliseconds / 3.333333));

			return new Guid(guid);
		}
    }
}
