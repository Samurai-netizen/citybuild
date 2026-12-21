#nullable enable

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CityBuilder.Client.Editor
{
    /// <summary>
    /// Builds a signed Android release APK headless (M1-14 part A, <c>docs/BUILD.md</c>): IL2CPP, ARM64, no Development flag,
    /// version and build number from <c>client/CityBuilder/release-config.json</c>, production HTTPS URL from <c>PROD_SERVER_URL</c>,
    /// and signing keystore credentials from environment variables (never stored in the repository). Writes
    /// <c>Builds/Android/release-manifest.json</c> for <c>scripts/dev/check-release-build.sh</c>.
    /// </summary>
    public static class ReleaseBuild
    {
        /// <summary>Path to the single-source release configuration relative to the Unity project root.</summary>
        public const string ConfigRelativePath = "release-config.json";

        /// <summary>Path to the built release APK relative to the Unity project root.</summary>
        public const string OutputApkRelativePath = "Builds/Android/CityBuilder-release.apk";

        /// <summary>Path to the release manifest written next to the APK, relative to the Unity project root.</summary>
        public const string OutputManifestRelativePath = "Builds/Android/release-manifest.json";

        /// <summary>Asset path of the runtime API settings ScriptableObject.</summary>
        private const string ApiSettingsAssetPath = "Assets/_Project/Resources/Config/ApiClientSettings.asset";

        /// <summary>Deserialized shape of <c>client/CityBuilder/release-config.json</c>.</summary>
        [Serializable]
        private sealed class ReleaseConfigData
        {
            /// <summary>Semantic version string (for example <c>0.1.0</c>).</summary>
            public string version = string.Empty;

            /// <summary>Monotonic Android versionCode integer.</summary>
            public int buildNumber;

            /// <summary>Android application identifier (package name).</summary>
            public string applicationIdentifier = string.Empty;

            /// <summary>Minimum Android API level (26 = Android 8.0, decision G32).</summary>
            public int minSdkVersion;

            /// <summary>Target Android API level required by RuStore.</summary>
            public int targetSdkVersion;

            /// <summary>Maximum permitted APK size in megabytes.</summary>
            public int maxApkSizeMb;
        }

        /// <summary>JSON manifest emitted beside the built release APK for <c>scripts/dev/check-release-build.sh</c>.</summary>
        [Serializable]
        private sealed class ReleaseManifestData
        {
            /// <summary>Version stamped into the APK.</summary>
            public string version = string.Empty;

            /// <summary>Android versionCode stamped into the APK.</summary>
            public int buildNumber;

            /// <summary>Android application identifier stamped into the APK.</summary>
            public string applicationIdentifier = string.Empty;

            /// <summary>Production HTTPS server URL baked into the APK.</summary>
            public string serverUrl = string.Empty;

            /// <summary>Whether plain HTTP is permitted in this release build (always false).</summary>
            public bool allowHttp;

            /// <summary>Whether the Development build flag was enabled (always false).</summary>
            public bool developmentBuild;

            /// <summary>Whether dev login is compiled into this release build (always false).</summary>
            public bool includesDevLogin;

            /// <summary>Scripting backend used (<c>IL2CPP</c>).</summary>
            public string scriptingBackend = string.Empty;

            /// <summary>Target CPU architectures (<c>ARM64</c>).</summary>
            public string targetArchitectures = string.Empty;

            /// <summary>Minimum Android SDK level.</summary>
            public int minSdkVersion;

            /// <summary>Target Android SDK level.</summary>
            public int targetSdkVersion;

            /// <summary>Whether signed with an external release keystore.</summary>
            public bool signed;

            /// <summary>APK path relative to <c>client/CityBuilder/</c>.</summary>
            public string apkPath = string.Empty;

            /// <summary>Actual built APK size in bytes.</summary>
            public long apkSizeBytes;
        }

        /// <summary>Headless entry point invoked by <c>scripts/dev/build-android-release.sh</c>; exits 0 on success, 1 on failure.</summary>
        public static void BuildFromCommandLine()
        {
            bool succeeded = BuildAndroidRelease();
            EditorApplication.Exit(succeeded ? 0 : 1);
        }

        /// <summary>Validates environment inputs, applies release settings temporarily, builds the signed APK, and emits the manifest.</summary>
        /// <returns>True when the APK built cleanly and the manifest was written.</returns>
        public static bool BuildAndroidRelease()
        {
            if (!File.Exists(ConfigRelativePath))
            {
                Debug.LogError($"ReleaseBuild: missing {ConfigRelativePath}.");
                return false;
            }

            ReleaseConfigData? config = JsonUtility.FromJson<ReleaseConfigData>(File.ReadAllText(ConfigRelativePath));
            if (config == null || string.IsNullOrWhiteSpace(config.version) || config.buildNumber < 1)
            {
                Debug.LogError($"ReleaseBuild: invalid {ConfigRelativePath}.");
                return false;
            }

            string serverUrl = (Environment.GetEnvironmentVariable("PROD_SERVER_URL") ?? string.Empty).Trim();
            string keystorePath = (Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH") ?? string.Empty).Trim();
            string keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS") ?? string.Empty;
            string keyAlias = (Environment.GetEnvironmentVariable("ANDROID_KEY_ALIAS") ?? string.Empty).Trim();
            string keyPass = Environment.GetEnvironmentVariable("ANDROID_KEY_PASS") ?? string.Empty;
            string storeUrl = (Environment.GetEnvironmentVariable("STORE_URL") ?? string.Empty).Trim();

            if (!Uri.TryCreate(serverUrl, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                Debug.LogError("ReleaseBuild: PROD_SERVER_URL must be an absolute https:// URL.");
                return false;
            }

            if (string.IsNullOrEmpty(keystorePath) || !File.Exists(keystorePath) ||
                string.IsNullOrEmpty(keystorePass) || string.IsNullOrEmpty(keyAlias) || string.IsNullOrEmpty(keyPass))
            {
                Debug.LogError("ReleaseBuild: signing credentials missing. Set ANDROID_KEYSTORE_PATH, ANDROID_KEYSTORE_PASS, ANDROID_KEY_ALIAS, and ANDROID_KEY_PASS.");
                return false;
            }

            string prevVersion = PlayerSettings.bundleVersion;
            int prevBuildNumber = PlayerSettings.Android.bundleVersionCode;
            string prevAppId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            AndroidSdkVersions prevMinSdk = PlayerSettings.Android.minSdkVersion;
            AndroidSdkVersions prevTargetSdk = PlayerSettings.Android.targetSdkVersion;
            AndroidArchitecture prevArch = PlayerSettings.Android.targetArchitectures;
            ScriptingImplementation prevBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
            InsecureHttpOption prevHttp = PlayerSettings.insecureHttpOption;
            bool prevCustomSign = PlayerSettings.Android.useCustomKeystore;
            string prevKeystoreName = PlayerSettings.Android.keystoreName;
            string prevKeyaliasName = PlayerSettings.Android.keyaliasName;

            string? prevSettingsAssetText = File.Exists(ApiSettingsAssetPath) ? File.ReadAllText(ApiSettingsAssetPath) : null;

            try
            {
                PlayerSettings.bundleVersion = config.version;
                PlayerSettings.Android.bundleVersionCode = config.buildNumber;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, config.applicationIdentifier);
                PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)config.minSdkVersion;
                PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)config.targetSdkVersion;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.insecureHttpOption = InsecureHttpOption.DevelopmentOnly;

                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystorePath;
                PlayerSettings.Android.keystorePass = keystorePass;
                PlayerSettings.Android.keyaliasName = keyAlias;
                PlayerSettings.Android.keyaliasPass = keyPass;

                if (!PatchApiClientSettings(serverUrl, storeUrl))
                {
                    return false;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(OutputApkRelativePath) ?? "Builds/Android");

                var options = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    locationPathName = OutputApkRelativePath,
                    options = BuildOptions.None,
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                if (summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError($"ReleaseBuild: Android release build {summary.result} with {summary.totalErrors} error(s).");
                    return false;
                }

                long apkBytes = File.Exists(OutputApkRelativePath) ? new FileInfo(OutputApkRelativePath).Length : 0;
                var manifest = new ReleaseManifestData
                {
                    version = config.version,
                    buildNumber = config.buildNumber,
                    applicationIdentifier = config.applicationIdentifier,
                    serverUrl = serverUrl,
                    allowHttp = PlayerSettings.insecureHttpOption == InsecureHttpOption.AlwaysAllowed,
                    developmentBuild = false,
                    includesDevLogin = false,
                    scriptingBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android).ToString(),
                    targetArchitectures = PlayerSettings.Android.targetArchitectures.ToString(),
                    minSdkVersion = (int)PlayerSettings.Android.minSdkVersion,
                    targetSdkVersion = (int)PlayerSettings.Android.targetSdkVersion,
                    signed = true,
                    apkPath = OutputApkRelativePath,
                    apkSizeBytes = apkBytes,
                };
                File.WriteAllText(OutputManifestRelativePath, JsonUtility.ToJson(manifest, true));

                Debug.Log($"ReleaseBuild: Android release built into {OutputApkRelativePath} ({apkBytes / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0} s).");
                return true;
            }
            finally
            {
                PlayerSettings.Android.keystorePass = string.Empty;
                PlayerSettings.Android.keyaliasPass = string.Empty;
                PlayerSettings.Android.useCustomKeystore = prevCustomSign;
                PlayerSettings.Android.keystoreName = prevKeystoreName;
                PlayerSettings.Android.keyaliasName = prevKeyaliasName;
                PlayerSettings.bundleVersion = prevVersion;
                PlayerSettings.Android.bundleVersionCode = prevBuildNumber;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, prevAppId);
                PlayerSettings.Android.minSdkVersion = prevMinSdk;
                PlayerSettings.Android.targetSdkVersion = prevTargetSdk;
                PlayerSettings.Android.targetArchitectures = prevArch;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, prevBackend);
                PlayerSettings.insecureHttpOption = prevHttp;

                if (prevSettingsAssetText != null)
                {
                    File.WriteAllText(ApiSettingsAssetPath, prevSettingsAssetText);
                    AssetDatabase.ImportAsset(ApiSettingsAssetPath, ImportAssetOptions.ForceSynchronousImport);
                }
            }
        }

        /// <summary>Temporarily stamps the production server URL (and optional store URL) into <c>ApiClientSettings.asset</c>.</summary>
        private static bool PatchApiClientSettings(string serverUrl, string storeUrl)
        {
            UnityEngine.Object? asset = AssetDatabase.LoadMainAssetAtPath(ApiSettingsAssetPath);
            if (asset == null)
            {
                Debug.LogError($"ReleaseBuild: missing settings asset at {ApiSettingsAssetPath}.");
                return false;
            }

            var serialized = new SerializedObject(asset);
            SerializedProperty? urlProp = serialized.FindProperty("baseUrl");
            if (urlProp == null)
            {
                Debug.LogError("ReleaseBuild: ApiClientSettings.asset has no baseUrl property.");
                return false;
            }

            urlProp.stringValue = serverUrl;
            SerializedProperty? storeProp = serialized.FindProperty("storeUrl");
            if (storeProp != null && !string.IsNullOrEmpty(storeUrl))
            {
                storeProp.stringValue = storeUrl;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return true;
        }
    }
}
