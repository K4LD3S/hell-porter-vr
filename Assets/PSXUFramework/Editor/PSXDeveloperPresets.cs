using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace EB.PSXFramework.Editor
{
    // Deliberately data-only: never deserialize objects, scripts, references or arbitrary types from JSON.
    internal static class PSXDeveloperPresets
    {
        const int Schema = 1;
        const int MaxBytes = 1024 * 1024;
        [Serializable] internal sealed class Document
        {
            public int schema;
            public string kind;
            public string title;
            public Entry[] entries;
        }
        [Serializable] internal sealed class Entry
        {
            public string type;
            public Value[] values;
        }
        [Serializable] internal sealed class Value
        {
            public string path;
            public string kind;
            public Vector4 data;
            public int integer;
            public string text;
        }
        static readonly Type[] VolumeTypes = {
            typeof(PSXRetroVolume), typeof(PSXFogVolume), typeof(PSXBloomVolume),
            typeof(PSXVignetteVolume), typeof(PSXRGBSplitVolume), typeof(PSXBleachVolume),
            typeof(PSXGrainVolume), typeof(PSXCRTVolume), typeof(PSXVHSVolume)
        };
        internal static bool IsPSXMaterial(Material m) => m != null && m.shader != null &&
            m.shader.name.StartsWith("PSX Framework/", StringComparison.Ordinal);
        internal static bool IsComponent(Object o) => o is MonoBehaviour &&
            o.GetType().Namespace == "EB.PSXFramework";
        static bool IsVolume(Object o) => o != null && Array.IndexOf(VolumeTypes, o.GetType()) >= 0;
        internal static bool Supported(Object o) => o is VolumeProfile || IsComponent(o) || IsVolume(o) ||
            o is Material m && IsPSXMaterial(m);
        static string TypeName(Object o) => o.GetType().FullName;
        static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
        static bool Finite(Vector4 v) => Finite(v.x) && Finite(v.y) && Finite(v.z) && Finite(v.w);

        // Only public serialized settings; skip engine internals, scene links, lists and private runtime state.
        static bool Allowed(SerializedProperty p, Type type)
        {
            string path = p.propertyPath;
            if (path.Contains(".Array.") || path.Contains("managedReference")) return false;
            int dot = path.IndexOf('.');
            string root = dot < 0 ? path : path.Substring(0, dot);
            FieldInfo field = type.GetField(root, BindingFlags.Instance | BindingFlags.Public);
            if (field == null || field.IsDefined(typeof(HideInInspector), true)) return false;
            if (field.FieldType.IsArray || typeof(System.Collections.IList).IsAssignableFrom(field.FieldType)) return false;
            if (typeof(VolumeParameter).IsAssignableFrom(field.FieldType))
                return dot < 0 || path == root + ".m_Value" || path == root + ".m_OverrideState";
            return true;
        }
        static Value Read(SerializedProperty p)
        {
            var v = new Value { path = p.propertyPath, kind = p.propertyType.ToString() };
            switch (p.propertyType)
            {
                case SerializedPropertyType.Float: v.data.x = p.floatValue; break;
                case SerializedPropertyType.Integer: v.integer = p.intValue; break;
                case SerializedPropertyType.Boolean: v.integer = p.boolValue ? 1 : 0; break;
                case SerializedPropertyType.Enum: v.integer = p.enumValueIndex; break;
                case SerializedPropertyType.String: v.text = p.stringValue; break;
                case SerializedPropertyType.Color: v.data = p.colorValue; break;
                case SerializedPropertyType.Vector2: v.data = new Vector4(p.vector2Value.x, p.vector2Value.y, 0, 0); break;
                case SerializedPropertyType.Vector3: v.data = new Vector4(p.vector3Value.x, p.vector3Value.y, p.vector3Value.z, 0); break;
                case SerializedPropertyType.Vector4: v.data = p.vector4Value; break;
                default: return null;
            }
            return Finite(v.data) ? v : null;
        }
        static Entry CaptureObject(Object o)
        {
            var values = new List<Value>();
            var so = new SerializedObject(o);
            var p = so.GetIterator();
            bool enterChildren = true;
            while (p.Next(enterChildren))
            {
                enterChildren = false;
                if (!Allowed(p, o.GetType())) continue;
                var v = Read(p);
                if (v != null) values.Add(v);
                else if (p.propertyType == SerializedPropertyType.Generic && !p.isArray) enterChildren = true;
            }
            return new Entry { type = TypeName(o), values = values.ToArray() };
        }
        static Entry CaptureMaterial(Material m)
        {
            var values = new List<Value>();
            for (int i = 0; i < m.shader.GetPropertyCount(); i++)
            {
                if ((m.shader.GetPropertyFlags(i) & (ShaderPropertyFlags.HideInInspector | ShaderPropertyFlags.PerRendererData)) != 0) continue;
                string n = m.shader.GetPropertyName(i);
                var v = new Value { path = n, kind = m.shader.GetPropertyType(i).ToString() };
                switch (m.shader.GetPropertyType(i))
                {
                    case ShaderPropertyType.Float:
                    case ShaderPropertyType.Range: v.data.x = m.GetFloat(n); break;
                    case ShaderPropertyType.Color: v.data = m.GetColor(n); break;
                    case ShaderPropertyType.Vector: v.data = m.GetVector(n); break;
                    case ShaderPropertyType.Texture:
                        Vector2 scale = m.GetTextureScale(n), offset = m.GetTextureOffset(n);
                        v.data = new Vector4(scale.x, scale.y, offset.x, offset.y); break;
                    case ShaderPropertyType.Int: v.integer = m.GetInteger(n); break;
                    default: continue;
                }
                if (Finite(v.data)) values.Add(v);
            }
            return new Entry { type = m.shader.name, values = values.ToArray() };
        }
        internal static Document Capture(Object o)
        {
            if (!Supported(o)) throw new ArgumentException("Select a PSX component, material or Volume Profile.");
            var d = new Document { schema = Schema, title = o.name };
            if (o is VolumeProfile profile)
            {
                d.kind = "VolumeProfile";
                var entries = new List<Entry>();
                foreach (var c in profile.components) if (IsVolume(c)) entries.Add(CaptureObject(c));
                d.entries = entries.ToArray();
            }
            else if (o is Material m) { d.kind = "Material"; d.entries = new[] { CaptureMaterial(m) }; }
            else { d.kind = "Component"; d.entries = new[] { CaptureObject(o) }; }
            if (d.entries.Length == 0) throw new InvalidOperationException("No PSX settings found.");
            return d;
        }
        internal static void Write(Object o, string path)
        {
            var json = JsonUtility.ToJson(Capture(o), true);
            File.WriteAllText(path, json, new System.Text.UTF8Encoding(false));
        }
        internal static Document Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length > MaxBytes) throw new FormatException("Invalid or oversized JSON.");
            var d = JsonUtility.FromJson<Document>(json);
            if (d == null || d.schema != Schema || d.entries == null || d.entries.Length == 0 || d.entries.Length > 32 ||
                (d.kind != "VolumeProfile" && d.kind != "Component" && d.kind != "Material") ||
                (d.kind != "VolumeProfile" && d.entries.Length != 1)) throw new FormatException("Unsupported preset schema.");
            var types = new HashSet<string>();
            foreach (var e in d.entries)
            {
                if (e == null || string.IsNullOrEmpty(e.type) || !types.Add(e.type) || e.values == null || e.values.Length > 2048)
                    throw new FormatException("Invalid entry.");
                var paths = new HashSet<string>();
                foreach (var v in e.values)
                    if (v == null || string.IsNullOrEmpty(v.path) || !paths.Add(v.path) || !Finite(v.data) ||
                        (v.text != null && v.text.Length > 8192)) throw new FormatException("Invalid setting.");
            }
            return d;
        }
        internal static Document ReadFile(string path)
        {
            if (new FileInfo(path).Length > MaxBytes) throw new FormatException("Preset exceeds 1 MB.");
            return Parse(File.ReadAllText(path));
        }
        // Respect public Range/Min annotations and the min/max limits carried by VolumeParameters.
        static float Bounded(Object target, string path, float value)
        {
            var parts = path.Split('.');
            object owner = target;
            FieldInfo field = null;
            for (int i = 0; i < parts.Length && owner != null; i++)
            {
                field = owner.GetType().GetField(parts[i], BindingFlags.Instance | BindingFlags.Public);
                if (field == null) break;
                object next = field.GetValue(owner);
                if (next is VolumeParameter parameter && i + 1 < parts.Length && parts[i + 1] == "m_Value")
                {
                    var type = parameter.GetType();
                    var min = type.GetField("min", BindingFlags.Instance | BindingFlags.Public);
                    var max = type.GetField("max", BindingFlags.Instance | BindingFlags.Public);
                    if (min != null && min.GetValue(parameter) is IConvertible lo) value = Mathf.Max(value, lo.ToSingle(System.Globalization.CultureInfo.InvariantCulture));
                    if (max != null && max.GetValue(parameter) is IConvertible hi) value = Mathf.Min(value, hi.ToSingle(System.Globalization.CultureInfo.InvariantCulture));
                    return value;
                }
                owner = next;
            }
            if (field != null)
            {
                var range = field.GetCustomAttribute<RangeAttribute>();
                var minimum = field.GetCustomAttribute<MinAttribute>();
                if (range != null) value = Mathf.Clamp(value, range.min, range.max);
                if (minimum != null) value = Mathf.Max(value, minimum.min);
            }
            return value;
        }
        static bool SetProperty(Object target, SerializedProperty p, Value v)
        {
            switch (p.propertyType)
            {
                case SerializedPropertyType.Float: p.floatValue = Bounded(target, v.path, v.data.x); break;
                case SerializedPropertyType.Integer: p.intValue = Mathf.RoundToInt(Bounded(target, v.path, v.integer)); break;
                case SerializedPropertyType.Boolean: p.boolValue = v.integer != 0; break;
                case SerializedPropertyType.Enum:
                    if (v.integer < 0 || v.integer >= p.enumNames.Length) return false;
                    p.enumValueIndex = v.integer; break;
                case SerializedPropertyType.String: p.stringValue = v.text ?? ""; break;
                case SerializedPropertyType.Color: p.colorValue = v.data; break;
                case SerializedPropertyType.Vector2: p.vector2Value = new Vector2(v.data.x, v.data.y); break;
                case SerializedPropertyType.Vector3: p.vector3Value = new Vector3(v.data.x, v.data.y, v.data.z); break;
                case SerializedPropertyType.Vector4: p.vector4Value = v.data; break;
                default: return false;
            }
            return true;
        }
        static int ApplyObject(Object o, Entry e)
        {
            if (TypeName(o) != e.type) return 0;
            var so = new SerializedObject(o);
            so.Update();
            int count = 0;
            var permitted = new HashSet<string>();
            foreach (var v in CaptureObject(o).values) permitted.Add(v.path);
            foreach (var v in e.values)
            {
                if (!permitted.Contains(v.path)) continue;
                var p = so.FindProperty(v.path);
                if (p == null || !Allowed(p, o.GetType()) || p.propertyType.ToString() != v.kind) continue;
                if (SetProperty(o, p, v)) count++;
            }
            so.ApplyModifiedProperties();
            if (o is Component c) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            EditorUtility.SetDirty(o);
            return count;
        }
        static int ApplyMaterial(Material m, Entry e)
        {
            if (!IsPSXMaterial(m) || m.shader.name != e.type) return 0;
            if (EditorUtility.IsPersistent(m)) Undo.RecordObject(m, "Apply PSX material settings");
            int count = 0;
            foreach (var v in e.values)
            {
                int i = m.shader.FindPropertyIndex(v.path);
                if (i < 0 || m.shader.GetPropertyType(i).ToString() != v.kind ||
                    (m.shader.GetPropertyFlags(i) & (ShaderPropertyFlags.HideInInspector | ShaderPropertyFlags.PerRendererData)) != 0) continue;
                switch (m.shader.GetPropertyType(i))
                {
                    case ShaderPropertyType.Float: m.SetFloat(v.path, v.data.x); break;
                    case ShaderPropertyType.Range:
                        Vector2 range = m.shader.GetPropertyRangeLimits(i);
                        m.SetFloat(v.path, Mathf.Clamp(v.data.x, range.x, range.y)); break;
                    case ShaderPropertyType.Color: m.SetColor(v.path, v.data); break;
                    case ShaderPropertyType.Vector: m.SetVector(v.path, v.data); break;
                    case ShaderPropertyType.Int: m.SetInteger(v.path, v.integer); break;
                    case ShaderPropertyType.Texture:
                        m.SetTextureScale(v.path, new Vector2(v.data.x, v.data.y));
                        m.SetTextureOffset(v.path, new Vector2(v.data.z, v.data.w)); break;
                    default: continue;
                }
                count++;
            }
            EditorUtility.SetDirty(m);
            return count;
        }
        // New assets are built from known framework types only; no type resolution from user input.
        internal static Object CreateAssetFrom(Document d, string path)
        {
            if (d.kind == "Material")
            {
                string shaderName = d.entries[0].type;
                if (!shaderName.StartsWith("PSX Framework/", StringComparison.Ordinal)) throw new FormatException("Not a PSX shader.");
                var shader = Shader.Find(shaderName);
                if (shader == null || !shader.isSupported) throw new InvalidOperationException("Preset shader is unavailable.");
                var material = new Material(shader);
                try { ApplyMaterial(material, d.entries[0]); AssetDatabase.CreateAsset(material, path); return material; }
                catch { if (!EditorUtility.IsPersistent(material)) Object.DestroyImmediate(material); throw; }
            }
            if (d.kind != "VolumeProfile") throw new InvalidOperationException("Component presets require an existing target.");
            var types = new List<Type>();
            foreach (var entry in d.entries)
            {
                var type = Array.Find(VolumeTypes, t => t.FullName == entry.type);
                if (type == null) throw new FormatException("Unknown PSX Volume type: " + entry.type);
                types.Add(type);
            }
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            try
            {
                for (int i = 0; i < types.Count; i++)
                {
                    var component = (VolumeComponent)ScriptableObject.CreateInstance(types[i]);
                    component.name = types[i].Name;
                    component.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
                    AssetDatabase.AddObjectToAsset(component, profile);
                    profile.components.Add(component);
                    ApplyObject(component, d.entries[i]);
                }
                EditorUtility.SetDirty(profile);
                return profile;
            }
            catch { AssetDatabase.DeleteAsset(path); throw; }
        }
        internal static bool Compatible(Object o, Document d)
        {
            if (!Supported(o) || d == null) return false;
            if (o is VolumeProfile p) return d.kind == "VolumeProfile" && Array.Exists(d.entries, e =>
                p.components.Exists(c => IsVolume(c) && TypeName(c) == e.type));
            if (o is Material m) return d.kind == "Material" && m.shader.name == d.entries[0].type;
            return d.kind == "Component" && TypeName(o) == d.entries[0].type;
        }
        internal static int Apply(Object o, Document d)
        {
            if (!Compatible(o, d)) throw new InvalidOperationException("Preset type does not match target.");
            if (o is VolumeProfile p)
            {
                int n = 0;
                foreach (var e in d.entries) foreach (var c in p.components)
                    if (IsVolume(c) && TypeName(c) == e.type) n += ApplyObject(c, e);
                EditorUtility.SetDirty(p);
                return n;
            }
            return o is Material m ? ApplyMaterial(m, d.entries[0]) : ApplyObject(o, d.entries[0]);
        }
    }
}
