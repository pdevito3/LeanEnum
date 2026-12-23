using FluentAssertions;
using MessagePack;
using Xunit;

namespace LeanEnum.MessagePack.UnitTests
{
    public class ResolverTests
    {
        [Fact]
        public void NameResolverWritesAndReadsNames()
        {
            RoundTrip(TestEnumInt32.Instance, SmartEnumNameResolver.Instance).Should().Be("\"Instance\"");
            RoundTrip(Color.Red, SmartEnumNameResolver.Instance).Should().Be("\"Red\"");
            RoundTrip(FlagTestEnumInt32.Instance, SmartFlagEnumNameResolver.Instance).Should().Be("\"Instance\"");
        }

        [Fact]
        public void ValueResolverWritesAndReadsValues()
        {
            RoundTrip(TestEnumInt32.Instance, SmartEnumValueResolver.Instance).Should().Be("1");
            RoundTrip(FlagTestEnumInt32.Instance, SmartFlagEnumValueResolver.Instance).Should().Be("1");
        }

        [Fact]
        public void ResolversIgnoreOtherTypes()
        {
            SmartEnumNameResolver.Instance.GetFormatter<string>().Should().BeNull();
            SmartEnumNameResolver.Instance.GetFormatter<AbstractEnum>().Should().BeNull();
            SmartEnumNameResolver.Instance.GetFormatter<FlagTestEnumInt32>().Should().BeNull();
            SmartFlagEnumNameResolver.Instance.GetFormatter<TestEnumInt32>().Should().BeNull();
        }

        private static string RoundTrip<T>(T value, IFormatterResolver resolver)
        {
            var options = MessagePackSerializerOptions.Standard.WithResolver(resolver);
            var message = MessagePackSerializer.Serialize(value, options);
            MessagePackSerializer.Deserialize<T>(message, options).Should().BeSameAs(value);
            return MessagePackSerializer.ConvertToJson(message);
        }

        private sealed class Color : SmartEnum<Color, string>
        {
            public static readonly Color Red = new Color("Red", "#F00");

            private Color(string name, string value) : base(name, value)
            {
            }
        }

        private abstract class AbstractEnum : SmartEnum<AbstractEnum>
        {
            protected AbstractEnum(string name, int value) : base(name, value)
            {
            }
        }
    }
}
