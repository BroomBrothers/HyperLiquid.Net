using HyperLiquid.Net.Enums;
using HyperLiquid.Net.Objects.Models;
using NUnit.Framework;
using System;
using System.Globalization;
using System.Text.Json;

namespace HyperLiquid.Net.UnitTests
{
    [TestFixture]
    public class TriggerConditionConverterTests
    {
        private const string Condition = "Activation immediate, retracement 20, best 3100.0";

        // Shape of a Hyperliquid historicalOrders row for a trailing stop.
        private const string TrailingStopOrder =
            "[{\"order\":{\"coin\":\"ETH\",\"side\":\"A\",\"limitPx\":\"2950.0\",\"sz\":\"1.5\",\"oid\":1,\"timestamp\":1790000000000," +
            "\"triggerCondition\":\"" + Condition + "\",\"isTrigger\":true,\"triggerPx\":\"3080.0\"," +
            "\"children\":[],\"isPositionTpsl\":false,\"reduceOnly\":true,\"orderType\":\"Trailing Stop Market\",\"origSz\":\"1.5\"," +
            "\"tif\":null,\"cloid\":null},\"status\":\"open\",\"statusTimestamp\":1790000000000}]";

        private static HyperLiquidOrder Deserialize(string condition) =>
            JsonSerializer.Deserialize<HyperLiquidOrderStatus[]>(TrailingStopOrder.Replace(Condition, condition),
                HyperLiquidExchange._serializerContext)![0].Order;

        [TestCase("Activation immediate, retracement 20, best 3100.0")]
        [TestCase("Activation immediate, retracement 2%, best 3100.0")]
        [TestCase("Activation 3050.5, retracement 20, best N/A")]
        public void TrailingConditionHasNoFixedTrigger(string condition)
        {
            var order = Deserialize(condition);

            Assert.That(order.TriggerCondition, Is.Null);
            Assert.That(order.TriggerPrice, Is.EqualTo(3080.0m));
        }

        [TestCase("N/A", false, false, null, null)]
        [TestCase("Triggered", false, true, null, null)]
        [TestCase("Price below 100.5", true, false, TriggerDirection.Below, "100.5")]
        [TestCase("Price above 100.5", true, false, TriggerDirection.Above, "100.5")]
        public void KnownConditionsAreUnchanged(string condition, bool active, bool triggered, TriggerDirection? direction, string? price)
        {
            var trigger = Deserialize(condition).TriggerCondition!;

            Assert.That(trigger.Active, Is.EqualTo(active));
            Assert.That(trigger.Triggered, Is.EqualTo(triggered));
            Assert.That(trigger.Direction, Is.EqualTo(direction));
            Assert.That(trigger.Price, Is.EqualTo(price is null ? null : decimal.Parse(price, CultureInfo.InvariantCulture)));
        }

        [Test]
        public void UnknownConditionIsRejected()
        {
            var exception = Assert.Throws<InvalidOperationException>(() => Deserialize("Something new 1.0"));

            Assert.That(exception!.Message, Does.Contain("Something new 1.0"));
        }
    }
}
