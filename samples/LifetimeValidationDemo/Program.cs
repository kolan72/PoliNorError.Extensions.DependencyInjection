using LifetimeValidationDemo.Scenarios;

namespace LifetimeValidationDemo
{
#pragma warning disable S1118 // Utility classes should not have public constructors
	internal class Program
#pragma warning restore S1118 // Utility classes should not have public constructors
	{
		static int Main()
		{
			var runner = new ScenarioRunner();

			runner.Section("ValidateOnBuild");
			runner.Run("missing builder dependency fails at provider build",
				() => ValidateOnBuildScenarios.MissingDependencyFailsAtBuild(runner));
			runner.Run("without ValidateOnBuild the same failure is deferred to first resolve",
				() => ValidateOnBuildScenarios.MissingDependencyIsDeferredWithoutValidateOnBuild(runner));
			runner.Run("ValidateOnBuild does not execute keyed factories",
				() => ValidateOnBuildScenarios.ValidateOnBuildDoesNotExecuteKeyedFactories(runner));

			runner.Section("ValidateScopes");
			runner.Run("scoped keyed policy fails from root and succeeds in a scope",
				() => ValidateScopesScenarios.ScopedKeyedPolicyFailsFromRootAndSucceedsInScope(runner));
			runner.Run("ValidateScopes = false produces an observable captive singleton",
				() => ValidateScopesScenarios.ValidateScopesFalseProducesObservableCaptiveSingleton(runner));

			runner.Section("Guard and registry");
			runner.Run("singleton keyed policy with scoped builder dependency throws at registration",
				() => GuardAndRegistryScenarios.SingletonKeyedPolicyWithScopedBuilderDependencyThrowsAtRegistration(runner));
			runner.Run("AddPolicyRegistry rejects mixed lifetimes",
				() => GuardAndRegistryScenarios.MixedRegistryLifetimesThrow(runner));
			runner.Run("scoped registry fails from root and resolves in a scope",
				() => GuardAndRegistryScenarios.ScopedRegistryFailsFromRootAndResolvesInScope(runner));
			runner.Run("singleton registry with scoped chain is rejected at registration",
				() => GuardAndRegistryScenarios.SingletonRegistryWithScopedChainIsRejected(runner));

			return runner.PrintSummary();
		}
	}
}
