using PoliNorError;

namespace PoliNorError.Extensions.DependencyInjection
{
	/// <summary>
	/// Represents a pipeline of policy-guarded function steps that can be resolved from DI.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Pipelines are built with <see cref="PipelineFuncBuilder"/> and registered via
	/// <see cref="PolicyPipelineServiceCollectionExtensions.AddPolicyPipeline{TIn, TOut}"/>
	/// or its keyed counterpart.
	/// </para>
	/// <para>
	/// Unlike <see cref="IPolicy"/> and <see cref="IPolicyBase"/>, whose handling delegates take
	/// no input parameter, a pipeline transforms an input of type <typeparamref name="TIn"/> into
	/// a <see cref="PipelineResult{TOut}"/> carrying output of type <typeparamref name="TOut"/>.
	/// </para>
	/// </remarks>
	/// <typeparam name="TIn">The input type accepted by the pipeline.</typeparam>
	/// <typeparam name="TOut">The output type produced by the pipeline.</typeparam>
	public interface IPolicyPipeline<TIn, TOut>
	{
		/// <summary>
		/// Executes the pipeline for the specified <paramref name="input"/>.
		/// </summary>
		/// <param name="input">The input passed to the first pipeline step.</param>
		/// <param name="token">A cancellation token observed while executing the pipeline steps.</param>
		/// <returns>
		/// A <see cref="PipelineResult{TOut}"/> describing whether the pipeline succeeded, failed,
		/// or was canceled.
		/// </returns>
		PipelineResult<TOut> Execute(TIn input, CancellationToken token = default);
	}
}
