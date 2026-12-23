using System;

namespace NetMonitor.Common
{
	[Flags]
	public enum ImageClassification
	{
		Normal = 0,
		TransparentGif = 1,
		AnimatedGif = 2
	}
}
