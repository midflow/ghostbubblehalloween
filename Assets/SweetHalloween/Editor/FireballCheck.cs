using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static class FireballCheck
{
    const string Path = "Assets/SweetHalloween/Resources/Particles/Fireball.prefab";

    public static void Run()
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
        if (!asset || AssetDatabase.AssetPathToGUID(Path) != "0bf004ae9f3b78c4291f0eea9cdb620e")
            throw new Exception("Fireball resource or GUID changed");
        var parts = asset.GetComponentsInChildren<Transform>(true);
        foreach (var child in parts)
        {
            Debug.Log($"FIREBALL {child.name} {string.Join(",",child.GetComponents<Component>().Select(c=>c ? c.GetType().Name : "Missing"))}");
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                throw new Exception("Broken fireball component on " + child.name);
        }
        if (asset.GetComponentsInChildren<ParticleSystem>(true).Length != 3)
            throw new Exception("Missing particle emitters");
    }
}
