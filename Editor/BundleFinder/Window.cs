
using UnityEngine;
using UnityEditor;

namespace Knit.EditorWindow.BundleFinder
{
	sealed class Window : MDIEditorWindow
	{
		[MenuItem( "Tools/Bundle Finder/Open", priority = 4)]
		static void Open()
		{
			var window = CreateWindow<Window>( null, "Bundle Finder");
			window.Show();
		}
		[MenuItem( "Tools/Bundle Finder/Analyze", priority = 5)]
		static void Analyze()
		{
			var finder = Finder.Analyze();
			
			if( finder != null)
			{
				var window = CreateWindow<Window>( null, "Bundle Finder");
				window.Show();
				window.m_RequestLoadCache = true;
			}
		}
		[MenuItem( "Tools/Bundle Finder/Load Cache", priority = 5)]
		static void LoadCache()
		{
			var window = CreateWindow<Window>( null, "Bundle Finder");
			window.Show();
			window.m_RequestLoadCache = true;
		}
		protected override void OnEnable()
		{
			base.OnEnable();
			
			if( m_DependentExplorer != null)
			{
				m_DependentExplorer.OnEnable( m_ClickType);
				m_DependentExplorer.ColumnHeaderResizeToFit();
			}
			if( m_AssetExplorer != null)
			{
				m_AssetExplorer.OnEnable( m_ClickType);
				m_AssetExplorer.ColumnHeaderResizeToFit();
				m_AssetExplorer.SetDependentExplorer( m_DependentExplorer);
			}
		}
		protected override void OnDisable()
		{
			m_AssetExplorer?.OnDisable();
			m_DependentExplorer?.OnDisable();
			base.OnDisable();
		}
		protected override void OnDrawToolBar()
		{
			if( GUILayout.Button( "Analyze", EditorStyles.toolbarButton) != false)
			{
				m_AssetExplorer.Apply( Finder.Analyze());
			}
			if( GUILayout.Button( "Load Last Report", EditorStyles.toolbarButton) != false)
			{
				m_AssetExplorer.Apply( Finder.LoadCache());
			}
			if( GUILayout.Button( "Show In Directory", EditorStyles.toolbarButton) != false)
			{
				Finder.ShowInDirectory();
			}
			GUILayout.FlexibleSpace();
			
			var newClickType = (ClickType)EditorGUILayout.Popup( 
				(int)m_ClickType, kClickTypes, EditorStyles.toolbarPopup, GUILayout.Width( 120));
			if( m_ClickType != newClickType)
			{
				m_DependentExplorer?.SetClickType( newClickType);
				m_AssetExplorer?.SetClickType( newClickType);
				m_ClickType = newClickType;
			}
		}
		[SubWindow( "Asset", SubWindowIcon.Project)]
		void OnAssetBundleGUI( Rect rect)
		{
			if( m_DependentExplorer == null)
			{
				m_DependentExplorer = new DependentExplorer();
				m_DependentExplorer.OnEnable( m_ClickType);
				m_DependentExplorer.ColumnHeaderResizeToFit();
			}
			if( m_AssetExplorer == null)
			{
				m_AssetExplorer = new AssetExplorer();
				m_AssetExplorer.OnEnable( m_ClickType);
				m_AssetExplorer.ColumnHeaderResizeToFit();
				m_AssetExplorer.SetDependentExplorer( m_DependentExplorer);
			}
			if( m_RequestLoadCache != false)
			{
				m_AssetExplorer.Apply( Finder.LoadCache());
				m_DependentExplorer.Clear();
				m_RequestLoadCache = false;
			}
			GUILayout.BeginArea( rect);
			{
				m_AssetExplorer.OnGUI();
			}
			GUILayout.EndArea();
		}
		[SubWindow( "Dependent", SubWindowIcon.Search)]
		void OnDependenciesGUI( Rect rect)
		{
			if( m_DependentExplorer == null)
			{
				m_DependentExplorer = new DependentExplorer();
				m_DependentExplorer.OnEnable( m_ClickType);
				m_DependentExplorer.ColumnHeaderResizeToFit();
			}
			if( m_AssetExplorer == null)
			{
				m_AssetExplorer = new AssetExplorer();
				m_AssetExplorer.OnEnable( m_ClickType);
				m_AssetExplorer.ColumnHeaderResizeToFit();
				m_AssetExplorer.SetDependentExplorer( m_DependentExplorer);
			}
			if( m_RequestLoadCache != false)
			{
				m_AssetExplorer.Apply( Finder.LoadCache());
				m_DependentExplorer.Clear();
				m_RequestLoadCache = false;
			}
			GUILayout.BeginArea( rect);
			{
				m_DependentExplorer.OnGUI();
			}
			GUILayout.EndArea();
		}
		static readonly string[] kClickTypes = new []
		{
			"None", 
			"Ping", "Ping - file only", 
			"Active", "Active - file only"
		};
		[SerializeField]
		AssetExplorer m_AssetExplorer;
		[SerializeField]
		DependentExplorer m_DependentExplorer;
		[SerializeField]
		ClickType m_ClickType = ClickType.None;
		
		bool m_RequestLoadCache;
	}
}