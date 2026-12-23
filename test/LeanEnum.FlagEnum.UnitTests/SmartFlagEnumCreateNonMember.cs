namespace LeanEnum.FlagEnum.UnitTests
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using FluentAssertions;
    using Xunit;

    public class SmartFlagEnumCreateNonMember
    {
        [Fact]
        public void CopiesBeforeFirstLookupAreNotMembers()
        {
            var copies = new[] { Operator.EqualTo(true), Operator.EqualTo(false), Operator.EqualTo(true) };

            Operator.List.Should().Equal(Operator.Equal, Operator.NotEqual);
            Operator.FromName("==").Should().ContainSingle().Which.Should().BeSameAs(Operator.Equal);
            copies.Should().OnlyContain(x => x.Name == "==" && x.Value == 1);
            copies.Should().NotContain(x => ReferenceEquals(x, Operator.Equal));
            copies.Select(x => x.IgnoresCase).Should().Equal(true, false, true);
        }

        [Fact]
        public async Task ConcurrentCopiesBeforeFirstLookupAreNotMembers()
        {
            const int threads = 16;
            using (var barrier = new Barrier(threads))
            {
                var lookups = Enumerable.Range(0, threads).Select(i => Task.Factory.StartNew(() =>
                {
                    barrier.SignalAndWait();
                    // Half of the threads create a copy while the static constructor runs on another thread.
                    if (i % 2 == 0)
                        SlowOperator.Copy();
                    return SlowOperator.List.Select(x => x.Name).ToArray();
                }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default));

                var results = await Task.WhenAll(lookups);

                results.Should().OnlyContain(names => names.SequenceEqual(new[] { "First", "Second" }));
            }
        }

        [Fact]
        public void ThrowsGivenNullFactory()
        {
            Action act = () => Operator.Create(null);

            act.Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("factory");
        }

        private class Operator : SmartFlagEnum<Operator>
        {
            public static readonly Operator Equal = new EqualOperator(false);
            public static readonly Operator NotEqual = new Operator("!=", 2, false);

            private Operator(string name, int value, bool ignoresCase) : base(name, value) =>
                IgnoresCase = ignoresCase;

            public bool IgnoresCase { get; }

            public static Operator EqualTo(bool ignoreCase) => CreateNonMember(() => new EqualOperator(ignoreCase));

            public static Operator Create(Func<Operator> factory) => CreateNonMember(factory);

            private sealed class EqualOperator : Operator
            {
                public EqualOperator(bool ignoresCase) : base("==", 1, ignoresCase)
                {
                }
            }
        }

        private sealed class SlowOperator : SmartFlagEnum<SlowOperator>
        {
            public static readonly SlowOperator First = Create("First", 1);
            public static readonly SlowOperator Second = Create("Second", 2);

            private SlowOperator(string name, int value) : base(name, value)
            {
            }

            public static SlowOperator Copy() => CreateNonMember(() => new SlowOperator("First", 1));

            private static SlowOperator Create(string name, int value)
            {
                Thread.Sleep(20);
                return new SlowOperator(name, value);
            }
        }
    }
}
