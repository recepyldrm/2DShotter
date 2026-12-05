using TMPro;
using UnityEditor;

// Dinamik TextMesh Pro fontları oyunda kullanılan harfleri kendileri üretir. Editör
// bunları oyun / sahne sırasında doldurup kaydedince font dosyaları (atlas dokusu ve
// harf tabloları) sürekli değişmiş görünüyordu. Bu işlemci, "derlemede dinamik veriyi
// temizle" seçili dinamik fontları kaydedilmeden hemen önce temizler: dosyalar hep aynı
// (boş) haliyle kalır, oyunda yazılar etkilenmez (gereken harfler yine üretilir).
public class DynamicFontSaveCleaner : AssetModificationProcessor
{
    static string[] OnWillSaveAssets(string[] paths)
    {
        foreach (string path in paths)
        {
            if (!path.EndsWith(".asset"))
                continue;

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);

            if (font == null || font.atlasPopulationMode != AtlasPopulationMode.Dynamic)
                continue;

            // Yalnızca "Clear Dynamic Data On Build" seçili fontlar (elle doldurulmuş olanlara dokunma)
            SerializedObject serialized = new SerializedObject(font);
            SerializedProperty clearOnBuild = serialized.FindProperty("m_ClearDynamicDataOnBuild");

            if (clearOnBuild == null || !clearOnBuild.boolValue)
                continue;

            font.ClearFontAssetData(true);
        }

        return paths;
    }
}
