using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Gera sprites, AnimationClips e Animator Controllers em Assets/Resources.
public static class CriarAnimacoes
{
    [InitializeOnLoadMethod]
    static void Auto() => EditorApplication.delayCall += () =>
    {
        if (!File.Exists("Assets/Resources/player.controller")) Gerar();
    };

    [MenuItem("Jogo/Gerar animações")]
    static void Gerar()
    {
        Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.Refresh();
        foreach (var png in Directory.GetFiles("Assets/Resources/Art", "*.png"))
            AssetDatabase.ImportAsset(png.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
        Controlador("player", "idle", "walk", "run", "jump", "climb");
        Controlador("enemy", "walk");
        AssetDatabase.SaveAssets();
    }

    static void Controlador(string nome, params string[] estados)
    {
        var ac = AnimatorController.CreateAnimatorControllerAtPath($"Assets/Resources/{nome}.controller");
        foreach (var estado in estados)
        {
            var quadros = new ObjectReferenceKeyframe[4];
            float fps = estado == "run" ? 14 : estado == "idle" ? 3 : 8;
            for (int f = 0; f < 4; f++)
            {
                var caminho = $"Assets/Resources/Art/{nome}_{estado}{f}.png";
                var s = AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
                quadros[f] = new ObjectReferenceKeyframe { time = f / fps, value = s };
            }
            var clip = new AnimationClip { name = estado, frameRate = fps };
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), quadros);
            var cfg = AnimationUtility.GetAnimationClipSettings(clip);
            cfg.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, cfg);
            AssetDatabase.AddObjectToAsset(clip, ac);
            ac.layers[0].stateMachine.AddState(estado).motion = clip;
        }
    }
}

public class ImportarArte : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Art/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single;
        var n = Path.GetFileNameWithoutExtension(assetPath);
        t.spritePixelsPerUnit = n.StartsWith("player") || n.StartsWith("enemy") ? 24
            : n == "sol" || n == "colinas" ? 16 : 18; t.filterMode = FilterMode.Point;
        t.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
