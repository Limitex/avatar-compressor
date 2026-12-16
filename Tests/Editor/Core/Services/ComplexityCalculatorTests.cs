using dev.limitex.avatar.compressor.editor.texture;
using NUnit.Framework;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class ComplexityCalculatorTests
    {
        private ComplexityCalculator _calculator;

        [SetUp]
        public void SetUp()
        {
            _calculator = new ComplexityCalculator(0.7f, 0.3f, 1, 8);
        }

        [Test]
        public void CalculateRecommendedDivisor_HighComplexity_ReturnsMinDivisor()
        {
            int divisor = _calculator.CalculateRecommendedDivisor(0.9f);
            Assert.AreEqual(1, divisor);
        }

        [Test]
        public void CalculateRecommendedDivisor_LowComplexity_ReturnsMaxDivisor()
        {
            int divisor = _calculator.CalculateRecommendedDivisor(0.1f);
            Assert.AreEqual(8, divisor);
        }

        [Test]
        public void CalculateRecommendedDivisor_MediumComplexity_ReturnsIntermediateDivisor()
        {
            int divisor = _calculator.CalculateRecommendedDivisor(0.5f);
            Assert.That(divisor, Is.GreaterThan(1));
            Assert.That(divisor, Is.LessThan(8));
        }

        [Test]
        public void CalculateRecommendedDivisor_ExactHighThreshold_ReturnsMinDivisor()
        {
            int divisor = _calculator.CalculateRecommendedDivisor(0.7f);
            Assert.AreEqual(1, divisor);
        }

        [Test]
        public void CalculateRecommendedDivisor_ExactLowThreshold_ReturnsMaxDivisor()
        {
            int divisor = _calculator.CalculateRecommendedDivisor(0.3f);
            Assert.AreEqual(8, divisor);
        }

        [Test]
        public void CalculateRecommendedDivisor_EqualThresholds_ReturnsMiddleDivisor()
        {
            var equalThresholdCalc = new ComplexityCalculator(0.5f, 0.5f, 1, 8);
            int divisor = equalThresholdCalc.CalculateRecommendedDivisor(0.5f);
            // Halfway between 1 and 8 on a log2 scale is about 2.83, which rounds to 2 or 4.
            Assert.That(divisor, Is.InRange(2, 4));
        }

        [Test]
        public void CalculateRecommendedDivisor_ZeroComplexity_ReturnsMaxDivisor()
        {
            int divisor = _calculator.CalculateRecommendedDivisor(0f);
            Assert.AreEqual(8, divisor);
        }

        [Test]
        public void CalculateRecommendedDivisor_OneComplexity_ReturnsMinDivisor()
        {
            int divisor = _calculator.CalculateRecommendedDivisor(1f);
            Assert.AreEqual(1, divisor);
        }

        [Test]
        public void CalculateRecommendedDivisor_ReturnsPowerOfTwo()
        {
            for (float c = 0f; c <= 1f; c += 0.1f)
            {
                int divisor = _calculator.CalculateRecommendedDivisor(c);
                Assert.That(
                    IsPowerOfTwo(divisor),
                    Is.True,
                    $"Divisor {divisor} for complexity {c} is not a power of 2"
                );
            }
        }

        [Test]
        public void CalculateRecommendedDivisor_NeverExceedsBounds()
        {
            var calc = new ComplexityCalculator(0.8f, 0.2f, 2, 16);

            for (float c = -0.5f; c <= 1.5f; c += 0.1f)
            {
                int divisor = calc.CalculateRecommendedDivisor(c);
                Assert.That(divisor, Is.GreaterThanOrEqualTo(2));
                Assert.That(divisor, Is.LessThanOrEqualTo(16));
            }
        }

        private static bool IsPowerOfTwo(int x)
        {
            return x > 0 && (x & (x - 1)) == 0;
        }
    }
}
