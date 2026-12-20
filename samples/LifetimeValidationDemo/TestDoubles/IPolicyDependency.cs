namespace LifetimeValidationDemo.TestDoubles
{
	/// <summary>
	/// Constructor dependency of <see cref="Builders.DependencyPolicyBuilder"/>.
	/// Success scenarios register <see cref="PolicyDependency"/>;
	/// the ValidateOnBuild failure scenario deliberately leaves it unregistered.
	/// </summary>
	public interface IPolicyDependency
	{
		Guid Id { get; }
	}

	public sealed class PolicyDependency : IPolicyDependency
	{
		public Guid Id { get; } = Guid.NewGuid();
	}
}
