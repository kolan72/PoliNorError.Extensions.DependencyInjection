using System.Text;

namespace LifetimeValidationDemo
{
	/// <summary>
	/// Minimal PASS/FAIL harness: each scenario builds an isolated provider, catches only the
	/// expected exceptions, and the sample exits with code 0 only when every scenario passes —
	/// useful as a runnable smoke check.
	/// </summary>
	internal sealed class ScenarioRunner
	{
		private int _passed;
		private int _failed;

		public void Section(string name)
		{
			Console.WriteLine();
			Console.WriteLine($"=== {name} ===");
		}

		public void Run(string name, Action scenario)
		{
			try
			{
				scenario();
				_passed++;
				Console.WriteLine($"PASS: {name}");
			}
			catch (Exception ex)
			{
				_failed++;
				Console.WriteLine($"FAIL: {name}");
				Console.WriteLine($"      {ex.Message}");
			}
		}

		/// <summary>
		/// Fails the scenario when <paramref name="action"/> does not throw
		/// <typeparamref name="TException"/> (or when <paramref name="predicate"/> rejects it);
		/// otherwise returns the exception so the scenario can assert on its message.
		/// </summary>
		public TException Expect<TException>(Action action, Func<TException, bool>? predicate = null)
			where TException : Exception
		{
			try
			{
				action();
			}
			catch (TException ex) when (predicate is null || predicate(ex))
			{
				return ex;
			}
			catch (Exception ex)
			{
				throw new InvalidOperationException(
					$"Expected {typeof(TException).Name} but got {ex.GetType().Name}: {ex.Message}", ex);
			}

			throw new InvalidOperationException($"Expected {typeof(TException).Name} but no exception was thrown.");
		}

		public void Assert(bool condition, string failureMessage)
		{
			if (!condition)
			{
				throw new InvalidOperationException(failureMessage);
			}
		}

		/// <summary>
		/// Flattens AggregateException / inner-exception chains (ValidateOnBuild wraps failures
		/// per descriptor) so assertions use stable fragments instead of full MEDI sentences.
		/// </summary>
		public static string Flatten(Exception exception)
		{
			var sb = new StringBuilder();

			void Walk(Exception ex)
			{
				sb.AppendLine(ex.Message);
				if (ex is AggregateException aggregate)
				{
					foreach (var inner in aggregate.InnerExceptions)
					{
						Walk(inner);
					}
				}
				else if (ex.InnerException != null)
				{
					Walk(ex.InnerException);
				}
			}

			Walk(exception);
			return sb.ToString();
		}

		public int PrintSummary()
		{
			Console.WriteLine();
			Console.WriteLine($"Summary: {_passed} passed, {_failed} failed");
			return _failed == 0 ? 0 : 1;
		}
	}
}
