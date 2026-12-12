UnityEditor.AssetDatabase.ImportAsset("Assets/Shaders/FireDrill/EmergencySign.shadergraph", UnityEditor.ImportAssetOptions.ForceUpdate);
var sh = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Shader>("Assets/Shaders/FireDrill/EmergencySign.shadergraph");
if (sh == null) return "shader NULL";
var msgs = UnityEditor.ShaderUtil.GetShaderMessages(sh);
string props = ""; for (int i = 0; i < sh.GetPropertyCount(); i++) props += sh.GetPropertyName(i) + " ";
return $"{sh.name} error={UnityEditor.ShaderUtil.ShaderHasError(sh)} soportado={sh.isSupported} mensajes={msgs.Length} {(msgs.Length > 0 ? msgs[0].message : "")} props={props}";
