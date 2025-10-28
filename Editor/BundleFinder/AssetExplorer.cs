
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace Knit.EditorWindow.BundleFinder
{
	[System.Serializable]
	public sealed class AssetExplorer : Explorer
	{
		public AssetExplorer() : base()
		{
		}
		internal override void OnEnable( ClickType clickType)
		{
			base.OnEnable( clickType);
			
			OnDoubleClickedItem = (element) =>
			{
				Dependencies( m_Finder, element.AssetPath);
			};
		}
		internal void SetDependentExplorer( DependentExplorer dependentExplorer)
		{
			m_DependentExplorer = dependentExplorer;
		}
		internal void Apply( Finder finder)
		{
			m_Finder = finder;
			
			if( m_Finder != null)
			{
				var builder = new ElementBuilder();
				var elements = new Dictionary<string, ElementSource>();
				List<string> paths;
				
				foreach( var asset in m_Finder.assets.Values)
				{
					paths = GetPaths( asset.Path);
					
					foreach( string path in paths)
					{
						builder.Append( new ElementSource( path, asset.GroupName, 0, 0));
					}
				}
				Apply( builder.ToList());
			}
		}
		protected override void OnContextMenu( GenericMenu contextMenu, int selectedCount)
		{
			base.OnContextMenu( contextMenu, selectedCount);
		}
		protected private override void Dependencies( Finder finder, string assetPath)
		{
			if( m_Finder != null && m_Finder == finder)
			{
				m_DependentExplorer?.Apply( m_Finder, assetPath);
			}
		}
		protected private override Finder finder
		{
			get{ return m_Finder; }
		}
		[SerializeField]
		DependentExplorer m_DependentExplorer;
		[SerializeField]
		Finder m_Finder;
	}
}