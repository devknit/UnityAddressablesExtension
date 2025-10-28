
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace Knit.EditorWindow.BundleFinder
{
	[System.Serializable]
	public sealed class DependentExplorer : Explorer
	{
		internal DependentExplorer()
		{
		}
		internal void Apply( Finder finder, string key)
		{
			m_Finder = finder;
			var builder = new ElementBuilder();
			
			if( m_Finder != null)
			{
				EditorUtility.DisplayProgressBar( "Dependences", "Collection...", 0.0f);
				Dictionary<string, Finder.AssetDependency> 
					assetDependencies = m_Finder.Dependences( key);
					
				foreach( var bundle in assetDependencies.Values)
				{
					if( bundle.Assets.Count > 0)
					{
						foreach( var assetPath in bundle.Assets)
						{
							builder.Append( new ElementSource( $"<{bundle.GroupName}>/{assetPath}", bundle.GroupName, 0, 0));
						}
					}
				}
				foreach( var bundle in assetDependencies.Values)
				{
					if( bundle.Assets.Count > 0)
					{
						foreach( var assetPath in bundle.Assets)
						{
							if( m_Finder.assets.TryGetValue( 
								assetPath, out Finder.AssetKey assetKey) != false)
							{
								foreach( var dependentAssetPath in assetKey.Dependencis)
								{
									if( m_Finder.assets.ContainsKey( dependentAssetPath) == false)
									{
										if( dependentAssetPath.Contains( "Resources") != false)
										{
											Debug.Log( "");
										}
										builder.Append( new ElementSource( $"<{bundle.GroupName}>/{dependentAssetPath}", bundle.GroupName, 0, 0));
									}
								}
							}
						}
					}
				}
				EditorUtility.ClearProgressBar();
			}
			Apply( builder.ToList());
		}
		protected override void OnContextMenu( GenericMenu contextMenu, int selectedCount)
		{
			base.OnContextMenu( contextMenu, selectedCount);
		}
		protected private override void Dependencies( Finder finder, string assetPath)
		{
			Apply( finder, assetPath);
		}
		protected private override Finder finder
		{
			get{ return m_Finder; }
		}
		[SerializeField]
		Finder m_Finder;
	}
}