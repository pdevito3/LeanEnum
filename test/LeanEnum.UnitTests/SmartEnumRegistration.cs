namespace LeanEnum.UnitTests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using FluentAssertions;
    using Xunit;

    public class SmartEnumRegistration
    {
        [Fact]
        public async Task GivesAllMembersToEachThreadDuringFirstUse()
        {
            const int threads = 16;
            using (var barrier = new Barrier(threads))
            {
                var lookups = Enumerable.Range(0, threads).Select(i => Task.Factory.StartNew(() =>
                {
                    barrier.SignalAndWait();
                    // Half of the threads run the static constructor through a member, and half through a lookup.
                    return i % 2 == 0 && SlowEnum.First is null
                        ? Array.Empty<string>()
                        : SlowEnum.List.Select(x => x.Name).ToArray();
                }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default));

                var results = await Task.WhenAll(lookups);

                results.Should().OnlyContain(names => names.SequenceEqual(new[] { "First", "Second", "Third" }));
            }
        }

        [Fact]
        public void ListCannotBeChanged()
        {
            var list = (ICollection<TestEnum>)TestEnum.List;

            list.IsReadOnly.Should().BeTrue();
            list.Invoking(x => x.Clear()).Should().Throw<NotSupportedException>();
        }

        [Fact]
        public void InstanceCreatedAfterFirstLookupIsNotMember()
        {
            LateEnum.List.Should().Equal(LateEnum.One);

            var late = new LateEnum("Two", 2);

            LateEnum.List.Should().Equal(LateEnum.One);
            LateEnum.TryFromValue(late.Value, out _).Should().BeFalse();
        }

        [Fact]
        public void DuplicateNameFailsOnlyLookupsByName()
        {
            Action byName = () => DuplicateNameEnum.FromName("One");

            byName.Should().ThrowExactly<ArgumentException>();
            byName.Should().ThrowExactly<ArgumentException>();
            DuplicateNameEnum.FromValue(2).Should().BeSameAs(DuplicateNameEnum.Two);
        }

        private sealed class SlowEnum : SmartEnum<SlowEnum>
        {
            public static readonly SlowEnum First = Create("First", 1);
            public static readonly SlowEnum Second = Create("Second", 2);
            public static readonly SlowEnum Third = Create("Third", 3);

            private SlowEnum(string name, int value) : base(name, value)
            {
            }

            private static SlowEnum Create(string name, int value)
            {
                Thread.Sleep(20);
                return new SlowEnum(name, value);
            }
        }

        private sealed class LateEnum : SmartEnum<LateEnum>
        {
            public static readonly LateEnum One = new LateEnum("One", 1);

            public LateEnum(string name, int value) : base(name, value)
            {
            }
        }

        private sealed class DuplicateNameEnum : SmartEnum<DuplicateNameEnum>
        {
            public static readonly DuplicateNameEnum One = new DuplicateNameEnum("One", 1);
            public static readonly DuplicateNameEnum Two = new DuplicateNameEnum("One", 2);

            private DuplicateNameEnum(string name, int value) : base(name, value)
            {
            }
        }
    }
}
