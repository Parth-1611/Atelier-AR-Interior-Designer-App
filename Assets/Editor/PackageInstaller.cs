using System;
using System.Threading;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace ARInteriorDesigner.Editor
{
    public static class PackageInstaller
    {
        public static void InstallARPackages()
        {
            string[] packages = new[]
            {
                "com.unity.xr.management",
                "com.unity.xr.arfoundation",
                "com.unity.xr.arcore",
                "com.unity.inputsystem"
            };

            foreach (var pkg in packages)
            {
                Debug.Log($"[PackageInstaller] Installing {pkg}...");
                AddRequest req = Client.Add(pkg);
                while (!req.IsCompleted)
                {
                    Thread.Sleep(100);
                }

                if (req.Status == StatusCode.Success)
                {
                    Debug.Log($"[PackageInstaller] Installed {req.Result.packageId}");
                }
                else
                {
                    Debug.LogError($"[PackageInstaller] Failed to install {pkg}: {req.Error?.message}");
                    EditorApplication.Exit(1);
                    return;
                }
            }

            Debug.Log("[PackageInstaller] All AR packages installed successfully.");
        }
    }
}
