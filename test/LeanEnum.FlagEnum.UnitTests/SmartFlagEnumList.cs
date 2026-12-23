using System;
using System.Collections.Generic;
using System.Text;
using LeanEnum.UnitTests;
using FluentAssertions;
using Xunit;

namespace LeanEnum.FlagEnum.UnitTests
{
    public class SmartFlagEnumList
    {
        [Fact]
        public void ReturnsAllDefinedSmartEnums()
        {
            var result = SmartFlagTestEnum.List;

            result.Should().BeEquivalentTo(new[] {
                SmartFlagTestEnum.Zero, 
                SmartFlagTestEnum.One,
                SmartFlagTestEnum.Two,
                SmartFlagTestEnum.Three,
                SmartFlagTestEnum.Four,
                SmartFlagTestEnum.Five, 
            });
        }
    }
}
