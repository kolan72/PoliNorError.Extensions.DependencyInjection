using Microsoft.Extensions.DependencyInjection;

namespace PoliNorError.Extensions.DependencyInjection.Tests
{
	[TestFixture]
	public class PolicyPipelineTests
	{
#pragma warning disable S2094 // Classes should not be empty
		private sealed class ScopedMarker;
#pragma warning restore S2094 // Classes should not be empty

#pragma warning disable S1172 // Unused method parameters should be removed
		private static int Throw(int _)
#pragma warning restore S1172 // Unused method parameters should be removed
			=> throw new InvalidOperationException("boom");

		// -------------------------------------------------------------------------
		// Registration and execution
		// -------------------------------------------------------------------------

		[Test]
		public void Should_Register_And_Execute_SingleStep_Pipeline()
		{
			var services = new ServiceCollection();
			services.AddPolicyPipeline(_ => PipelineFuncBuilder
				.StartWith<int, int>(x => x + 1));

			using var provider = services.BuildServiceProvider();
			var pipeline = provider.GetRequiredService<IPolicyPipeline<int, int>>();

			var result = pipeline.Execute(41);

			Assert.That(result.IsFailed, Is.False);
			Assert.That(result.Result, Is.EqualTo(42));
		}

		[Test]
		public void Should_Execute_MultiStep_Pipeline_And_Return_Final_Result()
		{
			var services = new ServiceCollection();
			services.AddPolicyPipeline(_ => PipelineFuncBuilder
				.StartWith<int, int>(x => x * 2)
				.AddFunc(x => $"value:{x}"));

			using var provider = services.BuildServiceProvider();
			var pipeline = provider.GetRequiredService<IPolicyPipeline<int, string>>();

			var result = pipeline.Execute(21);

			Assert.That(result.IsFailed, Is.False);
			Assert.That(result.Result, Is.EqualTo("value:42"));
		}

		[Test]
		public void Should_ShortCircuit_When_Step_Fails()
		{
			var secondStepCalled = false;
			var services = new ServiceCollection();
			services.AddPolicyPipeline(_ => PipelineFuncBuilder
				.StartWith<int, int>(x => Throw(x))
				.AddFunc(x =>
				{
					secondStepCalled = true;
					return x.ToString();
				}));

			using var provider = services.BuildServiceProvider();
			var pipeline = provider.GetRequiredService<IPolicyPipeline<int, string>>();

			var result = pipeline.Execute(1);

			Assert.That(result.IsFailed, Is.True);
			Assert.That(result.FailedPolicyResult, Is.Not.Null);
			Assert.That(secondStepCalled, Is.False);
		}

		[Test]
		public void Should_Forward_CancellationToken_To_Step_Policy()
		{
			var observedToken = default(CancellationToken);
			using var cts = new CancellationTokenSource();
			var policy = new SimplePolicy().WithErrorProcessorOf(
				(Exception _, ProcessingErrorInfo __, CancellationToken ct) => observedToken = ct);

			var services = new ServiceCollection();
			services.AddPolicyPipeline(_ => PipelineFuncBuilder
				.StartWith<int, int>(x => Throw(x), policy));

			using var provider = services.BuildServiceProvider();
			var pipeline = provider.GetRequiredService<IPolicyPipeline<int, int>>();

			var result = pipeline.Execute(1, cts.Token);

			Assert.That(result.IsFailed, Is.True);
			Assert.That(observedToken, Is.EqualTo(cts.Token));
		}

		[Test]
		public void Should_Resolve_Dependencies_From_ServiceProvider_And_Use_Concrete_Policy_As_Step()
		{
			var services = new ServiceCollection();
			services.AddSingleton<IPolicyBase>(new FallbackPolicy().WithFallbackFunc(() => 99));
			services.AddPolicyPipeline(sp =>
			{
				var policy = sp.GetRequiredService<IPolicyBase>();
				return PipelineFuncBuilder.StartWith<int, int>(x => Throw(x), policy);
			});

			using var provider = services.BuildServiceProvider();
			var pipeline = provider.GetRequiredService<IPolicyPipeline<int, int>>();

			var result = pipeline.Execute(1);

			Assert.That(result.IsFailed, Is.False);
			Assert.That(result.Result, Is.EqualTo(99));
		}

		[Test]
		public void Should_Invoke_OnError_Processor_When_Step_Fails()
		{
			var errorHandled = false;
			var services = new ServiceCollection();
			services.AddPolicyPipeline(_ => PipelineFuncBuilder
				.StartWith<int, int>(x => x + 1)
				.AddFunc(x => Throw(x))
				.OnError((__, ___) => errorHandled = true));

			using var provider = services.BuildServiceProvider();
			var pipeline = provider.GetRequiredService<IPolicyPipeline<int, int>>();

			var result = pipeline.Execute(1);

			Assert.That(result.IsFailed, Is.True);
			Assert.That(errorHandled, Is.True);
		}

		// -------------------------------------------------------------------------
		// Lifetimes
		// -------------------------------------------------------------------------

		[Test]
		public void Should_Rebuild_Pipeline_PerResolve_For_Transient_Lifetime()
		{
			var factoryCalls = 0;
			var services = new ServiceCollection();
			services.AddPolicyPipeline(_ =>
			{
				factoryCalls++;
				return PipelineFuncBuilder.StartWith<int, int>(x => x);
			});

			using var provider = services.BuildServiceProvider();
			var first = provider.GetRequiredService<IPolicyPipeline<int, int>>();
			var second = provider.GetRequiredService<IPolicyPipeline<int, int>>();

			Assert.That(factoryCalls, Is.EqualTo(2));
			Assert.That(first, Is.Not.SameAs(second));
		}

		[Test]
		public void Should_Create_Same_Pipeline_And_Call_Factory_Once_For_Singleton_Lifetime()
		{
			var factoryCalls = 0;
			var services = new ServiceCollection();
			services.AddPolicyPipeline(_ =>
			{
				factoryCalls++;
				return PipelineFuncBuilder.StartWith<int, int>(x => x);
			}, ServiceLifetime.Singleton);

			using var provider = services.BuildServiceProvider();
			var first = provider.GetRequiredService<IPolicyPipeline<int, int>>();
			var second = provider.GetRequiredService<IPolicyPipeline<int, int>>();

			Assert.That(factoryCalls, Is.EqualTo(1));
			Assert.That(first, Is.SameAs(second));
		}

		[Test]
		public void Should_Resolve_Scoped_Pipeline_Inside_Scope_And_Fail_From_Root()
		{
			var services = new ServiceCollection();
			services.AddScoped<ScopedMarker>();
			services.AddPolicyPipeline(sp =>
			{
				sp.GetRequiredService<ScopedMarker>();
				return PipelineFuncBuilder.StartWith<int, int>(x => x);
			}, ServiceLifetime.Scoped);

			using var provider = services.BuildServiceProvider(
				new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

			Assert.Throws<InvalidOperationException>(() =>
				provider.GetRequiredService<IPolicyPipeline<int, int>>());

			using var scope = provider.CreateScope();
			var pipeline = scope.ServiceProvider.GetRequiredService<IPolicyPipeline<int, int>>();
			Assert.That(pipeline.Execute(5).Result, Is.EqualTo(5));
		}

		// -------------------------------------------------------------------------
		// Keyed pipelines
		// -------------------------------------------------------------------------

		[Test]
		public void Should_Resolve_Different_Pipelines_By_Key()
		{
			var services = new ServiceCollection();
			services.AddKeyedPolicyPipeline("double", _ => PipelineFuncBuilder
				.StartWith<int, int>(x => x * 2));
			services.AddKeyedPolicyPipeline("triple", _ => PipelineFuncBuilder
				.StartWith<int, int>(x => x * 3));

			using var provider = services.BuildServiceProvider();
			var doublePipeline = provider.GetRequiredKeyedService<IPolicyPipeline<int, int>>("double");
			var triplePipeline = provider.GetRequiredKeyedService<IPolicyPipeline<int, int>>("triple");

			Assert.That(doublePipeline.Execute(5).Result, Is.EqualTo(10));
			Assert.That(triplePipeline.Execute(5).Result, Is.EqualTo(15));
		}

		[Test]
		public void Should_Create_Transient_Keyed_Pipeline_PerResolve()
		{
			var factoryCalls = 0;
			var services = new ServiceCollection();
			services.AddKeyedPolicyPipeline("key", _ =>
			{
				factoryCalls++;
				return PipelineFuncBuilder.StartWith<int, int>(x => x);
			});

			using var provider = services.BuildServiceProvider();
			var first = provider.GetRequiredKeyedService<IPolicyPipeline<int, int>>("key");
			var second = provider.GetRequiredKeyedService<IPolicyPipeline<int, int>>("key");

			Assert.That(factoryCalls, Is.EqualTo(2));
			Assert.That(first, Is.Not.SameAs(second));
		}

		[Test]
		public void Should_Create_Singleton_Keyed_Pipeline_Once()
		{
			var factoryCalls = 0;
			var services = new ServiceCollection();
			services.AddKeyedPolicyPipeline("key", _ =>
			{
				factoryCalls++;
				return PipelineFuncBuilder.StartWith<int, int>(x => x);
			}, ServiceLifetime.Singleton);

			using var provider = services.BuildServiceProvider();
			var first = provider.GetRequiredKeyedService<IPolicyPipeline<int, int>>("key");
			var second = provider.GetRequiredKeyedService<IPolicyPipeline<int, int>>("key");

			Assert.That(factoryCalls, Is.EqualTo(1));
			Assert.That(first, Is.SameAs(second));
		}

		[Test]
		public void Should_EnrichRootScopedFailure_For_Singleton_KeyedPipeline()
		{
			var services = new ServiceCollection();
			services.AddScoped<ScopedMarker>();
			services.AddKeyedPolicyPipeline("key", sp =>
			{
				sp.GetRequiredService<ScopedMarker>();
				return PipelineFuncBuilder.StartWith<int, int>(x => x);
			}, ServiceLifetime.Singleton);

			using var provider = services.BuildServiceProvider(
				new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

			var ex = Assert.Throws<InvalidOperationException>(() =>
				provider.GetRequiredKeyedService<IPolicyPipeline<int, int>>("key"));

			Assert.That(ex!.Message, Does.Contain("key"));
			Assert.That(ex.Message, Does.Contain("Singleton"));
			Assert.That(ex.Message, Does.Contain("Resolving keyed policy"));
		}

		// -------------------------------------------------------------------------
		// Argument validation
		// -------------------------------------------------------------------------

		[Test]
		public void Should_ThrowArgumentNullException_When_Services_Is_Null()
		{
			Assert.Throws<ArgumentNullException>(() =>
				PolicyPipelineServiceCollectionExtensions.AddPolicyPipeline(
					null!,
					_ => PipelineFuncBuilder.StartWith<int, int>(x => x)));
		}

		[Test]
		public void Should_ThrowArgumentNullException_When_Factory_Is_Null()
		{
			var services = new ServiceCollection();
			Assert.Throws<ArgumentNullException>(() =>
				services.AddPolicyPipeline<int, int>(null!));
		}

		[Test]
		public void Should_ThrowArgumentNullException_When_KeyedKey_Is_Null()
		{
			var services = new ServiceCollection();
			Assert.Throws<ArgumentNullException>(() =>
				services.AddKeyedPolicyPipeline(
					null!,
					_ => PipelineFuncBuilder.StartWith<int, int>(x => x)));
		}

		[Test]
		public void Should_ThrowArgumentException_When_KeyedKey_Is_EmptyOrWhitespace()
		{
			var services = new ServiceCollection();
			Assert.Throws<ArgumentException>(() =>
				services.AddKeyedPolicyPipeline(
					string.Empty,
					_ => PipelineFuncBuilder.StartWith<int, int>(x => x)));
			Assert.Throws<ArgumentException>(() =>
				services.AddKeyedPolicyPipeline(
					"   ",
					_ => PipelineFuncBuilder.StartWith<int, int>(x => x)));
		}

		[Test]
		public void Should_ThrowArgumentNullException_When_KeyedFactory_Is_Null()
		{
			var services = new ServiceCollection();
			Assert.Throws<ArgumentNullException>(() =>
				services.AddKeyedPolicyPipeline<int, int>("key", null!));
		}

		[Test]
		public void Should_ThrowArgumentNullException_When_Pipeline_Delegate_Is_Null()
		{
			Assert.Throws<ArgumentNullException>(() =>
				new PolicyPipeline<int, int>(null!));
		}
	}
}
