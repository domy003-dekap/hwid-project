using System.Collections.Generic;

namespace HwidChanger;

public class HistoryPage
{
	public List<HistoryItem> Items = new List<HistoryItem>();

	public int Page;

	public int PageSize;

	public int Total;
}
