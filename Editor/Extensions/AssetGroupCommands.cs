
using UnityEngine;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;

namespace Knit.Addressables
{
	static class AssetGroupCommands
	{
		[InitializeOnLoadMethod]
		static void Registers()
		{
			AddressableAssetSettings.RegisterCustomAssetEntryCommand( "Create New Group/Packet Assets Insert", (entries) => 
			{
				var baseGroup = entries.FirstOrDefault()?.parentGroup;
				if( baseGroup != null)
				{
					CreateAssetGroup( baseGroup);
					Utility.RepaintAddressableAssetsWindow();
				}
			});
			AddressableAssetSettings.RegisterCustomAssetGroupCommand( "Create New Group/Packet Assets Insert", (groups) => 
			{
				foreach( var group in groups)
				{
					CreateAssetGroup( group);
				}
				Utility.RepaintAddressableAssetsWindow();
			});
			AddressableAssetSettings.RegisterCustomAssetEntryCommand( "Path Addressable Names", PathAddressableName);
			AddressableAssetSettings.RegisterCustomAssetGroupCommand( "Path Addressable Names", (groups) =>
			{
				foreach( var group in groups)
				{
					PathAddressableName( group.entries);
				}
			});
			AddressableAssetSettings.RegisterCustomAssetEntryCommand( "Smart Addressable Names", SmartAddressableName);
			AddressableAssetSettings.RegisterCustomAssetGroupCommand( "Smart Addressable Names", (groups) =>
			{
				foreach( var group in groups)
				{
					SmartAddressableName( group.entries);
				}
			});
			AddressableAssetSettings.RegisterCustomAssetGroupCommand( "Sort Entries", (groups) => 
			{
				foreach( var group in groups)
				{
					Utility.SortAssetEntry( group);
				}
				Utility.RepaintAddressableAssetsWindow();
			});
		}
		static void CreateAssetGroup( AddressableAssetGroup baseGroup)
		{
			if( baseGroup != null)
			{
				var newGroup = Utility.CreateAssetGroup( null, null, null);
				Utility.SortAssetGroup( null, 
					(x) => x == baseGroup || x == newGroup, (groups) =>
					{
						return groups.OrderBy( x => 
						{
							if( x != newGroup)
							{
								return " " + x.Name;
							}
							return x.Name;
						});
					});
			}
		}
		static void PathAddressableName( IEnumerable<AddressableAssetEntry> entries)
		{
			foreach( var entry in entries)
			{
				entry.SetAddress( entry.AssetPath);
			}
		}
		static void SmartAddressableName( IEnumerable<AddressableAssetEntry> entries)
		{
			foreach( var entry in entries)
			{
				switch( entry.MainAsset?.GetType().ToString())
				{
					case "UnityEngine.Texture2D":
					{
						if( AssetDatabase.LoadAssetAtPath<Sprite>( entry.AssetPath) != null)
						{
							entry.SetAddress( $"Sprite/{Path.GetFileNameWithoutExtension( entry.AssetPath)}");
						}
						break;
					}
					case "SpriteDicing.DicedSpriteAtlas":
					case "Gear.Character.DicedSpriteAtlas":
					{
						entry.SetAddress( $"Diced/{Path.GetFileNameWithoutExtension( entry.AssetPath)}");
						break;
					}
					case "UnityEngine.Shader":
					{
						entry.SetAddress( $"Shader/{Path.GetFileNameWithoutExtension( entry.AssetPath)}");
						break;
					}
					case "UnityEngine.U2D.SpriteAtlas":
					{
						entry.SetAddress( $"Atlas/{Path.GetFileNameWithoutExtension( entry.AssetPath)}");
						break;
					}
					default:
					{
						entry.SetAddress( Path.GetFileNameWithoutExtension( entry.AssetPath));
						break;
					}
				}
			}
		}
	}
}