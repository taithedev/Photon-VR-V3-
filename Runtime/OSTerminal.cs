using System;
using System.Collections.Generic;
using UnityEngine;
namespace PhotonVR.V3 {
    public sealed class OSTerminal:MonoBehaviour {
        private readonly Dictionary<string,Func<string[],string>> commands=new Dictionary<string,Func<string[],string>>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> history=new List<string>();
        private string line="",output="O S / ready";
        [SerializeField] private NetworkSession session;
        [SerializeField] private bool show=false;
        [SerializeField] private bool allowInRelease=false;
        public void Register(string name,Func<string[],string> handler){
            if(string.IsNullOrWhiteSpace(name)||name.Contains(" ")||handler==null)throw new ArgumentException("Invalid command.");
            commands.Add(name,handler);
        }
        private void Awake(){
            Register("help",_=>string.Join(", ",commands.Keys));
            Register("status",_=>session&&session.Runner&&session.Runner.IsRunning?"Connected: "+session.Runner.SessionInfo.Name:"Disconnected");
            Register("version",_=>"Photon VR V3 / "+PhotonVRVersion.Current);
            Register("clear",_=>{history.Clear();return "";});
        }
        public string Execute(string input){
            if(string.IsNullOrWhiteSpace(input))return "";
            if(input.Length>512)return "Command too long.";
            var args=input.Trim().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            string response;
            try{response=commands.TryGetValue(args[0],out var action)?action(args):"Unknown command. Try help.";}
            catch(Exception e){response="Command failed: "+e.GetType().Name;}
            if(history.Count>=40)history.RemoveAt(0);
            if(!string.Equals(args[0],"clear",StringComparison.OrdinalIgnoreCase))history.Add("> "+input+"\n"+response);
            return response;
        }
        public void SetVisible(bool value){show=value;}
        public void Submit(string value){output=Execute(value);}
        private void OnGUI(){
            if(!Debug.isDebugBuild&&!allowInRelease)return;
            if(!show)return;
            GUILayout.BeginArea(new Rect(15,15,Mathf.Min(Screen.width-30,640),Mathf.Min(Screen.height-30,420)),GUI.skin.box);
            GUILayout.Label("O S / Developer Terminal");
            GUILayout.Label(output);
            line=GUILayout.TextField(line,512);
            if(GUILayout.Button("Run")){Submit(line);line="";}
            if(GUILayout.Button("Close"))show=false;
            GUILayout.EndArea();
        }
    }
}
