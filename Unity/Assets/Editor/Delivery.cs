using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.Build.Reporting;
using Object = UnityEngine.Object;

namespace Abyss.Editor
{
    public static partial class Delivery
    {
        public const string Art = "Assets/Art/";
        public static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
        public static string Work => Path.Combine(Root, "QA/Work");
        static string Arg(string key, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, key);
            return i < 0 || i + 1 >= args.Length ? fallback : args[i + 1];
        }

        [MenuItem("Первая вылазка/Проверить импорт")]
        public static void Inspect()
        {
            Directory.CreateDirectory(Work);
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            var log = new StringBuilder();
            var models = Directory.GetFiles(Art + "Models", "*.fbx").OrderBy(p => p);
            foreach (var path in models)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\','/'));
                var go = Object.Instantiate(asset);
                go.transform.rotation = Quaternion.Euler(0,180,0) * go.transform.rotation;
                var all = go.GetComponentsInChildren<Renderer>(true);
                Bounds b = all[0].bounds;
                int triangles = 0, batches = 0;
                foreach (var r in all)
                {
                    b.Encapsulate(r.bounds);
                    Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;
                    triangles += m.triangles.Length / 3;
                    batches += m.subMeshCount;
                }
                log.AppendLine($"MODEL {asset.name} renderers={all.Length} tris={triangles} batches={batches} bounds={b.min:F3}..{b.max:F3} rot={asset.transform.localEulerAngles:F1}");
                if (new [] {"Lift","Seeker","Chef","Closet","Large","Forge","Chest","potion0","meal0","hand1","hand0","Hearth","Arcade"}.Contains(asset.name))
                {
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    {
                        var r = t.GetComponent<Renderer>();
                        var description = r ? $"[{r.GetType().Name}] {r.bounds.center:F3} + {r.bounds.size:F3} " + string.Join(" ",r.sharedMaterials.Select(m=>m?m.name:"-")) : "";
                        log.AppendLine($"  {t.name} ({t.parent?.name}) {t.position:F3} rot={t.eulerAngles:F1} scale={t.lossyScale:F3} {description}");
                    }
                }
                Object.DestroyImmediate(go);
            }
            foreach (var path in Directory.GetFiles(Art + "Animations","*.fbx"))
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(path.Replace('\\','/')).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__"));
                if (!clip) throw new InvalidDataException("Нет клипа " + path);
                var paths = AnimationUtility.GetCurveBindings(clip).Select(c=>c.path).Distinct().ToArray();
                log.AppendLine($"CLIP {Path.GetFileNameWithoutExtension(path)} {clip.name} {clip.length:F3}s {paths.Length} channels {string.Join(" | ",paths.Take(3))}");
            }
            File.WriteAllText(Path.Combine(Work, "import.txt"),log.ToString());
            Debug.Log("ABYSS Import audit complete");
        }
    }
}
