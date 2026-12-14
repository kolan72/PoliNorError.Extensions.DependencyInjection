using Microsoft.Extensions.DependencyInjection;

namespace PoliNorError.Extensions.DependencyInjection
{
	/// <summary>
	/// Best-effort guard for keyed policy registrations against captive-dependency mistakes:
	/// a keyed registration with <see cref="ServiceLifetime.Singleton"/> is executed once
	/// against the root provider, so a <see cref="ServiceLifetime.Scoped"/> link in its
	/// resolve chain either fails scope validation or silently becomes a captive dependency.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The inspected set is intentionally narrow: the builder itself, <see cref="IPolicy{TBuilder}"/>
	/// for that builder, the configurator recovered from the
	/// <see cref="PolicyBuilder{TPolicy, TConfigurator, TBuilder}"/> base (including intermediate
	/// base classes) and the direct constructor parameters of the builder and configurator.
	/// </para>
	/// <para>
	/// Deeper/transitive links, factory registrations and opaque factory delegates are not walked;
	/// those remain the responsibility of
	/// <see cref="ServiceProviderOptions.ValidateScopes"/> with
	/// <see cref="ServiceProviderOptions.ValidateOnBuild"/>. This guard runs at registration and
	/// again at the first resolve of a singleton keyed policy, and is used by both keyed policies
	/// (<see cref="IPolicy"/>) and the policy registry (<see cref="IPolicyBase"/>).
	/// </para>
	/// </remarks>
	internal static class KeyedPolicyLifetimeGuard
	{
		private const string GuardMessagePrefix = "Keyed policy '";

		// English fragments from Microsoft.Extensions.DependencyInjection's scope-validation
		// message. They are deliberately pinned to the MEDI wording in Directory.Packages.props;
		// if MEDI changes the text, enrichment degrades to MEDI's native error instead of breaking.
		private const string ScopedServiceFragment = "scoped service";
		private const string RootProviderFragment = "root provider";

		/// <summary>
		/// Returns the service types directly consumed while a keyed <see cref="IPolicy{TBuilder}"/>
		/// is built: the builder interface, the policy interface, the builder's direct constructor
		/// parameter types, the configurator recovered from the
		/// <see cref="PolicyBuilder{TPolicy, TConfigurator, TBuilder}"/> base and the configurator's
		/// direct constructor parameter types. Types without a registration are skipped later
		/// by <see cref="ValidateOrThrow"/>.
		/// </summary>
		internal static Type[] GetDependencyTypes(Type tBuilder)
		{
			var dependencies = new List<Type>
			{
				typeof(IPolicyBuilder<>).MakeGenericType(tBuilder),
				typeof(IPolicy<>).MakeGenericType(tBuilder),
			};

			AddConstructorParameterTypes(tBuilder, dependencies);

			var configuratorType = GetConfiguratorType(tBuilder);
			if (configuratorType != null)
			{
				dependencies.Add(configuratorType);
				AddConstructorParameterTypes(configuratorType, dependencies);
			}

			return dependencies.Distinct().ToArray();
		}

		/// <summary>
		/// Returns the lifetime of the last unkeyed descriptor registered for
		/// <paramref name="serviceType"/> (last registration wins, mirroring MEDI), falling back to
		/// an open-generic descriptor. Keyed descriptors are ignored because
		/// <c>GetRequiredService&lt;T&gt;</c> never resolves them. Returns <see langword="null"/>
		/// when nothing is registered — the caller must skip the dependency instead of throwing,
		/// because <c>AddPoliNorError</c> may not have been called yet.
		/// </summary>
		internal static ServiceLifetime? GetEffectiveLifetime(IServiceCollection services, Type serviceType)
		{
			ArgumentNullException.ThrowIfNull(services);
			ArgumentNullException.ThrowIfNull(serviceType);

			var exactMatch = services.LastOrDefault(d => d.ServiceType == serviceType && d.ServiceKey is null);
			if (exactMatch != null)
			{
				return exactMatch.Lifetime;
			}

			if (!serviceType.IsGenericType)
			{
				return null;
			}

			var definition = serviceType.IsGenericTypeDefinition
				? serviceType
				: serviceType.GetGenericTypeDefinition();

			var openGenericMatch = services.LastOrDefault(
				d => d.ServiceKey is null && d.ServiceType.IsGenericTypeDefinition && d.ServiceType == definition);
			return openGenericMatch?.Lifetime;
		}

		/// <summary>
		/// Throws when <paramref name="lifetime"/> is <see cref="ServiceLifetime.Singleton"/> and any
		/// dependency of the keyed policy resolves to a <see cref="ServiceLifetime.Scoped"/> registration.
		/// All other lifetimes (and unregistered dependencies) are accepted without checks.
		/// </summary>
		/// <param name="services">The service collection being validated.</param>
		/// <param name="key">The keyed service key, either a <see cref="string"/> or a <see cref="Type"/>.</param>
		/// <param name="lifetime">The lifetime of the keyed registration.</param>
		/// <param name="dependencies">The direct dependency types to inspect.</param>
		/// <exception cref="InvalidOperationException">
		/// A singleton key was combined with a scoped link in the policy chain.
		/// </exception>
		internal static void ValidateOrThrow(
			IServiceCollection services,
			object key,
			ServiceLifetime lifetime,
			IEnumerable<Type> dependencies)
		{
			if (lifetime != ServiceLifetime.Singleton)
			{
				return;
			}

			foreach (var dependency in dependencies)
			{
				if (GetEffectiveLifetime(services, dependency) == ServiceLifetime.Scoped)
				{
					throw new InvalidOperationException(
						$"{GuardMessagePrefix}{FormatKey(key)}' is registered as Singleton but '{FormatType(dependency)}' is registered as Scoped. " +
						"A singleton keyed policy resolves from the root provider. " +
						"Register the keyed policy as Transient, or register the whole chain as Singleton.");
				}
			}
		}

		/// <summary>
		/// Executes a keyed policy factory and rewrites root/scoped resolution failures into an
		/// error that names the key and the registration lifetime. Exceptions originating from
		/// <see cref="ValidateOrThrow"/> are rethrown untouched, so guard messages are never
		/// wrapped twice; everything else propagates as-is.
		/// </summary>
		/// <typeparam name="T">The type produced by the factory.</typeparam>
		/// <param name="key">The keyed service key, either a <see cref="string"/> or a <see cref="Type"/>.</param>
		/// <param name="lifetime">The lifetime of the keyed registration.</param>
		/// <param name="factory">The factory to execute.</param>
		/// <returns>The value produced by <paramref name="factory"/>.</returns>
		internal static T Invoke<T>(object key, ServiceLifetime lifetime, Func<T> factory)
		{
			try
			{
				return factory();
			}
			catch (InvalidOperationException ex) when (IsRootScopedResolutionFailure(ex))
			{
				if (ex.Message.StartsWith(GuardMessagePrefix, StringComparison.Ordinal))
				{
					throw;
				}

				throw new InvalidOperationException(
					$"Resolving keyed policy '{FormatKey(key)}' (lifetime: {lifetime}) failed: {ex.Message} " +
					"A singleton keyed policy is built against the root provider; scoped services cannot be resolved from it.",
					ex);
			}
		}

		private static void AddConstructorParameterTypes(Type type, List<Type> dependencies)
		{
			foreach (var constructor in type.GetConstructors())
			{
				foreach (var parameter in constructor.GetParameters())
				{
					dependencies.Add(parameter.ParameterType);
				}
			}
		}

		private static Type? GetConfiguratorType(Type tBuilder)
		{
			var current = tBuilder.BaseType;
			while (current != null && current != typeof(object))
			{
				if (current.IsGenericType &&
					current.GetGenericTypeDefinition() == typeof(PolicyBuilder<,,>))
				{
					return current.GetGenericArguments()[1];
				}

				current = current.BaseType;
			}

			return null;
		}

		private static bool IsRootScopedResolutionFailure(Exception ex)
			=> ex.Message.Contains(ScopedServiceFragment, StringComparison.OrdinalIgnoreCase)
			&& ex.Message.Contains(RootProviderFragment, StringComparison.OrdinalIgnoreCase);

		private static string FormatKey(object key)
			=> key is Type type ? FormatType(type) : key?.ToString() ?? string.Empty;

		private static string FormatType(Type type)
		{
			if (!type.IsGenericType)
			{
				return type.FullName ?? type.Name;
			}

			var name = type.Name;
			var arityIndex = name.IndexOf('`');
			if (arityIndex >= 0)
			{
				name = name.Substring(0, arityIndex);
			}

			var arguments = string.Join(", ", type.GetGenericArguments().Select(FormatType));
			return $"{name}<{arguments}>";
		}
	}
}
