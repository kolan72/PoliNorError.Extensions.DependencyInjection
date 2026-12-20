using LifetimeValidationDemo.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using PoliNorError;
using PoliNorError.Extensions.DependencyInjection;

namespace LifetimeValidationDemo.Scenarios
{
	internal static class ValidateScopesScenarios
	{
		/// <summary>
		/// Effect of ValidateScopes = true: a Scoped keyed policy resolved from the root provider
		/// throws MEDI's scope-validation error (optionally enriched by the library guard), while
		/// every IServiceScope resolves it with its own ScopedMarker instance.
		/// </summary>
		public static void ScopedKeyedPolicyFailsFromRootAndSucceedsInScope(ScenarioRunner runner)
		{
			static ServiceProvider Build(bool validateScopes) =>
				new ServiceCollection()
					.AddScoped<ScopedMarker>()
					.AddKeyedPolicy("scoped-marker", sp =>
					{
						var marker = sp.GetRequiredService<ScopedMarker>();
						return new RetryPolicy(1).WithPolicyName($"ScopedRetry:{marker.ShortId}");
					}, ServiceLifetime.Scoped)
					.BuildServiceProvider(new ServiceProviderOptions
					{
						ValidateOnBuild = true,
						ValidateScopes = validateScopes
					});

			using var provider = Build(validateScopes: true);

			var rootException = runner.Expect<InvalidOperationException>(
				() => provider.GetRequiredKeyedService<IPolicy>("scoped-marker"));

			var flattened = ScenarioRunner.Flatten(rootException);
			runner.Assert(
				flattened.Contains("scoped service", StringComparison.OrdinalIgnoreCase)
				&& flattened.Contains("root provider", StringComparison.OrdinalIgnoreCase),
				"Root resolution should fail with MEDI scope-validation wording.");

			string ResolveNameFromNewScope()
			{
				using var scope = provider.CreateScope();
				return scope.ServiceProvider.GetRequiredKeyedService<IPolicy>("scoped-marker").PolicyName;
			}

			var firstName = ResolveNameFromNewScope();
			var secondName = ResolveNameFromNewScope();

			runner.Assert(firstName != secondName,
				"Each scope must observe its own ScopedMarker id (got the same policy twice).");
		}

		/// <summary>
		/// Effect of ValidateScopes = false: the same singleton keyed policy silently captures a
		/// ScopedMarker from the root provider. The captive dependency is made observable by
		/// comparing instance identity and policy name across root and a child scope — with
		/// validation on, both resolutions throw instead.
		/// </summary>
		public static void ValidateScopesFalseProducesObservableCaptiveSingleton(ScenarioRunner runner)
		{
			static ServiceProvider Build(bool validateScopes, bool validateOnBuild) =>
				new ServiceCollection()
					.AddScoped<ScopedMarker>()
					.AddKeyedPolicy("captive", sp =>
					{
						var marker = sp.GetRequiredService<ScopedMarker>();
						return new RetryPolicy(1).WithPolicyName($"CaptiveRetry:{marker.ShortId}");
					}, ServiceLifetime.Singleton)
					.BuildServiceProvider(new ServiceProviderOptions
					{
						ValidateOnBuild = validateOnBuild,
						ValidateScopes = validateScopes
					});

			// Validation on: root AND child-scope resolution throw, because the singleton factory
			// always runs against the root provider.
			using (var validated = Build(validateScopes: true, validateOnBuild: true))
			{
				runner.Expect<InvalidOperationException>(
					() => validated.GetRequiredKeyedService<IPolicy>("captive"));

				using var scope = validated.CreateScope();
				runner.Expect<InvalidOperationException>(
					() => scope.ServiceProvider.GetRequiredKeyedService<IPolicy>("captive"));
			}

			// Validation off: the identical registration builds once against the root and is handed
			// to every scope — the captive dependency, now observable instead of silent.
			using var silent = Build(validateScopes: false, validateOnBuild: false);

			var fromRoot = silent.GetRequiredKeyedService<IPolicy>("captive");
			string nameFromRoot;

			using (var scope = silent.CreateScope())
			{
				var fromScope = scope.ServiceProvider.GetRequiredKeyedService<IPolicy>("captive");

				runner.Assert(ReferenceEquals(fromRoot, fromScope),
					"Without ValidateScopes the singleton keyed policy is the same instance everywhere (captive).");

				nameFromRoot = fromScope.PolicyName;
			}

			runner.Assert(fromRoot.PolicyName == nameFromRoot,
				"The policy name (ScopedMarker id) must not change across scopes.");
		}
	}
}
