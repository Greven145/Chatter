using FluentAssertions;
using System;
using System.Collections.Generic;
using System.Text;
using Xunit;

namespace Chatter.MessageBrokers.Tests.UsingJsonBodyConverter
{
    public class WhenConvertingObjectToBytes : Testing.Core.Context
    {
        private readonly JsonBodyConverter _sut = new JsonBodyConverter();

        private class BodyPoco
        {
            public string Name { get; set; }
            public string Filler { get; set; }
        }

        public static IEnumerable<object[]> Bodies() => new[]
        {
            new object[] { new BodyPoco { Name = "+<>&'/\"\\éü\U0001F600\n\t\r\0\u001f", Filler = new string('x', 1024) } },
            new object[] { null },
            new object[] { DayOfWeek.Friday },
        };

        [Theory]
        [MemberData(nameof(Bodies))]
        public void MustEmitTheUtf8BytesOfStringify(object body)
            => _sut.Convert(body).Should().Equal(Encoding.UTF8.GetBytes(_sut.Stringify(body)));
    }
}
