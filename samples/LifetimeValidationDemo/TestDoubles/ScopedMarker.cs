namespace LifetimeValidationDemo.TestDoubles
{
	/// <summary>
	/// Scoped service that makes scope validation (and, with validation off, captive capture)
	/// observable: every scope gets its own instance id, which leaks into the policy name.
	/// </summary>
	public sealed class ScopedMarker
	{
		public Guid Id { get; } = Guid.NewGuid();

		public string ShortId => Id.ToString("N")[..8];
	}
}
