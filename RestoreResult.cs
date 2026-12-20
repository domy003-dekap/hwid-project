using System.Collections.Generic;

namespace HwidChanger;

public class RestoreResult
{
	public Dictionary<string, object> StateSnapshot;

	public string Label;

	public int BalanceAfter;

	public string Plan;
}
