using Microsoft.Extensions.DependencyInjection;
using System;

namespace PoliNorError.Extensions.DependencyInjection
{
	/// <summary>
	/// Extension methods for adding policy registry functionality to <see cref="IServiceCollection"/>.
	/// </summary>
	public static class ResilienceServiceCollectionExtensions
	{
		/// <summary>
		/// Registers policies for resolution via <see cref="IPolicyRegistry"/>.
		/// </summary>
		/// <remarks>
		/// <para>
		/// This method registers the <see cref="IPolicyRegistry"/> with the same
		/// <see cref="ServiceLifetime"/> as the policies configured through
		/// <see cref="PolicyRegistryBuilder"/> and registers those policies as keyed services.
		/// </para>
		/// <para>
		/// Because a single registry resolves all policies, every call to
		/// <see cref="AddPolicyRegistry"/> for a given service collection must use the same lifetime;
		/// mixing lifetimes throws an <see cref="InvalidOperationException"/>. When the policy chain
		/// contains scoped services, register and resolve the registry as
		/// <see cref="ServiceLifetime.Scoped"/> from within an <see cref="IServiceScope"/>.
		/// </para>
		/// <para>
		/// The lifetime should match the lifetime used in <c>AddPoliNorError</c>. This registration is
		/// not a substitute for <see cref="ServiceProviderOptions.ValidateScopes"/>: the policy-chain
		/// guard is best-effort and covers only the direct builder/configurator links.
		/// </para>
		/// </remarks>
		/// <param name="services">The <see cref="IServiceCollection"/> to add services to.</param>
		/// <param name="configure">Action to configure which policies should be available in the registry.</param>
		/// <param name="lifetime">
		/// The <see cref="ServiceLifetime"/> for the registry and its registered policies. Defaults to
		/// <see cref="ServiceLifetime.Transient"/>.
		/// </param>
		/// <returns>The <see cref="IServiceCollection"/> for method chaining.</returns>
		/// <example>
		/// <code>
		/// services
		///     .AddPoliNorError(Assembly.GetExecutingAssembly(), ServiceLifetime.Scoped)
		///     .AddPolicyRegistry(
		///         builder => builder.AddPolicy&lt;RetryPolicyBuilder&gt;(),
		///         ServiceLifetime.Scoped); // Match the lifetime from AddPoliNorError
		/// </code>
		/// </example>
		/// <exception cref="InvalidOperationException">
		/// Thrown when <see cref="IPolicyRegistry"/> is already registered with a different lifetime,
		/// or when a <see cref="ServiceLifetime.Singleton"/> policy chain contains a scoped service.
		/// </exception>
		public static IServiceCollection AddPolicyRegistry(
			this IServiceCollection services,
			Action<PolicyRegistryBuilder> configure,
			ServiceLifetime lifetime = ServiceLifetime.Transient)
		{
			ArgumentNullException.ThrowIfNull(services);
			ArgumentNullException.ThrowIfNull(configure);

			AddRegistry(services, lifetime);

			var builder = new PolicyRegistryBuilder(services, lifetime);
			configure(builder);

			return services;
		}

		private static void AddRegistry(IServiceCollection services, ServiceLifetime lifetime)
		{
			var existing = services.FirstOrDefault(d => d.ServiceType == typeof(IPolicyRegistry));

			if (existing is null)
			{
				services.Add(new ServiceDescriptor(typeof(IPolicyRegistry), typeof(PolicyRegistry), lifetime));
				return;
			}

			if (existing.Lifetime != lifetime)
			{
				throw new InvalidOperationException(
					$"IPolicyRegistry is already registered as {existing.Lifetime} but AddPolicyRegistry was called with {lifetime}. " +
					"A single registry cannot serve mixed policy lifetimes. " +
					"Use the same lifetime for every AddPolicyRegistry call and match the lifetime passed to AddPoliNorError.");
			}
		}
	}
}
