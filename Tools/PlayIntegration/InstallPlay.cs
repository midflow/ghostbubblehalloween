using UnityEditor;
using UnityEditor.PackageManager;
public static class InstallPlay {
 public static void Run() {
  var request=Client.Add("com.unity.purchasing@5.6.2");
  EditorApplication.update+=()=>{
   if(!request.IsCompleted)return;
   if(request.Error!=null) UnityEngine.Debug.LogError(request.Error.message);
   EditorApplication.Exit(request.Error==null?0:1);
  };
 }
}
