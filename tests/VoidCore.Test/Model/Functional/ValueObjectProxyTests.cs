using VoidCore.Model.Functional;
using Xunit;

namespace VoidCore.Test.Model.Functional
{
    public class ValueObjectProxyTests
    {
        [Fact]
        public void A_lazy_loading_proxy_equals_the_entity_it_wraps()
        {
            var entity = new Money(5);
            var proxy = new Castle.Proxies.MoneyProxy(5);

            Assert.True(entity == proxy);
            Assert.True(proxy == entity);
            Assert.Equal(0, entity.CompareTo(proxy));
        }

        [Fact]
        public void Different_types_with_a_Proxy_name_ending_are_not_equal()
        {
            Assert.False(new AlphaProxy(5) == new BetaProxy(5));
            Assert.NotEqual(0, new AlphaProxy(5).CompareTo(new BetaProxy(5)));
        }

        [Fact]
        public void A_type_in_a_namespace_that_merely_contains_Castle_Proxies_isnt_unwrapped()
        {
            Assert.False(new Other.Castle.Proxies.Money(5) == new Money(5));
        }

        internal class Money : ValueObject
        {
            public Money(int amount) => Amount = amount;

            public int Amount { get; }

            protected override IEnumerable<object> GetEqualityComponents()
            {
                yield return Amount;
            }
        }

        internal sealed class AlphaProxy : Money
        {
            public AlphaProxy(int amount) : base(amount) { }
        }

        internal sealed class BetaProxy : Money
        {
            public BetaProxy(int amount) : base(amount) { }
        }
    }
}

namespace Castle.Proxies
{
    // Looks like the type that EF Core's lazy-loading proxies generate: Castle DynamicProxy puts them in this namespace.
    internal sealed class MoneyProxy : VoidCore.Test.Model.Functional.ValueObjectProxyTests.Money
    {
        public MoneyProxy(int amount) : base(amount) { }
    }
}

namespace Other.Castle.Proxies
{
    internal sealed class Money : VoidCore.Test.Model.Functional.ValueObjectProxyTests.Money
    {
        public Money(int amount) : base(amount) { }
    }
}
