using Microsoft.Extensions.DependencyInjection;
using PoliNorError;

namespace PoliNorError.Extensions.DependencyInjection
{
	/// <summary>
	/// Extension methods for registering <see cref="IPolicyPipeline{TIn, TOut}"/> instances on
	/// <see cref="IServiceCollection"/>.
	/// </summary>
	public static class PolicyPipelineServiceCollectionExtensions
	{
		/// <summary>
		/// Registers a <see cref="IPolicyPipeline{TIn, TOut}"/> built from
		/// <see cref="PipelineFuncBuilder"/> as a service.
		/// </summary>
		/// <remarks>
		/// <para>
		/// The supplied factory returns an <see cref="IPipelineFuncBuilder{TIn, TOut}"/>; this
		/// method calls <see cref="IPipelineFuncBuilder{TIn, TOut}.Build"/> and wraps the resulting
		/// delegate in an <see cref="IPolicyPipeline{TIn, TOut}"/>.
		/// </para>
		/// <para>
		/// The factory can resolve dependencies from the <see cref="IServiceProvider"/> and pass a
		/// concrete <c>RetryPolicy</c>, <c>FallbackPolicy</c>, or <c>SimplePolicy</c> to
		/// <c>StartWith</c> or <c>AddFunc</c> as the step policy. Existing
		/// <see cref="IPolicy{TBuilder}"/> proxies are not recognized as supported step policies,
		/// because <see cref="PipelineFuncBuilder"/> matches only concrete policy types.
		/// </para>
		/// <para>
		/// Lifetime guidance for the registration:
		/// </para>
		/// <list type="bullet">
		/// <item><description>
		/// <c>Transient</c> (default) — the factory runs against the provider of the current scope
		/// on every resolution, so scoped services resolved inside the factory are safe.
		/// </description></item>
		/// <item><description>
		/// <c>Scoped</c> — the pipeline must be resolved from within an <see cref="IServiceScope"/>;
		/// resolving it from the root provider fails MEDI's scope validation.
		/// </description></item>
		/// <item><description>
		/// <c>Singleton</c> — the factory runs once against the root provider, so every service
		/// resolved inside it must be singleton-compatible. Pipeline dependencies are captured in
		/// opaque lambdas and cannot be inspected by the library's lifetime guard;
		/// <see cref="ServiceProviderOptions.ValidateScopes"/> remains the authoritative defence.
		/// </description></item>
		/// </list>
		/// <para>
		/// When in doubt, keep the default: <c>Transient</c>.
		/// </para>
		/// <para>
		/// Only <c>RetryPolicy</c>, <c>FallbackPolicy</c>, and <c>SimplePolicy</c> step policies are
		/// supported by <see cref="PipelineFuncBuilder"/>; other <see cref="IPolicyBase"/>
		/// implementations produce a failed result. Per-step error processors added with
		/// <c>OnError</c> / <c>ConfigureErrorProcessors</c> mutate the step policy, so rebuilding a
		/// pipeline over a shared singleton step policy can append processors repeatedly.
		/// </para>
		/// </remarks>
		/// <typeparam name="TIn">The input type accepted by the pipeline.</typeparam>
		/// <typeparam name="TOut">The output type produced by the pipeline.</typeparam>
		/// <param name="services">The <see cref="IServiceCollection"/> to add the service to.</param>
		/// <param name="pipelineBuilderFactory">
		/// A delegate that creates the pipeline builder from the <see cref="IServiceProvider"/>.
		/// </param>
		/// <param name="lifetime">
		/// The <see cref="ServiceLifetime"/> for the registration. Defaults to
		/// <see cref="ServiceLifetime.Transient"/>.
		/// </param>
		/// <returns>The <see cref="IServiceCollection"/> for method chaining.</returns>
		/// <exception cref="ArgumentNullException">
		/// Thrown when <paramref name="services"/> or <paramref name="pipelineBuilderFactory"/> is
		/// <see langword="null"/>.
		/// </exception>
		/// <example>
		/// <code>
		/// services.AddPolicyPipeline&lt;Order, Receipt&gt;(sp => PipelineFuncBuilder
		///     .StartWithRetry&lt;Order, Order&gt;(
		///         order => sp.GetRequiredService&lt;IOrderValidator&gt;().Validate(order),
		///         retryCount: 3)
		///     .AddFuncWithFallback(
		///         order => sp.GetRequiredService&lt;IOrderProcessor&gt;().Process(order),
		///         () => Receipt.Failed));
		/// </code>
		/// </example>
		public static IServiceCollection AddPolicyPipeline<TIn, TOut>(
			this IServiceCollection services,
			Func<IServiceProvider, IPipelineFuncBuilder<TIn, TOut>> pipelineBuilderFactory,
			ServiceLifetime lifetime = ServiceLifetime.Transient)
		{
			ArgumentNullException.ThrowIfNull(services);
			ArgumentNullException.ThrowIfNull(pipelineBuilderFactory);

			services.Add(new ServiceDescriptor(
				typeof(IPolicyPipeline<TIn, TOut>),
				sp => new PolicyPipeline<TIn, TOut>(pipelineBuilderFactory(sp).Build()),
				lifetime));

			return services;
		}

		/// <summary>
		/// Registers a keyed <see cref="IPolicyPipeline{TIn, TOut}"/> built from
		/// <see cref="PipelineFuncBuilder"/> as a service.
		/// </summary>
		/// <remarks>
		/// <para>
		/// The resulting pipeline can be resolved via
		/// <c>sp.GetRequiredKeyedService&lt;IPolicyPipeline&lt;TIn, TOut&gt;&gt;("key")</c> or
		/// injected with <c>[FromKeyedServices("key")] IPolicyPipeline&lt;TIn, TOut&gt; pipeline</c>.
		/// </para>
		/// <para>
		/// The lifetime guidance matches
		/// <see cref="AddPolicyPipeline{TIn, TOut}(IServiceCollection, Func{IServiceProvider, IPipelineFuncBuilder{TIn, TOut}}, ServiceLifetime)"/>.
		/// A <c>Singleton</c> pipeline is built once against the root provider; root/scoped
		/// resolution failures are enriched with the key and lifetime, matching the keyed policy
		/// registration behaviour. Because pipeline steps are opaque lambdas, the registration-time
		/// lifetime guard cannot inspect their dependencies.
		/// </para>
		/// <para>
		/// Only <c>RetryPolicy</c>, <c>FallbackPolicy</c>, and <c>SimplePolicy</c> step policies are
		/// supported by <see cref="PipelineFuncBuilder"/>; other <see cref="IPolicyBase"/>
		/// implementations produce a failed result. Per-step error processors added with
		/// <c>OnError</c> / <c>ConfigureErrorProcessors</c> mutate the step policy, so rebuilding a
		/// pipeline over a shared singleton step policy can append processors repeatedly.
		/// </para>
		/// </remarks>
		/// <typeparam name="TIn">The input type accepted by the pipeline.</typeparam>
		/// <typeparam name="TOut">The output type produced by the pipeline.</typeparam>
		/// <param name="services">The <see cref="IServiceCollection"/> to add the service to.</param>
		/// <param name="key">The service key used to resolve this pipeline.</param>
		/// <param name="pipelineBuilderFactory">
		/// A delegate that creates the pipeline builder from the <see cref="IServiceProvider"/>.
		/// </param>
		/// <param name="lifetime">
		/// The <see cref="ServiceLifetime"/> for the registration. Defaults to
		/// <see cref="ServiceLifetime.Transient"/>.
		/// </param>
		/// <returns>The <see cref="IServiceCollection"/> for method chaining.</returns>
		/// <exception cref="ArgumentNullException">
		/// Thrown when <paramref name="services"/>, <paramref name="key"/>, or
		/// <paramref name="pipelineBuilderFactory"/> is <see langword="null"/>.
		/// </exception>
		/// <exception cref="ArgumentException">
		/// Thrown when <paramref name="key"/> is empty or consists only of whitespace.
		/// </exception>
		/// <exception cref="InvalidOperationException">
		/// Thrown at the first resolve when a scoped service cannot be resolved from the root
		/// provider while building a singleton pipeline. The message starts with
		/// <c>Resolving keyed policy '{key}' (lifetime: {lifetime}) failed:</c> and appends
		/// remediation guidance after the original scope-validation error.
		/// </exception>
		/// <example>
		/// <code>
		/// services.AddKeyedPolicyPipeline&lt;Order, Receipt&gt;("orders", sp => PipelineFuncBuilder
		///     .StartWithRetry&lt;Order, Order&gt;(
		///         order => sp.GetRequiredService&lt;IOrderValidator&gt;().Validate(order),
		///         retryCount: 3));
		/// </code>
		/// </example>
		public static IServiceCollection AddKeyedPolicyPipeline<TIn, TOut>(
			this IServiceCollection services,
			string key,
			Func<IServiceProvider, IPipelineFuncBuilder<TIn, TOut>> pipelineBuilderFactory,
			ServiceLifetime lifetime = ServiceLifetime.Transient)
		{
			ArgumentNullException.ThrowIfNull(services);
			ArgumentNullException.ThrowIfNull(key);
			if (string.IsNullOrWhiteSpace(key))
				throw new ArgumentException("Key must be a non-empty, non-whitespace string.", nameof(key));
			ArgumentNullException.ThrowIfNull(pipelineBuilderFactory);

			services.Add(new ServiceDescriptor(
				typeof(IPolicyPipeline<TIn, TOut>),
				key,
				(sp, _) => KeyedPolicyLifetimeGuard.Invoke(key, lifetime,
					() => new PolicyPipeline<TIn, TOut>(pipelineBuilderFactory(sp).Build())),
				lifetime));

			return services;
		}
	}
}
