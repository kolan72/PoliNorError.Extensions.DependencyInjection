using Microsoft.Extensions.DependencyInjection;

namespace PoliNorError.Extensions.DependencyInjection
{
	/// <summary>
	/// Shared two-phase registration logic for keyed policies and the policy registry.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A <see cref="ServiceLifetime.Singleton"/> registration is validated eagerly at registration
	/// and again inside the factory, so a chain that becomes scoped after registration (for example
	/// when <c>AddPoliNorError</c> is called after the keyed policy) still fails at the first resolve.
	/// Non-singleton registrations are not re-validated and do not capture the service collection.
	/// </para>
	/// </remarks>
	internal static class KeyedPolicyRegistration
	{
		/// <summary>
		/// Creates a keyed descriptor whose factory builds the policy through the guarded path.
		/// </summary>
		/// <typeparam name="TBuilder">The policy builder type used as the dependency root.</typeparam>
		/// <param name="services">The service collection being validated at registration time.</param>
		/// <param name="serviceType">The keyed service type, <see cref="IPolicy"/> or <see cref="IPolicyBase"/>.</param>
		/// <param name="key">The keyed service key, either a <see cref="string"/> or a <see cref="Type"/>.</param>
		/// <param name="lifetime">The lifetime of the keyed registration.</param>
		/// <param name="buildPolicy">The factory that resolves and builds the policy.</param>
		/// <returns>The descriptor to add to <paramref name="services"/>.</returns>
		internal static ServiceDescriptor CreateDescriptor<TBuilder>(
			IServiceCollection services,
			Type serviceType,
			object key,
			ServiceLifetime lifetime,
			Func<IServiceProvider, IPolicyBase> buildPolicy)
			where TBuilder : IPolicyBuilder<TBuilder>
		{
			if (lifetime == ServiceLifetime.Singleton)
			{
				var chainDependencies = KeyedPolicyLifetimeGuard.GetDependencyTypes(typeof(TBuilder));
				KeyedPolicyLifetimeGuard.ValidateOrThrow(services, key, lifetime, chainDependencies);

				return new ServiceDescriptor(
					serviceType,
					key,
					(sp, _) => KeyedPolicyLifetimeGuard.Invoke(key, lifetime, () =>
					{
						KeyedPolicyLifetimeGuard.ValidateOrThrow(services, key, lifetime, chainDependencies);
						return buildPolicy(sp);
					}),
					lifetime);
			}

			return new ServiceDescriptor(
				serviceType,
				key,
				(sp, _) => KeyedPolicyLifetimeGuard.Invoke(key, lifetime, () => buildPolicy(sp)),
				lifetime);
		}
	}
}
