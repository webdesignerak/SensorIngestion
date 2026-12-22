using SensorIngestion.Domain.Rules;

namespace SensorIngestion.Tests
{
    public class UnitTest1
    {
        [Fact]
        public void GreaterThan_WhenValueExceedsThreshold_ReturnsViolation()
        {
            var rule = new RuleDefinition
            {
                Id = "temperature-high",
                Name = "High Temperature",
                Enabled = true,
                Metric = "temperature",
                DeviceId = "PUMP-01",
                Operator = "GreaterThan",
                Parameters = new Dictionary<string, decimal>
                {
                    ["threshold"] = 80
                }
            };

            // در ادامه تست، RuleEngine را اجرا و نتیجه را بررسی می‌کنیم.
        }
    }
}
