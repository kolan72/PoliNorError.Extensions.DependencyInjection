using LifetimeValidationDemo.TestDoubles;
using PoliNorError;
using PoliNorError.Extensions.DependencyInjection;

namespace LifetimeValidationDemo.Builders
{
	/// <summary>
	/// The sample's single demo builder. Its constructor takes <see cref="IPolicyDependency"/> —
	/// that is precisely what <c>ValidateOnBuild</c> can catch at build time. The dependency only
	/// leaks into the policy name to prove the constructor really ran.
	/// </summary>
	public sealed class DependencyPolicyBuilder : IPolicyBuilder<DependencyPolicyBuilder>
	{
		private readonly IPolicyDependency _dependency;

		public DependencyPolicyBuilder(IPolicyDependency dependency)
		{
			_dependency = dependency;
		}

		public IPolicyBase Build()
		{
			return new RetryPolicy(1)
				.WithPolicyName($"DependencyRetry:{_dependency.Id.ToString("N")[..8]}");
		}
	}
}
