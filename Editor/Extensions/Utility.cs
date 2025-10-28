
using UnityEngine;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;

namespace Knit.Addressables
{
	public static class Utility
	{
		public static AddressableAssetGroup CreateAssetGroup( 
			this AddressableAssetSettings settings, 
			string groupName, IEnumerable<string> assetGUIDs)
		{
			return CreateAssetGroup( settings, groupName, assetGUIDs, (entry, assetPath) => entry.SetAddress( Path.GetFileNameWithoutExtension( assetPath)));
		}
		public static AddressableAssetGroup CreateAssetGroup( 
			this AddressableAssetSettings settings, 
			string groupName, IEnumerable<string> assetGUIDs, 
			Action<AddressableAssetEntry, string> onAssetEntry)
		{
			AddressableAssetGroup assetGroup = null;
			
			if( settings == null)
			{
				settings = AddressableAssetSettingsDefaultObject.Settings;
			}
			if( settings != null && settings.GetGroupTemplateObject( 0) is AddressableAssetGroupTemplate template)
			{
				if( string.IsNullOrEmpty( groupName) != false)
				{
					groupName = template.Name;
				}
				else
				{
					assetGroup = settings.groups.FirstOrDefault( x => x.Name == groupName);
				}
				if( assetGroup == null)
				{
					assetGroup = settings.CreateGroup( groupName, false, false, true, null, template.GetTypes());
					template.ApplyToAddressableAssetGroup( assetGroup);
				}
				if( assetGroup != null && assetGUIDs != null)
				{
					foreach( var assetGUID in assetGUIDs)
					{
						string assetPath = AssetDatabase.GUIDToAssetPath( assetGUID);
						
						if( string.IsNullOrEmpty( assetPath) == false)
						{
							AddressableAssetEntry entry = settings.CreateOrMoveEntry( assetGUID, assetGroup);
							onAssetEntry?.Invoke( entry, assetPath);
						}
					}
				}
			}
			return assetGroup;
		}
		public static void SortAssetGroup( this AddressableAssetSettings settings, string prefixGroupName)
		{
			SortAssetGroup( settings, (group) => group.Name.StartsWith( prefixGroupName), (groups) => groups.OrderBy( x => x.Name));
		}
		public static void SortAssetGroup( 
			this AddressableAssetSettings settings, 
			Func<AddressableAssetGroup, bool> onTargetGroup, 
			Func<IEnumerable<AddressableAssetGroup>, IEnumerable<AddressableAssetGroup>> onGroupOrder)
		{
			if( settings == null)
			{
				settings = AddressableAssetSettingsDefaultObject.Settings;
			}
			if( settings != null)
			{
				var assetGroups = new List<AddressableAssetGroup>();
				AddressableAssetGroup assetGroup;
				int insertIndex = int.MaxValue;
				
				for( int i0 = settings.groups.Count - 1; i0 >= 0; --i0)
				{
					assetGroup = settings.groups[ i0];
					
					if( (onTargetGroup?.Invoke( assetGroup) ?? false) != false)
					{
						if( insertIndex > i0)
						{
							insertIndex = i0;
						}
						assetGroups.Add( assetGroup);
						settings.groups.RemoveAt( i0);
					}
				}
				if( assetGroups.Count > 0)
				{
					var groups = onGroupOrder?.Invoke( assetGroups) ?? assetGroups;
					
					if( groups != null)
					{
						settings.groups.InsertRange( insertIndex, groups);
					}
				}
			}
		}
		public static void SortAssetEntry( AddressableAssetGroup assetGroup)
		{
			assetGroup.SetSerializeEntries( assetGroup.entries.OrderBy( x => 
			{
				return x.address switch
				{
					{ } when x.address.StartsWith( "Assets/") => 1,
					{ } when x.address.StartsWith( "Packages/") => 2,
					_ => 0
				};
			}).ThenBy( x => x.IsScene? 0 : 1).ThenBy( x => x.address).ToList());
		}
		public static void SetSerializeEntries( this AddressableAssetGroup assetGroup, List<AddressableAssetEntry> assetEntries)
		{
			if( assetGroup != null)
			{
				FieldInfo serializeEntries = assetGroup.GetType().GetField( 
					"m_SerializeEntries", BindingFlags.NonPublic | BindingFlags.Instance);
				serializeEntries.SetValue( assetGroup, assetEntries);
				assetGroup.OnAfterDeserialize();
				EditorUtility.SetDirty( assetGroup);
				AssetDatabase.SaveAssetIfDirty( assetGroup);
			}
		}
		public static void OpenAddressableAssetWindow()
		{
			EditorApplication.ExecuteMenuItem( "Window/Asset Management/Addressables/Groups");
		}
		public static void RepaintAddressableAssetsWindow()
		{
			const string kAssemblyName = "Unity.Addressables.Editor";
			const string kWindowTypeName = "UnityEditor.AddressableAssets.GUI.AddressableAssetsWindow";
			
			var assembly = Assembly.Load( kAssemblyName);
			var windowType = assembly.GetType( kWindowTypeName);
			var windows = Resources.FindObjectsOfTypeAll( windowType);
			
			if( windows.Length > 0 && windows[ 0] is UnityEditor.EditorWindow window)
			{
				const BindingFlags kBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
				const string kGroupEditorTypeName = "UnityEditor.AddressableAssets.GUI.AddressableAssetsSettingsGroupEditor";
				
				var groupEditorType = assembly.GetType( kGroupEditorTypeName);
				var groupEditorField = windowType.GetField( "m_GroupEditor", kBindingFlags);
				var method = groupEditorType.GetMethod( "Reload", kBindingFlags);
				var groupEditor = groupEditorField.GetValue( window);
				method.Invoke( groupEditor, new object[ 0]);
				window.Repaint();
			}
		}
		public static void ForEachBundledAssetGroupSchema( 
			this AddressableAssetSettings settings, 
			Action<BundledAssetGroupSchema> callback)
		{
			foreach( AddressableAssetGroup group in settings.groups)
			{
				foreach( var schema in group.Schemas)
				{
					if( schema is BundledAssetGroupSchema groupSchema)
					{
						callback?.Invoke( groupSchema);
					}
				}
			}
		}
	}
}