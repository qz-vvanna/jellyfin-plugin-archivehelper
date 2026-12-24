using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.ArchiveHelper;

public class ArchiveHelperPlugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
	[CompilerGenerated]
	private sealed class _003CGetPages_003Ed__15 : global::System.Collections.Generic.IEnumerable<PluginPageInfo>, global::System.Collections.IEnumerable, global::System.Collections.Generic.IEnumerator<PluginPageInfo>, global::System.IDisposable, global::System.Collections.IEnumerator
	{
		private int _003C_003E1__state;

		private PluginPageInfo _003C_003E2__current;

		private int _003C_003El__initialThreadId;

		public ArchiveHelperPlugin _003C_003E4__this;

		PluginPageInfo global::System.Collections.Generic.IEnumerator<PluginPageInfo>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object global::System.Collections.IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CGetPages_003Ed__15(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
			_003C_003El__initialThreadId = Environment.CurrentManagedThreadId;
		}

		[DebuggerHidden]
		void global::System.IDisposable.Dispose()
		{
			_003C_003E1__state = -2;
		}

		private bool MoveNext()
		{
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_0032: Unknown result type (might be due to invalid IL or missing references)
			//IL_003e: Unknown result type (might be due to invalid IL or missing references)
			//IL_004a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0052: Unknown result type (might be due to invalid IL or missing references)
			//IL_0063: Expected O, but got Unknown
			switch (_003C_003E1__state)
			{
			default:
				return false;
			case 0:
				_003C_003E1__state = -1;
				_003C_003E2__current = new PluginPageInfo
				{
					Name = "分类归档",
					DisplayName = "分类归档",
					EmbeddedResourcePath = "Jellyfin.Plugin.ArchiveHelper.Pages.archive.html",
					EnableInMainMenu = true,
					MenuIcon = "folder"
				};
				_003C_003E1__state = 1;
				return true;
			case 1:
				_003C_003E1__state = -1;
				return false;
			}
		}

		bool global::System.Collections.IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void global::System.Collections.IEnumerator.Reset()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotSupportedException();
		}

		[DebuggerHidden]
		global::System.Collections.Generic.IEnumerator<PluginPageInfo> global::System.Collections.Generic.IEnumerable<PluginPageInfo>.GetEnumerator()
		{
			_003CGetPages_003Ed__15 result;
			if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == Environment.CurrentManagedThreadId)
			{
				_003C_003E1__state = 0;
				result = this;
			}
			else
			{
				result = new _003CGetPages_003Ed__15(0)
				{
					_003C_003E4__this = _003C_003E4__this
				};
			}
			return result;
		}

		[DebuggerHidden]
		global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator()
		{
			return (global::System.Collections.IEnumerator)((global::System.Collections.Generic.IEnumerable<PluginPageInfo>)this).GetEnumerator();
		}
	}

	[field: CompilerGenerated]
	public static ArchiveHelperPlugin Instance
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public static IApplicationPaths AppPaths
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	public override string Name => "分类归档";

	public override Guid Id => new Guid("3f8e2f4a-9c1d-4b7e-8a52-6d1f0c3b7e91");

	public override string Description => "把 待整理 里的文件移动到各个分类库";

	public ArchiveHelperPlugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
		: base(applicationPaths, xmlSerializer)
	{
		Instance = this;
		AppPaths = applicationPaths;
	}

	[IteratorStateMachine(typeof(_003CGetPages_003Ed__15))]
	public global::System.Collections.Generic.IEnumerable<PluginPageInfo> GetPages()
	{
		yield return new PluginPageInfo
		{
			Name = "分类归档",
			DisplayName = "分类归档",
			EmbeddedResourcePath = "Jellyfin.Plugin.ArchiveHelper.Pages.archive.html",
			EnableInMainMenu = true,
			MenuIcon = "folder"
		};
	}
}
