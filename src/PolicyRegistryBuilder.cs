using Microsoft.Extensions.DependencyInjection;
using System;

namespace PoliNorError.Extensions.DependencyInjection
{
	/// <summary>
	/// Builder for configuring policies that will be available through <see cref="IPolicyRegistry"/>.
	/// </summary>
	public class PolicyRegistryBuilder
	{
		private readonly IServiceCollection _services;
		private readonly ServiceLifetime _lifetime;

		/// <summary>
		/// Initializes a new instance of the <see cref="PolicyRegistryBuilder"/> class.
		/// </summary>
		/// <param name="services">The service collection to register policies into.</param>
		/// <param name="lifetime">The lifetime to use for registered policies.</param>
		internal PolicyRegistryBuilder(IServiceCollection services, ServiceLifetime lifetime)
		{
			_services = services;
			_lifetime = lifetime;
		}

		/// <summary>
		/// Registers a policy builder type to be available through the registry.
		/// </summary>
		/// <typeparam name="TPolicyBuilder">
		/// The policy builder type. Must implement <see cref="IPolicyBuilder{TBuilder}"/>.
		/// </typeparam>
		/// <returns>The <see cref="PolicyRegistryBuilder"/> for method chaining.</returns>
		/// <remarks>
		/// <para>
		/// The policy is registered as a keyed <see cref="IPolicyBase"/> service using the builder
		/// type as the key. The lifetime is determined by the value passed to
		/// <see cref="ResilienceServiceCollectionExtensions.AddPolicyRegistry"/>, and the registry
		/// itself uses the same lifetime.
		/// </para>
		/// <para>
		/// A <see cref="ServiceLifetime.Singleton"/> registration is validated at registration and
		/// again at the first resolve, so a scoped link in the policy chain is rejected even when
		/// <c>AddPoliNorError</c> is called afterwards.
		/// </para>
		/// </remarks>
		/// <exception cref="InvalidOperationException">
		/// Thrown when the policy is registered as <c>Singleton</c> but the policy chain contains a
		/// <c>Scoped</c> registration.
		/// </exception>
		public PolicyRegistryBuilder AddPolicy<TPolicyBuilder>()
			where TPolicyBuilder : IPolicyBuilder<TPolicyBuilder>
		{
			_services.Add(KeyedPolicyRegistration.CreateDescriptor<TPolicyBuilder>(
				_services,
				typeof(IPolicyBase),
				typeof(TPolicyBuilder),
				_lifetime,
				sp => sp.GetRequiredService<IPolicy<TPolicyBuilder>>()));

			return this;
		}
	}
}
