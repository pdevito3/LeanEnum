namespace LeanEnum.Dapper.UnitTests
{
    using FluentAssertions;
    using global::Dapper;
    using System;
    using System.Data;
    using System.Runtime.CompilerServices;
    using Xunit;

    [Collection(TestsThatModifySqlMapperTypeHandlers)]
    public class DapperSmartEnumTests
    {
        private const string TestsThatModifySqlMapperTypeHandlers = nameof(TestsThatModifySqlMapperTypeHandlers);

        [Fact]
        public void UsingByNameTypeHandler()
        {
            SqlMapper.HasTypeHandler(typeof(DapperEnumByName)).Should().BeFalse();

            _ = DapperEnumByName.SomeValue;

            var smartEnumNameTypeHandler = GetTypeHandler(typeof(DapperEnumByName))
                .Should().BeOfType<SmartEnumByNameTypeHandler<DapperEnumByName>>()
                .Subject;
            smartEnumNameTypeHandler.DbType.Should().Be(DbType.String);
            smartEnumNameTypeHandler.IgnoreCase.Should().BeFalse();
        }

        [Fact]
        public void UsingByValueTypeHandler()
        {
            SqlMapper.HasTypeHandler(typeof(DapperEnumByValue)).Should().BeFalse();

            _ = DapperEnumByValue.SomeValue;

            var smartEnumValueTypeHandler = GetTypeHandler(typeof(DapperEnumByValue))
                .Should().BeOfType<SmartEnumByValueTypeHandler<DapperEnumByValue>>()
                .Subject;
            smartEnumValueTypeHandler.DbType.Should().Be(DbType.Int32);
        }

        [Fact]
        public void HandlerSetsDbType()
        {
            SqlMapper.HasTypeHandler(typeof(DapperEnumWithDbType)).Should().BeFalse();

            _ = DapperEnumWithDbType.SomeValue;

            var smartEnumTypeHandler = GetTypeHandler(typeof(DapperEnumWithDbType))
                .Should().BeOfType<DapperEnumWithDbType.Handler>()
                .Subject;
            smartEnumTypeHandler.DbType.Should().Be(DbType.Int64);
        }

        [Fact]
        public void HandlerDoesNotSetDbType()
        {
            SqlMapper.HasTypeHandler(typeof(DapperEnumWithNoDbType)).Should().BeFalse();

            _ = DapperEnumWithNoDbType.SomeValue;

            var smartEnumTypeHandler = GetTypeHandler(typeof(DapperEnumWithNoDbType))
                .Should().BeOfType<DapperEnumWithNoDbType.Handler>()
                .Subject;
            smartEnumTypeHandler.DbType.Should().BeNull();
        }

        [Fact]
        public void HandlerIgnoresCase()
        {
            SqlMapper.HasTypeHandler(typeof(DapperEnumWithIgnoreCase)).Should().BeFalse();

            _ = DapperEnumWithIgnoreCase.SomeValue;

            var smartEnumNameTypeHandler = GetTypeHandler(typeof(DapperEnumWithIgnoreCase))
                .Should().BeOfType<DapperEnumWithIgnoreCase.Handler>()
                .Subject;
            smartEnumNameTypeHandler.IgnoreCase.Should().Be(true);
            smartEnumNameTypeHandler.DbType.Should().Be(DbType.String);
        }

        private sealed class DapperEnumByName : DapperSmartEnum<DapperEnumByName, SmartEnumByNameTypeHandler<DapperEnumByName>>
        {
            public static readonly DapperEnumByName SomeValue = new DapperEnumByName(1);

            private DapperEnumByName(int value, [CallerMemberName] string name = null) : base(name, value)
            {
            }
        }

        private sealed class DapperEnumByValue : DapperSmartEnum<DapperEnumByValue, SmartEnumByValueTypeHandler<DapperEnumByValue>>
        {
            public static readonly DapperEnumByValue SomeValue = new DapperEnumByValue(1);

            private DapperEnumByValue(int value, [CallerMemberName] string name = null) : base(name, value)
            {
            }
        }

        private sealed class DapperEnumWithDbType : DapperSmartEnum<DapperEnumWithDbType, DapperEnumWithDbType.Handler>
        {
            public static readonly DapperEnumWithDbType SomeValue = new DapperEnumWithDbType(1);

            private DapperEnumWithDbType(int value, [CallerMemberName] string name = null) : base(name, value)
            {
            }

            public sealed class Handler : SmartEnumByValueTypeHandler<DapperEnumWithDbType>
            {
                public Handler()
                {
                    DbType = System.Data.DbType.Int64;
                }
            }
        }

        private sealed class DapperEnumWithNoDbType : DapperSmartEnum<DapperEnumWithNoDbType, DapperEnumWithNoDbType.Handler>
        {
            public static readonly DapperEnumWithNoDbType SomeValue = new DapperEnumWithNoDbType(1);

            private DapperEnumWithNoDbType(int value, [CallerMemberName] string name = null) : base(name, value)
            {
            }

            public sealed class Handler : SmartEnumByValueTypeHandler<DapperEnumWithNoDbType>
            {
                public Handler()
                {
                    DbType = null;
                }
            }
        }

        private sealed class DapperEnumWithIgnoreCase : DapperSmartEnum<DapperEnumWithIgnoreCase, DapperEnumWithIgnoreCase.Handler>
        {
            public static readonly DapperEnumWithIgnoreCase SomeValue = new DapperEnumWithIgnoreCase(1);

            private DapperEnumWithIgnoreCase(int value, [CallerMemberName] string name = null) : base(name, value)
            {
            }

            public sealed class Handler : SmartEnumByNameTypeHandler<DapperEnumWithIgnoreCase>
            {
                public Handler()
                {
                    IgnoreCase = true;
                }
            }
        }

        private static SqlMapper.ITypeHandler GetTypeHandler(Type type)
        {
#pragma warning disable CS0618 // Dapper has no other public method that returns a type handler.
            SqlMapper.LookupDbType(type, name: null, demand: false, out var typeHandler);
#pragma warning restore CS0618
            return typeHandler;
        }
    }
}
