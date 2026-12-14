using Microsoft.Extensions.DependencyInjection;

namespace PoliNorError.Extensions.DependencyInjection
{
	/// <summary>
	/// Abstract base class that separates policy <em>creation</em> from policy <em>configuration</em>
	/// and satisfies the <see cref="IPolicyBuilder{TBuilder}"/> contract at the base-class level,
	/// so concrete subclasses do not need to re-declare it.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The configurator is resolved per build through <see cref="IConfigurablePolicyBuilder"/>;
	/// the builder stores no configurator state, so a builder shared across scopes cannot capture
	/// or race on a scoped configurator.
	/// </para>
	/// <para>
	/// Instances of builders derived from this class are produced by the DI pipeline. Resolve
	/// <see cref="IPolicy{TBuilder}"/> instead of calling <see cref="Build"/> directly.
	/// </para>
	/// </remarks>
	/// <typeparam name="TPolicy">The PoliNorError policy type to create, e.g. <c>RetryPolicy</c>.</typeparam>
	/// <typeparam name="TConfigurator">
	/// The <see cref="PolicyConfigurator{TPolicy}"/> subclass responsible for configuring the policy.
	/// </typeparam>
	/// <typeparam name="TBuilder">
	/// The concrete builder type (self-referential CRTP parameter) that implements this base class.
	/// </typeparam>
	public abstract class PolicyBuilder<TPolicy, TConfigurator, TBuilder>
		: IConfigurablePolicyBuilder, IPolicyBuilder<TBuilder>
		where TPolicy      : Policy, IPolicyBase
		where TConfigurator: PolicyConfigurator<TPolicy>
		where TBuilder     : PolicyBuilder<TPolicy, TConfigurator, TBuilder>
	{
		/// <summary>
		/// Not supported for builders derived from this class.
		/// </summary>
		/// <remarks>
		/// A <see cref="PolicyBuilder{TPolicy,TConfigurator,TBuilder}"/>-derived builder needs a
		/// configurator that is resolved from DI. Build through the DI pipeline by resolving
		/// <see cref="IPolicy{TBuilder}"/>; the proxy resolves the configurator for the current
		/// scope and applies it.
		/// </remarks>
		/// <returns>Never returns.</returns>
		/// <exception cref="InvalidOperationException">
		/// Always thrown. The message identifies the concrete builder type and directs the caller
		/// to resolve <see cref="IPolicy{TBuilder}"/> instead.
		/// </exception>
		public IPolicyBase Build()
		{
			throw new InvalidOperationException(
				$"{GetType().Name} must be built through the DI pipeline. " +
				$"Resolve IPolicy<{GetType().Name}> instead of calling Build() directly.");
		}

		/// <summary>
		/// Creates and returns a new, unconfigured <typeparamref name="TPolicy"/> instance.
		/// Override this method to supply the policy's creation parameters (retry count, delay, etc.).
		/// </summary>
		/// <returns>A new, unconfigured <typeparamref name="TPolicy"/> instance.</returns>
		protected abstract TPolicy CreatePolicy();

		IPolicyBase IConfigurablePolicyBuilder.BuildWithConfigurator(IServiceProvider serviceProvider)
		{
			var configurator = serviceProvider.GetRequiredService<TConfigurator>();
			var result = CreatePolicy();
			configurator.Configure(result);
			return result;
		}
	}
}
