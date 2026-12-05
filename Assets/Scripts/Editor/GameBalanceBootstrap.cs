using System.IO;
using UnityEditor;
using UnityEngine;

// Assets/Resources/GameBalance.asset yoksa Editor açılınca varsayılan değerlerle oluşturur.
// Menü: Tools > Denge Ayarları (dosyayı seçer).
[InitializeOnLoad]
static class GameBalanceBootstrap
{
    const string AssetPath = "Assets/Resources/" + GameBalance.ResourcePath + ".asset";

    static GameBalanceBootstrap()
    {
        EditorApplication.delayCall += () => EnsureAsset();
    }

    static GameBalance EnsureAsset()
    {
        GameBalance asset = AssetDatabase.LoadAssetAtPath<GameBalance>(AssetPath);

        if (asset != null)
            return asset;

        Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
        asset = ScriptableObject.CreateInstance<GameBalance>();
        AssetDatabase.CreateAsset(asset, AssetPath);
        AssetDatabase.SaveAssets();
        Debug.Log("Denge ayarları oluşturuldu: " + AssetPath);
        return asset;
    }

    [MenuItem("Tools/Denge Ayarları")]
    static void Select()
    {
        Selection.activeObject = EnsureAsset();
        EditorGUIUtility.PingObject(Selection.activeObject);
    }
}
