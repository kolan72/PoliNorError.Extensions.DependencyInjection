namespace PoliNorError.Extensions.DependencyInjection
{
	/// <summary>
	/// Default <see cref="IPolicyPipeline{TIn, TOut}"/> implementation that delegates execution to
	/// the pipeline function produced by <see cref="PipelineFuncBuilder"/>.
	/// </summary>
	/// <typeparam name="TIn">The input type accepted by the pipeline.</typeparam>
	/// <typeparam name="TOut">The output type produced by the pipeline.</typeparam>
	internal sealed class PolicyPipeline<TIn, TOut> : IPolicyPipeline<TIn, TOut>
	{
		private readonly Func<TIn, CancellationToken, PipelineResult<TOut>> _pipeline;

		/// <summary>
		/// Initializes a new instance of the <see cref="PolicyPipeline{TIn, TOut}"/> class.
		/// </summary>
		/// <param name="pipeline">The built pipeline delegate.</param>
		/// <exception cref="ArgumentNullException">
		/// Thrown when <paramref name="pipeline"/> is <see langword="null"/>.
		/// </exception>
		public PolicyPipeline(Func<TIn, CancellationToken, PipelineResult<TOut>> pipeline)
		{
			_pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
		}

		/// <inheritdoc />
		public PipelineResult<TOut> Execute(TIn input, CancellationToken token = default)
			=> _pipeline(input, token);
	}
}
