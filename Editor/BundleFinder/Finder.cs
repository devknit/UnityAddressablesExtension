
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline;
using UnityEditor.Build.Pipeline.Tasks;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEngine;
using UnityEngine.AddressableAssets.Initialization;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.AddressableAssets.Build.BuildPipelineTasks;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace Knit.EditorWindow.BundleFinder
{
	[System.Serializable]
	public sealed class Finder : ISerializationCallbackReceiver
	{
		public static Finder Analyze()
		{
			if( BuildUtility.CheckModifiedScenesAndAskToSave() != false)
			{
				var instance = new Finder();
				
				if( instance.Analyze( AddressableAssetSettingsDefaultObject.Settings) == ReturnCode.Success)
				{
					return instance;
				}
			}
			return null;
		}
		public static Finder LoadCache()
		{
			string filePath = GetAnalyzeFilePath();
			
			if( File.Exists( filePath) != false)
			{
				try
				{
					EditorUtility.DisplayProgressBar( "Dependences", "Loading...", 0.0f);
					var instance = JsonUtility.FromJson<Finder>( File.ReadAllText( filePath));
					if( instance != null)
					{
						instance.Mapping();
						return instance;
					}
				}
				catch( System.Exception e)
				{
					Debug.LogError( e);
				}
				finally
				{
					EditorUtility.ClearProgressBar();
				}
			}
			return null;
		}
		public static void ShowInDirectory()
		{
			string directory = GetAnalyzeDirectory();
			
			if( Directory.Exists( directory) == false)
			{
				Directory.CreateDirectory( directory);
			}
			EditorUtility.RevealInFinder( GetAnalyzeFilePath());
		}
		public Dictionary<string, AssetDependency> Dependences( string key)
		{
			var caches = new Dictionary<string, AssetDependency>();
			
			if( (AssetDictionary?.TryGetValue( key, out AssetKey assetKey) ?? false) != false)
			{
				Dependences( caches, assetKey.BundleName);
			}
			return caches;
		}
		void Dependences( Dictionary<string, AssetDependency> caches, string bundleName)
		{
			if( BundleDictionary.TryGetValue( bundleName, out Bundle bundle) != false)
			{
				if( caches.TryGetValue( bundleName, out AssetDependency cache) == false)
				{
					caches.Add( bundleName, new AssetDependency
					{
						GroupName = bundle.GroupName,
						BundleName = bundle.BundleName,
						Assets = bundle.Assets.OrderBy( x => x).ToList()
					});
				#if false
					var dependencies = new HashSet<string>();
					
					foreach( var asset in bundle.Assets)
					{
						if( AssetDictionary.TryGetValue( asset, out AssetKey assetKey) != false)
						{
							foreach( var dependency in assetKey.Dependencis)
							{
								if( AssetDictionary.ContainsKey( dependency) != false)
								{
									dependencies.Add( dependency);
								}
							}
						}
					}
					dependencies.UnionWith( bundle.Dependencies);
					
					foreach( var dependency in dependencies)
					{
						Dependences( caches, dependency);
					}
				#else
					foreach( var dependency in bundle.Dependencies)
					{
						Dependences( caches, dependency);
					}
				#endif
				}
			}
		}
		Finder()
		{
		}
		ReturnCode Analyze( AddressableAssetSettings settings)
		{
			var bundleToAssetGroup = new Dictionary<string, string>();
			var allBundleInputDefs = new List<AssetBundleBuild>();
			var assetEntries = new List<AddressableAssetEntry>();
			
			for( int groupIndex = 0; groupIndex < settings.groups.Count; ++groupIndex)
			{
				AddressableAssetGroup group = settings.groups[ groupIndex];
				
				if( group == null)
				{
					continue;
				}
				var schema = group.GetSchema<BundledAssetGroupSchema>();
				
				if( schema != null && schema.IncludeInBuild != false)
				{
					var bundleInputDefinitions = new List<AssetBundleBuild>();
					assetEntries.AddRange( BuildScriptPackedMode.PrepGroupBundlePacking( group, bundleInputDefinitions, schema));
					
					for( int i0 = 0; i0 < bundleInputDefinitions.Count; ++i0)
					{
						if( bundleToAssetGroup.ContainsKey( bundleInputDefinitions[ i0].assetBundleName) != false)
						{
							bundleInputDefinitions[ i0] = CreateUniqueBundle( bundleInputDefinitions[ i0], bundleToAssetGroup);
						}
						bundleToAssetGroup.Add( bundleInputDefinitions[ i0].assetBundleName, schema.Group.Guid);
					}
					allBundleInputDefs.AddRange( bundleInputDefinitions);
				}
			}
			if( allBundleInputDefs == null || allBundleInputDefs.Count == 0)
			{
				return ReturnCode.SuccessNotRun;
			}
			var runtimeData = new ResourceManagerRuntimeData
			{
				LogResourceManagerExceptions = settings.buildSettings.LogResourceManagerExceptions
			};
			var aaContext = new AddressableAssetsBuildContext
			{
				Settings = settings,
				runtimeData = runtimeData,
				bundleToAssetGroup = bundleToAssetGroup,
				locations = new List<ContentCatalogDataEntry>(),
				providerTypes = new HashSet<System.Type>(),
				assetEntries = new List<AddressableAssetEntry>(),
				assetGroupToBundles = new Dictionary<AddressableAssetGroup, List<string>>()
			};
			var context = new AddressablesDataBuilderInput( settings);
			var buildTarget = context.Target;
			var buildTargetGroup = context.TargetGroup;
			var buildParams = new AddressableAssetsBundleBuildParameters( 
				settings, bundleToAssetGroup, buildTarget,
				buildTargetGroup, settings.buildSettings.bundleBuildPath);
			var builtinShaderBundleName =
				settings.DefaultGroup.Name.ToLower().Replace( " ", "")
					.Replace( '\\', '/').Replace( "//", "/") + "_unitybuiltinshaders.bundle";
			
			var buildTasks = new List<IBuildTask>();
			
			// Setup
			buildTasks.Add( new SwitchToBuildPlatform());
			buildTasks.Add( new RebuildSpriteAtlasCache());
			
			// Player Scripts
			buildTasks.Add( new BuildPlayerScripts());
			
			// Dependency
			buildTasks.Add( new CalculateSceneDependencyData());
			buildTasks.Add( new CalculateAssetDependencyData());
			buildTasks.Add( new StripUnusedSpriteSources());
			buildTasks.Add( new CreateBuiltInShadersBundle( builtinShaderBundleName));
			
			// Packing
			buildTasks.Add( new GenerateBundlePacking());
			buildTasks.Add( new UpdateBundleObjectLayout());
			
			buildTasks.Add( new GenerateBundleCommands());
			buildTasks.Add( new GenerateSubAssetPathMaps());
			buildTasks.Add( new GenerateBundleMaps());
			buildTasks.Add( new GenerateLocationListsTask());
			
			var extractDataTask = new ExtractDataTask();
			buildTasks.Add( extractDataTask);
			
			ReturnCode exitCode;
			try
			{
				exitCode = ContentPipeline.BuildAssetBundles( buildParams, 
					new BundleBuildContent( allBundleInputDefs), out var buildResults, buildTasks, aaContext);
				
				if( exitCode == ReturnCode.Success)
				{
					Collections( aaContext, extractDataTask);
					
					string directory = GetAnalyzeDirectory();
					string filePath = GetAnalyzeFilePath();
					
					if( Directory.Exists( directory) == false)
					{
						Directory.CreateDirectory( directory);
					}
					File.WriteAllText( filePath,JsonUtility.ToJson( this, true));
				}
			}
			catch( System.Exception e)
			{
				Debug.LogError( e);
				exitCode = ReturnCode.Exception;
			}
			finally
			{
				EditorUtility.ClearProgressBar();
			}
			return exitCode;
		}
		void Mapping()
		{
			if( Assets != null && Bundles != null)
			{
				AssetDictionary = Assets.ToDictionary( x => x.Path, x => x);
				BundleDictionary = Bundles.ToDictionary( x => x.BundleName, x => x);
			}
		}
		void Collections( AddressableAssetsBuildContext aaContext, ExtractDataTask extractDataTask)
		{
			var assetKeys = new Dictionary<string, AssetKey>();
			var bundles = new Dictionary<string, Bundle>();
			float count = extractDataTask.WriteData.AssetToFiles.Count;
			float index = 0;
			
			foreach( var assetToFile in extractDataTask.WriteData.AssetToFiles)
			{
				string file = assetToFile.Value[ 0];
				string bundleName = extractDataTask.WriteData.FileToBundle[ file];
				string progressName = bundleName;
				
				if( TryCreateAsset<AssetKey>( out var assetKey, aaContext, extractDataTask, assetToFile.Key) != false)
				{
					assetKeys[ assetKey.Path] = assetKey;
					progressName = Path.GetFileName( assetKey.Path);
				}
				if( EditorUtility.DisplayCancelableProgressBar( 
					"Collections", $"[{index:F0}/{count:F0}] {progressName}", index / count) != false)
				{
					break;
				}
				var dependencies = new HashSet<string>();
				var assets = new HashSet<string>();
				
				dependencies.UnionWith( assetToFile.Value.Select( x => extractDataTask.WriteData.FileToBundle[ x]));
				dependencies.Remove( bundleName);
				
				foreach( var x in extractDataTask.WriteData.FileToObjects[ file])
				{
					if( TryCreateAsset<Asset>( out var asset, aaContext, extractDataTask, x.guid, x.filePath) != false)
					{
						if( string.IsNullOrEmpty( asset.BundleName) == false)
						{
							assets.Add( asset.Path);
						}
					}
				}
				if( bundles.TryGetValue( bundleName, out Bundle bundle) == false)
				{
					string groupName = bundleName;
					
					if( aaContext.bundleToAssetGroup.TryGetValue( bundleName, out string groupGUID) != false)
					{
						AddressableAssetGroup group = aaContext.Settings.FindGroup( x => x != null && x.Guid == groupGUID);
						
						if( group != null)
						{
							string[] bundleNameSegments = bundleName.Split( '_');
							bundleNameSegments[ 0] = group.Name.Replace( " ", "").Replace( '\\', '/').Replace( "//", "/").ToLower();
							groupName = Path.ChangeExtension( string.Join( "_", bundleNameSegments), string.Empty).TrimEnd( '.').Replace( '/', '$').Replace( '.', ',');
						}
					}
					bundles.Add( bundleName, new Bundle
					{
						GroupName = groupName,
						BundleName = bundleName,
						Dependencies = dependencies.ToList(),
						Assets = assets.ToList()
					});
				}
				else
				{
					dependencies.UnionWith( bundle.Dependencies);
					bundle.Dependencies = dependencies.ToList();
					assets.UnionWith( bundle.Assets);
					bundle.Assets = assets.ToList();
				}
				index += 1;
			}
			Assets = assetKeys.Values.OrderBy( x => x.Path).ToList();
			Bundles = bundles.Values.OrderBy( x => x.BundleName).ToList();
			Mapping();
		}
		static bool TryCreateAsset<T>( out T asset, AddressableAssetsBuildContext aaContext, ExtractDataTask extractDataTask, GUID guid, string filePath=null) where T : Asset, new()
		{
			string assetPath = AssetDatabase.GUIDToAssetPath( guid.ToString());
			
			if( string.IsNullOrEmpty( assetPath) == false)
			{
				asset = new T
				{
					Path = assetPath
				};
				if( extractDataTask.WriteData.AssetToFiles.TryGetValue( guid, out var values) != false)
				{
					string file = values.FirstOrDefault();
					
					if( string.IsNullOrEmpty( file) == false)
					{
						if( extractDataTask.WriteData.FileToBundle.TryGetValue( file, out string bundleName) != false)
						{
							string groupName = bundleName;
							
							if( aaContext.bundleToAssetGroup.TryGetValue( bundleName, out string groupGUID) != false)
							{
								AddressableAssetGroup group = aaContext.Settings.FindGroup( x => x != null && x.Guid == groupGUID);
								
								if( group != null)
								{
									string[] bundleNameSegments = bundleName.Split( '_');
									bundleNameSegments[ 0] = group.Name.Replace( " ", "").Replace( '\\', '/').Replace( "//", "/").ToLower();
									groupName = Path.ChangeExtension( string.Join( "_", bundleNameSegments), string.Empty).TrimEnd( '.').Replace( '/', '$').Replace( '.', ',');
								}
							}
							asset.GroupName = groupName;
							asset.BundleName = bundleName;
						}
					}
				}
				if( asset is AssetKey assetKey)
				{
					SetAssetDependencis( extractDataTask, guid, assetKey);
				}
				return true;
			}
			else if( string.IsNullOrEmpty( filePath) == false)
			{
				asset = new T
				{
					Path = filePath
				};
				if( asset is AssetKey assetKey)
				{
					SetAssetDependencis( extractDataTask, guid, assetKey);
				}
				return true;
			}
			asset = null;
			return false;
		}
		static void SetAssetDependencis( ExtractDataTask extractDataTask, GUID guid, AssetKey assetKey)
		{
			IEnumerable<ObjectIdentifier> referencedObjects = null;
			
			if( extractDataTask.DependencyData.AssetInfo.TryGetValue( guid, out var assetInfo) != false)
			{
				referencedObjects = assetInfo.referencedObjects;
			}
			else if( extractDataTask.DependencyData.SceneInfo.TryGetValue( guid, out var sceneInfo) != false)
			{
				referencedObjects = sceneInfo.referencedObjects;
			}
			if( referencedObjects != null)
			{
				var dependencis = new HashSet<string>();
				
				foreach( var referencedObject in referencedObjects)
				{
					string assetPath = AssetDatabase.GUIDToAssetPath( referencedObject.guid.ToString());
					
					if( string.IsNullOrEmpty( assetPath) != false)
					{
						assetPath = referencedObject.filePath;
					}
					dependencis.Add( assetPath);
				}
				assetKey.Dependencis = dependencis.OrderBy( x => x).ToList();
			}
		} 
		static AssetBundleBuild CreateUniqueBundle( AssetBundleBuild bid, Dictionary<string, string> bundleToAssetGroup)
		{
			int count = 1;
			var newName = bid.assetBundleName;
			
			while( bundleToAssetGroup.ContainsKey( newName) && count < 1000)
			{
				newName = bid.assetBundleName.Replace( ".bundle", string.Format( "{0}.bundle", count++));
			}
			return new AssetBundleBuild
			{
				assetBundleName = newName,
				addressableNames = bid.addressableNames,
				assetBundleVariant = bid.assetBundleVariant,
				assetNames = bid.assetNames
			};
		}
		public static string GetAnalyzeDirectory()
		{
			return Path.Combine( UnityEngine.Application.dataPath, 
				"../Library/com.unity.addressables/BundleDependencis").Replace( @"\", "/");
		}
		static string GetAnalyzeFilePath()
		{
			return Path.Combine( GetAnalyzeDirectory(), "AnalyzeCache.json").Replace( @"\", "/");
		}
		public void OnBeforeSerialize()
		{
		}
		public void OnAfterDeserialize()
		{
			Mapping();
		}
		[System.Serializable]
		public class Asset
		{
			public string Path;
			public string GroupName;
			public string BundleName;
		}
		[System.Serializable]
		public sealed class AssetKey : Asset
		{
			public List<string> Dependencis = new();
		}
		[System.Serializable]
		public sealed class Bundle
		{
			public string GroupName;
			public string BundleName;
			public List<string> Dependencies;
			public List<string> Assets;
		}
		[System.Serializable]
		public sealed class AssetDependency
		{
			public string GroupName;
			public string BundleName;
			public List<string> Assets;
		}
		public IReadOnlyDictionary<string, AssetKey> assets
		{
			get{ return AssetDictionary; }
		}
		public IReadOnlyDictionary<string, Bundle> bundles
		{
			get{ return BundleDictionary; }
		}
		[SerializeField]
		List<AssetKey> Assets;
		[SerializeField]
		List<Bundle> Bundles;
		
		[System.NonSerialized]
		Dictionary<string, AssetKey> AssetDictionary;
		[System.NonSerialized]
		Dictionary<string, Bundle> BundleDictionary;
	}
}