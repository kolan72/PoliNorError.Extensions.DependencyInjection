namespace PoliNorError.Extensions.DependencyInjection
{
	/// <summary>
	/// Internal seam that allows <see cref="ProxyPolicy{TBuilder}"/> to resolve and apply a
	/// <see cref="PolicyConfigurator{TPolicy}"/> for a
	/// <see cref="PolicyBuilder{TPolicy,TConfigurator,TBuilder}"/>-derived builder without
	/// storing any state on the builder itself.
	/// </summary>
	internal interface IConfigurablePolicyBuilder
	{
		/// <summary>
		/// Resolves the required <see cref="PolicyConfigurator{TPolicy}"/> from the supplied
		/// provider, creates a new policy, applies the configurator and returns the configured
		/// <see cref="IPolicyBase"/> instance.
		/// </summary>
		/// <param name="serviceProvider">
		/// The provider used to resolve the configurator. This is the provider of the scope that
		/// requested the policy, so scoped configurators are never captured by a singleton builder.
		/// </param>
		/// <returns>The configured policy.</returns>
		IPolicyBase BuildWithConfigurator(IServiceProvider serviceProvider);
	}
}
