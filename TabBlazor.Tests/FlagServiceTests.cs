using Microsoft.Extensions.Options;

namespace TabBlazor.Tests
{
    public class FlagServiceTests
    {
        private static class TestFlags
        {
            public static IFlagType Sweden { get; } = new TablerFlag("<rect/>", 16, 10, new Country("Sweden", "SE", "SWE", 752));
        }

        [Fact]
        public void Finds_flags_in_flag_sources_by_country_code()
        {
            var options = new TablerOptions();
            options.FlagSources.Add(typeof(TestFlags));

            var service = new FlagService(Options.Create(options));

            Assert.Same(TestFlags.Sweden, service.GetFlagType("se"));
            Assert.Same(TestFlags.Sweden, service.GetFlagType("SWE"));
            Assert.Equal("Sweden", Assert.Single(service.AllFlags).Name);
        }
    }
}
