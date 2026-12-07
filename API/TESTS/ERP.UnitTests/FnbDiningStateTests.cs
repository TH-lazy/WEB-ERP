using OrderService.Services;
using Xunit;

namespace ERP.UnitTests
{
    public class FnbDiningStateTests
    {
        [Theory]
        [InlineData("QUEUED", "IN_PROGRESS", true)]
        [InlineData("IN_PROGRESS", "READY", true)]
        [InlineData("READY", "BUMPED", true)]
        [InlineData("QUEUED", "VOIDED", true)]
        [InlineData("BUMPED", "IN_PROGRESS", false)]
        [InlineData("VOIDED", "READY", false)]
        public void KdsStateMachine_ValidatesAllowedTransitions(string from, string to, bool expected)
        {
            Assert.Equal(expected, FnbDiningStateMachine.CanTransitionKdsStatus(from, to));
        }

        [Theory]
        [InlineData(0, "NORMAL")]
        [InlineData(9, "NORMAL")]
        [InlineData(10, "WARNING")]
        [InlineData(19, "WARNING")]
        [InlineData(20, "CRITICAL")]
        [InlineData(35, "CRITICAL")]
        public void KdsSlaEvaluator_ClassifiesWaitTimeThresholdsCorrectly(int minutes, string expectedLevel)
        {
            Assert.Equal(expectedLevel, FnbDiningStateMachine.EvaluateKdsSlaLevel(minutes));
        }
    }
}
