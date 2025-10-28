#define WITH_VIEWTYPELIST

using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor.IMGUI.Controls;

namespace Knit.EditorWindow.BundleFinder
{
	[System.Serializable]
	public abstract class Explorer : ISerializationCallbackReceiver
	{
		const TreeView.Column kUseColumn = TreeView.Column.Name | TreeView.Column.Extension |
			TreeView.Column.AssetPath | TreeView.Column.AssetGuid | TreeView.Column.BundleName;
		const TreeView.Column kDefaultColumn = TreeView.Column.Name | TreeView.Column.BundleName;
		
		internal Explorer()
		{
			m_ViewState = new TreeViewState();
			m_HeaderState = TreeView.CreateHeaderState( kUseColumn, kDefaultColumn);
		}
		internal virtual void OnEnable( ClickType clickType)
		{
			if( EditorGUIUtility.isProSkin == false)
			{
			#if WITH_VIEWTYPELIST
				m_ListTexture = "ListView";
				m_TreeTexture = "UnityEditor.SceneHierarchyWindow";
			#endif
			}
			else
			{
			#if WITH_VIEWTYPELIST
				m_ListTexture = "d_ListView";
				m_TreeTexture = "d_UnityEditor.SceneHierarchyWindow";
			#endif
			}
			MultiColumnHeaderState headerState = TreeView.CreateHeaderState( kUseColumn, kDefaultColumn);
			
			if( MultiColumnHeaderState.CanOverwriteSerializedFields( m_HeaderState, headerState) != false)
			{
				MultiColumnHeaderState.OverwriteSerializedFields( m_HeaderState, headerState);
			}
			m_HeaderState = headerState;
			m_SearchFilter ??= new SearchFilter( OnFilterChange);
			
			m_TreeView ??= new TreeView( m_ViewState, new MultiColumnHeader( m_HeaderState), m_SearchFilter);
			m_TreeView.SetClickType( clickType);
			
			m_SearchField ??= new SearchField();
			m_SearchField.downOrUpArrowKeyPressed += m_TreeView.SetFocusAndEnsureSelectedItem;
			
			m_ObjectTypes ??= new PopupList.InputData();
			m_ObjectTypes.onSelectCallback = OnPopupSelect;
			
			for( int i0 = 0; i0 < AssetTypes.kTypeNames.Length; ++i0)
			{
				m_ObjectTypes.NewOrMatchingElement( AssetTypes.kTypeNames[ i0]);
			}
			m_SearchFilter.Change( m_TreeView.searchString);
			Apply( m_Elements);
		}
		internal virtual void OnDisable()
		{
			m_SearchField.downOrUpArrowKeyPressed -= m_TreeView.SetFocusAndEnsureSelectedItem;
		}
		internal void SetClickType( ClickType type)
		{
			m_TreeView.SetClickType( type);
		}
		internal void Clear()
		{
			m_Elements = null;
			m_TreeView.Apply( m_Elements, m_ViewMode);
		}
		internal void Apply( List<Element> src)
		{
			m_Elements = src;
			m_TreeView.Apply( m_Elements, m_ViewMode);
			m_TreeView.ExpandAll();
		}
		internal void OnGUI()
		{
			using( new EditorGUILayout.VerticalScope( GUI.skin.box))
			{
				using( new EditorGUILayout.HorizontalScope( EditorStyles.toolbar))
				{
					OnToolbarGUI();
				}
				using( var scope = new EditorGUILayout.VerticalScope( GUILayout.ExpandHeight( true)))
				{
					OnControlEvent( Event.current);
					m_TreeView.OnGUI( scope.rect);
				}
			}
		}
		protected virtual void OnToolbarGUI()
		{
			string newSearchString = m_SearchField.OnToolbarGUI( 
				m_SearchString, GUILayout.ExpandWidth( true));
			if( m_SearchString != newSearchString)
			{
				m_SearchString = newSearchString;
				m_SearchFilter.Change( m_SearchString);
				m_TreeView.Reload();
			}
			var filterContent = EditorGUIUtility.TrIconContent( 
				(EditorGUIUtility.isProSkin == false)? "FilterByType" : "d_FilterByType", "Search by Type");
			Rect rect = GUILayoutUtility.GetRect( filterContent, EditorStyles.toolbarButton, GUILayout.ExpandWidth( false));
			
			if( EditorGUI.DropdownButton( rect, filterContent,
				FocusType.Passive, EditorStyles.toolbarButton) != false)
			{
				PopupWindow.Show( rect, new PopupList( m_ObjectTypes));
			}
		#if WITH_VIEWTYPELIST
			var viewModeContent = EditorGUIUtility.TrIconContent( 
				(m_ViewMode != ViewMode.Tree)? m_ListTexture : m_TreeTexture, "View Mode");
			
			if( GUILayout.Button( viewModeContent, EditorStyles.toolbarButton, GUILayout.ExpandWidth( false)) != false)
			{
				m_ViewMode = m_ViewMode switch
				{
					ViewMode.Tree => ViewMode.List,
					ViewMode.List => ViewMode.Tree,
					_ => m_ViewMode
				};
				m_TreeView.Apply( m_ViewMode);
			}
		#endif
		}
		internal void ColumnHeaderResizeToFit()
		{
			m_TreeView.multiColumnHeader.ResizeToFit();
		}
		void OnControlEvent( Event ev)
		{
			switch( ev.type)
			{
				case EventType.KeyUp:
				{
					if( ev.keyCode == KeyCode.Return
					||	ev.keyCode == KeyCode.KeypadEnter)
					{
						int selectedCount = m_ViewState.selectedIDs.Count;
						if( selectedCount == 1)
						{
							Element element = m_TreeView.FirstSelectedElements( x => x.CanOpenAsset());
							Dependencies( finder, element.AssetPath);
							ev.Use();
						}
					}
					break;
				}
				case EventType.MouseUp:
				{
					if( ev.button == 1)
					{
						if( m_TreeView.Contains( ev.mousePosition) != false)
						{
							int selectedCount = m_ViewState.selectedIDs.Count;
							if( selectedCount > 0)
							{
								var contextMenu = new GenericMenu();
								OnContextMenu( contextMenu, selectedCount);
								contextMenu.ShowAsContext();
								ev.Use();
							}
						}
					}
					break;
				}
			}
		}
		protected virtual void OnContextMenu( GenericMenu contextMenu, int selectedCount)
		{
			if( selectedCount == 1)
			{
				contextMenu.AddItem( new GUIContent( "Open"), false, () =>
				{
					Element element = m_TreeView.FirstSelectedElements( x => x.CanOpenAsset());
					if( element.Directory != false)
					{
						m_TreeView.SetExpanded( element.id, !m_TreeView.IsExpanded( element.id));
					}
					else
					{
						AssetDatabase.OpenAsset( AssetDatabase.LoadMainAssetAtPath( element.AssetPath));
					}
				});
				contextMenu.AddItem( new GUIContent( "Dependencies"), false, () =>
				{
					Element element = m_TreeView.FirstSelectedElements( x => x.CanOpenAsset());
					Dependencies( finder, element.AssetPath);
				});
				contextMenu.AddItem( new GUIContent( "Show in Explorer"), false, () =>
				{
					Element element = m_TreeView.FirstSelectedElements( x => true);
					EditorUtility.RevealInFinder( element.AssetPath);
				});
			}
			contextMenu.AddItem( new GUIContent( "Copy Path"), false, () =>
			{
				var elements = m_TreeView.SelectSelectedElements( x => x.AssetPath);
				var builder = new System.Text.StringBuilder();
				
				foreach( var element in elements)
				{
					builder.AppendLine( element);
				}
				EditorGUIUtility.systemCopyBuffer = builder.ToString();
			});
			contextMenu.AddItem( new GUIContent( "Copy Guid"), false, () =>
			{
				var elements = m_TreeView.SelectSelectedElements( x => x.AssetGuid);
				var builder = new System.Text.StringBuilder();
				
				foreach( var element in elements)
				{
					builder.AppendLine( element);
				}
				EditorGUIUtility.systemCopyBuffer = builder.ToString();
			});
			if( selectedCount == 1)
			{
				contextMenu.AddItem( new GUIContent( "Ping"), false,
				() =>
				{
					Element element = m_TreeView.FirstSelectedElements( x => x.CanPingObject());
					element?.PingObject( true);
				});
				contextMenu.AddItem( new GUIContent( "Active"), false,
				() =>
				{
					Element element = m_TreeView.FirstSelectedElements( x => x.CanActiveObject());
					element?.ActiveObject( true);
				});
			}
		}
		void OnFilterChange( bool filterValid)
		{
		}
		void OnPopupSelect( PopupList.Element selectElement)
		{
			if( Event.current.control == false)
			{
				foreach( var element in m_ObjectTypes.elements)
				{
					if( element != selectElement)
					{
						element.Selected = false;
					}
				}
			}
			selectElement.Selected = !selectElement.Selected;
			
			IEnumerable<string> selectedDisplayNames = from item in m_ObjectTypes.elements where item.Selected select item.Label;
			
			var builder = new System.Text.StringBuilder();
			
			foreach( var typeName in selectedDisplayNames)
			{
				if( builder.Length > 0)
				{
					builder.Append( " ");
				}
				builder.Append( "t:");
				builder.Append( typeName);
			}
			m_SearchFilter.ToBuildStringPaths( builder);
			m_SearchFilter.ToBuildStringNames( builder);
			
			string newSearchString = builder.ToString();
			
			if( m_SearchString != newSearchString)
			{
				m_SearchString = newSearchString;
				m_SearchFilter.Change( m_SearchString);
				m_TreeView.Reload();
			}
		}
		protected static List<string> GetPaths( string path)
		{
			var paths = new List<string>();
			
			while( string.IsNullOrEmpty( path) == false)
			{
				paths.Add( path);
				path = Path.GetDirectoryName( path).Replace( @"\", "/");
			}
			return paths.OrderBy( x => x).ToList();
		}
		public void OnBeforeSerialize()
		{
			m_SerializableElement.OnBeforeSerialize
			(
				new Element
				{
					ChildElements = m_Elements,
				}
			);
		}
		public void OnAfterDeserialize()
		{
			Element rootElement = m_SerializableElement.OnAfterDeserialize();
			m_Elements = rootElement.ChildElements;
		}
		protected private System.Action<Element> OnDoubleClickedItem
		{
			set{ m_TreeView.OnDoubleClickedItem = value;}
		}
		protected private virtual Finder finder
		{
			get;
		}
		protected private abstract void Dependencies( Finder finder, string assetPath);
		
		[SerializeField]
		TreeViewState m_ViewState;
		[SerializeField]
		ViewMode m_ViewMode;
		[SerializeField]
		MultiColumnHeaderState m_HeaderState;
		[SerializeField]
        SerializableElementRoot m_SerializableElement;
		[SerializeField]
		string m_SearchString;
		
		[System.NonSerialized]
		SearchField m_SearchField;
		[System.NonSerialized]
		SearchFilter m_SearchFilter;
		[System.NonSerialized]
		List<Element> m_Elements;
		[System.NonSerialized]
		TreeView m_TreeView;
		[System.NonSerialized]
		PopupList.InputData m_ObjectTypes;
		
	#if WITH_VIEWTYPELIST
		[System.NonSerialized]
		string m_ListTexture;
		[System.NonSerialized]
		string m_TreeTexture;
	#endif
	}
}