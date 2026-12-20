using LifetimeValidationDemo.Builders;
using LifetimeValidationDemo.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using PoliNorError.Extensions.DependencyInjection;
using System.Reflection;

namespace LifetimeValidationDemo.Scenarios
{
	/// <summary>
	/// The library's own best-effort guard and registry lifetime rules. The guard inspects direct
	/// constructor parameters only; the ValidateScopes/ValidateOnBuild scenarios above cover the
	/// deeper links it deliberately leaves to MEDI.
	/// </summary>
	internal static class GuardAndRegistryScenarios
	{
		public static void SingletonKeyedPolicyWithScopedBuilderDependencyThrowsAtRegistration(ScenarioRunner runner)
		{
			var services = new ServiceCollection()
				.AddScoped<IPolicyDependency, PolicyDependency>()
				.AddPoliNorError(Assembly.GetExecutingAssembly());

			runner.Expect<InvalidOperationException>(
				() => services.AddKeyedPolicy<DependencyPolicyBuilder>("scoped-chain", ServiceLifetime.Singleton),
				ex => ex.Message.Contains("scoped-chain", StringComparison.Ordinal)
					&& ex.Message.Contains("Scoped", StringComparison.Ordinal));
		}

		public static void MixedRegistryLifetimesThrow(ScenarioRunner runner)
		{
			var services = new ServiceCollection();
			services.AddPolicyRegistry(_ => { }, ServiceLifetime.Transient);

			runner.Expect<InvalidOperationException>(
				() => services.AddPolicyRegistry(_ => { }, ServiceLifetime.Scoped),
				ex => ex.Message.Contains(nameof(IPolicyRegistry), StringComparison.Ordinal));
		}

		public static void ScopedRegistryFailsFromRootAndResolvesInScope(ScenarioRunner runner)
		{
			using var provider = new ServiceCollection()
				.AddScoped<IPolicyDependency, PolicyDependency>()
				.AddPoliNorError(Assembly.GetExecutingAssembly())
				.AddPolicyRegistry(r => r.AddPolicy<DependencyPolicyBuilder>(), ServiceLifetime.Scoped)
				.BuildServiceProvider(new ServiceProviderOptions
				{
					ValidateOnBuild = true,
					ValidateScopes = true
				});

			// ValidateScopes = true: the scoped registry cannot be resolved from the root provider.
			runner.Expect<InvalidOperationException>(
				() => provider.GetRequiredService<IPolicyRegistry>());

			using var scope = provider.CreateScope();
			var registry = scope.ServiceProvider.GetRequiredService<IPolicyRegistry>();

			var policy = registry.GetPolicy<DependencyPolicyBuilder>();
			runner.Assert(policy != null && policy.PolicyName.StartsWith("DependencyRetry", StringComparison.Ordinal),
				"The scoped registry should resolve the policy from the current scope.");
		}

		public static void SingletonRegistryWithScopedChainIsRejected(ScenarioRunner runner)
		{
			var services = new ServiceCollection()
				.AddScoped<IPolicyDependency, PolicyDependency>()
				.AddPoliNorError(Assembly.GetExecutingAssembly());

			runner.Expect<InvalidOperationException>(
				() => services.AddPolicyRegistry(r => r.AddPolicy<DependencyPolicyBuilder>(), ServiceLifetime.Singleton),
				ex => ex.Message.Contains("Scoped", StringComparison.Ordinal));
		}
	}
}
