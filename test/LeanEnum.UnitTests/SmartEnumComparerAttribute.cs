namespace LeanEnum.UnitTests
{
    using FluentAssertions;
    using System;
    using System.Collections.Generic;
    using Xunit;

    public class SmartEnumComparerAttribute
    {
        public class VanillaStringEnum : SmartEnum<VanillaStringEnum, string>
        {
            protected VanillaStringEnum(string name, string value) : base(name, value) { }

            public static VanillaStringEnum One = new VanillaStringEnum("One", "one");
            public static VanillaStringEnum Two = new VanillaStringEnum("Two", "two");
        }

        public class CaseInsensitiveEnum : SmartEnum<CaseInsensitiveEnum, string>
        {
            protected CaseInsensitiveEnum(string name, string value) : base(name, value) { }

            protected override IEqualityComparer<string> ValueComparer => StringComparer.InvariantCultureIgnoreCase;

            public static CaseInsensitiveEnum One = new CaseInsensitiveEnum("One", "one");
            public static CaseInsensitiveEnum Two = new CaseInsensitiveEnum("Two", "two");
        }

        public class CaseSensitiveEnum : SmartEnum<CaseSensitiveEnum, string>
        {
            protected CaseSensitiveEnum(string name, string value) : base(name, value) { }

            protected override IEqualityComparer<string> ValueComparer => StringComparer.InvariantCulture;

            public static CaseSensitiveEnum One = new CaseSensitiveEnum("One", "one");
            public static CaseSensitiveEnum Two = new CaseSensitiveEnum("Two", "two");
        }

        [Fact]
        public void VanillaStringEnum_FromValue_WhenStringDoesNotMatchCase_Throws()
        {
            //act
            Assert.Throws<SmartEnumNotFoundException>(() =>
            {
                var actual = VanillaStringEnum.FromValue("ONE");
            });
        }

        [Fact]
        public void CaseInsensitiveEnum_FromValue_WhenStringDoesNotMatchCase_ReturnsItem()
        {
            //act
            var actual = CaseInsensitiveEnum.FromValue("ONE");

            //assert
            actual.Should().Be(CaseInsensitiveEnum.One);
        }

        [Fact]
        public void CaseSensitiveEnum_FromValue_WhenStringDoesNotMatchCase_Throws()
        {
            //act
            Assert.Throws<SmartEnumNotFoundException>(() =>
            {
                var actual = CaseSensitiveEnum.FromValue("ONE");
            });
        }

        [Fact]
        public void VanillaStringEnum_FromValue_WhenStringMatchesCase_ReturnsItem()
        {
            //act
            var actual = VanillaStringEnum.FromValue("one");

            //assert
            actual.Should().Be(VanillaStringEnum.One);
        }

        [Fact]
        public void CaseInsensitiveEnum_FromValue_WhenStringMatchesCase_ReturnsItem()
        {
            //act
            var actual = CaseInsensitiveEnum.FromValue("one");

            //assert
            actual.Should().Be(CaseInsensitiveEnum.One);
        }

        [Fact]
        public void CaseSensitiveEnum_FromValue_WhenStringMatchesCase_ReturnsItem()
        {
            //act
            var actual = CaseSensitiveEnum.FromValue("one");

            //assert
            actual.Should().Be(CaseSensitiveEnum.One);
        }
    }
}
