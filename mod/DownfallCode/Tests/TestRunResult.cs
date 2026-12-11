using System.Text.Json;
using System.Text.Json.Serialization;

namespace Downfall.DownfallCode.Tests;

public sealed record TestFailure(string Name, string Message, string Details);

public sealed record TestRunResult(
	string Seed,
	TimeSpan Duration,
	IReadOnlyList<string> Passed,
	IReadOnlyList<TestFailure> Failed)
{
	[JsonIgnore] public bool Success => Failed.Count == 0;

	public const string LogMarker = "DOWNFALL_TEST_RESULT:";

	/// <summary>Single-line JSON, so the whole result fits on one game-log line.</summary>
	public string ToJson() => JsonSerializer.Serialize(this);
}
