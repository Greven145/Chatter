using Chatter.CQRS.Context;
using FluentAssertions;
using Moq;
using System;
using Xunit;

namespace Chatter.CQRS.Tests.Context.UsingContextContainer
{
    public class ContextToInclude { }

    public class WhenIncluding
    {
        public readonly ContextContainer _sut;

        public WhenIncluding()
        {
            _sut = new ContextContainer();
        }

        [Fact]
        public void MustContainContextAfterInclude()
        {
            var c1 = new Mock<FakeContext>();
            _sut.Include(c1.Object);
            var c1ByType = _sut.Get<FakeContext>();
            var c1ByNamespace = _sut.Get<FakeContext>(typeof(FakeContext).FullName);
            Assert.Equal(c1.Object, c1ByType);
            Assert.Equal(c1.Object, c1ByNamespace);
        }

        [Fact]
        public void MustContainMostRecentlyAddedContextForSameType()
        {
            var c1 = new Mock<FakeContext>();
            var c2 = new Mock<FakeContext>();
            _sut.Include(c1.Object);
            var c1ByType = _sut.Get<FakeContext>();
            Assert.Equal(c1.Object, c1ByType);
            _sut.Include(c2.Object);
            var c2ByType = _sut.Get<FakeContext>();
            Assert.NotEqual(c1.Object, c2ByType);
            Assert.Equal(c2.Object, c2ByType);
        }

        [Fact]
        public void MustContainMostRecentlyAddedContextForSameKey()
        {
            var c1 = "fake value 1";
            var c2 = "fake value 2";
            _sut.Include("Key", c1);
            var c1ByType = _sut.Get<string>("Key");
            Assert.Equal(c1, c1ByType);
            _sut.Include("Key", c2);
            var c2ByType = _sut.Get<string>("Key");
            Assert.NotEqual(c1, c2ByType);
            Assert.Equal(c2, c2ByType);
        }

        [Fact]
        public void MustTreatKeysThatDifferOnlyInCaseAsDistinct()
        {
            _sut.Include("Key", 1);
            _sut.Include("key", 2);
            _sut.Get<int>("Key").Should().Be(1);
            _sut.Get<int>("key").Should().Be(2);
        }

        [Fact]
        public void MustTreatCanonicallyEquivalentButOrdinallyDifferentKeysAsDistinct()
        {
            _sut.Include("\u00e9", 1);
            _sut.TryGet<int>("e\u0301", out _).Should().BeFalse();
        }

        [Fact]
        public void MustAcceptEmptyStringKey()
        {
            _sut.Include(string.Empty, 7);
            _sut.Get<int>(string.Empty).Should().Be(7);
        }

        [Fact]
        public void MustThrowArgumentNullExceptionForNullKey()
        {
            FluentActions.Invoking(() => _sut.Include<object>(null, 1)).Should().Throw<ArgumentNullException>();
            FluentActions.Invoking(() => _sut.TryGet<object>(null, out _)).Should().Throw<ArgumentNullException>();
            FluentActions.Invoking(() => _sut.Get<object>(null)).Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void MustKeepEveryEntryWhenManyKeysAreIncludedAndOneIsOverwritten()
        {
            for (var i = 0; i < 20; i++)
            {
                _sut.Include("k" + i, i);
            }

            _sut.Include("k10", 100);

            for (var i = 0; i < 20; i++)
            {
                _sut.Get<int>("k" + i).Should().Be(i == 10 ? 100 : i);
            }
        }

        [Fact]
        public void MustShadowInheritedValueWithoutChangingInheritedContainer()
        {
            var parent = new ContextContainer();
            parent.Include("Key", "parent");
            var child = new ContextContainer(parent);

            child.Include("Key", "child");

            child.Get<string>("Key").Should().Be("child");
            parent.Get<string>("Key").Should().Be("parent");
        }

        [Fact]
        public void MustSeeInheritedValueIncludedAfterChildWasCreated()
        {
            var parent = new ContextContainer();
            var child = new ContextContainer(parent);

            parent.Include("Key", "late");

            child.Get<string>("Key").Should().Be("late");
        }
    }
}
