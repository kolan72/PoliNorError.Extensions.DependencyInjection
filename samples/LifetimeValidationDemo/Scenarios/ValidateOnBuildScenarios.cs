using LifetimeValidationDemo.Builders;
using LifetimeValidationDemo.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using PoliNorError.Extensions.DependencyInjection;
using System.Reflection;

namespace LifetimeValidationDemo.Scenarios
{
	internal static class ValidateOnBuildScenarios
	{
		// DependencyPolicyBuilder is discovered by AddPoliNorError, but its IPolicyDependency
		// constructor dependency is deliberately never registered in these collections.
		private static IServiceCollection CreateBrokenCollection() =>
			new ServiceCollection()
				.AddPoliNorError(Assembly.GetExecutingAssembly())
				.AddKeyedPolicy<DependencyPolicyBuilder>("needs-dependency", ServiceLifetime.Singleton);

		/// <summary>
		/// Effect of ValidateOnBuild = true: the unresolvable constructor dependency is reported by
		/// BuildServiceProvider itself (AggregateException "Some services are not able to be
		/// constructed") instead of hiding until the first resolution.
		/// </summary>
		public static void MissingDependencyFailsAtBuild(ScenarioRunner runner)
		{
			var buildException = runner.Expect<AggregateException>(() =>
				CreateBrokenCollection().BuildServiceProvider(
					new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = false }));

			runner.Assert(
				ScenarioRunner.Flatten(buildException).Contains(nameof(IPolicyDependency), StringComparison.Ordinal),
				"The build-time failure should name the missing IPolicyDependency.");
		}

		/// <summary>
		/// Control group: with ValidateOnBuild = false the very same collection builds cleanly and
		/// the mistake only surfaces at the first keyed resolution — proving the switch moved the
		/// failure, it did not remove it.
		/// </summary>
		public static void MissingDependencyIsDeferredWithoutValidateOnBuild(ScenarioRunner runner)
		{
			using var provider = CreateBrokenCollection().BuildServiceProvider(
				new ServiceProviderOptions { ValidateOnBuild = false, ValidateScopes = false });

			var resolveException = runner.Expect<InvalidOperationException>(
				() => provider.GetRequiredKeyedService<IPolicy>("needs-dependency"));

			runner.Assert(
				ScenarioRunner.Flatten(resolveException).Contains(nameof(IPolicyDependency), StringComparison.Ordinal),
				"The deferred failure should still name the missing IPolicyDependency.");
		}

		/// <summary>
		/// Keyed policies are factory descriptors; ValidateOnBuild never invokes factories. The build
		/// therefore succeeds and the broken chain fails only at first resolve — which is why
		/// ValidateOnBuild complements, but does not replace, runtime validation.
		/// </summary>
		public static void ValidateOnBuildDoesNotExecuteKeyedFactories(ScenarioRunner runner)
		{
			// No AddPoliNorError: the builder chain behind the key is not registered at all.
			using var provider = new ServiceCollection()
				.AddKeyedPolicy<DependencyPolicyBuilder>("opaque-factory", ServiceLifetime.Singleton)
				.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

			// The build succeeded — a factory would have failed here if validation invoked it.
			var resolveException = runner.Expect<InvalidOperationException>(
				() => provider.GetRequiredKeyedService<IPolicy>("opaque-factory"));

			runner.Assert(
				ScenarioRunner.Flatten(resolveException).Contains(nameof(DependencyPolicyBuilder), StringComparison.Ordinal),
				"The first resolve should report the unregistered builder chain.");
		}
	}
}
