using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Jellyfin.Plugin.ArchiveHelper;

public class MoveRequest
{
	[field: CompilerGenerated]
	public List<string> Files
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public string Target
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}
}
