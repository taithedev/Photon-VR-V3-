using System;
using System.Collections.Generic;
using UnityEngine;
namespace PhotonVR.V3 {
    public sealed class OSConsole:MonoBehaviour {
        [SerializeField] private SessionController controller;
        [SerializeField] private NetworkSession session;
        [SerializeField] private TextMesh screen;
        private string input="",output="O S / ready";
        private readonly Dictionary<string,Action<string[]>> commands=new Dictionary<string,Action<string[]>>(StringComparer.OrdinalIgnoreCase);
        private bool initialized,busy;
        public void Bind(SessionController c,NetworkSession s,TextMesh text){controller=c;session=s;screen=text;}
        public void Register(string name,Action<string[]> handler){
            if(string.IsNullOrWhiteSpace(name)||name.Contains(" ")||handler==null)throw new ArgumentException("Invalid command");
            commands.Add(name,handler);
        }
        private string lastState;
        private void Awake(){Initialize();}
        private void Update(){
            if(controller&&controller.State!=lastState){lastState=controller.State;output=lastState;Refresh();}
        }
        private void Initialize(){
            if(initialized)return;initialized=true;
            Register("help",_=>output=string.Join(" / ",commands.Keys));
            Register("public",_=>Connect(null,false,false));
            Register("queue",a=>{
                if(a.Length<2||a.Length>3||!controller){output="QUEUE <ID> [CAPACITY]";return;}
                int count=PhotonVRVersion.DefaultRoomCapacity;if(a.Length==3&&!int.TryParse(a[2],out count)){output="Invalid capacity";return;}
                _=controller.JoinQueueAsync(a[1],count,true);
            });
            Register("findqueue",a=>{
                if(a.Length!=2||!controller){output="FINDQUEUE <ID>";return;}
                _=controller.JoinQueueAsync(a[1],0,false);
            });
            Register("join",a=>{if(a.Length==2)Connect(a[1],true,false);else output="JOIN <CODE>";});
            Register("find",a=>{if(a.Length==2)Connect(a[1],true,true);else output="FIND <CODE> (join only)";});
            Register("rejoin",_=>Rejoin());
            Register("cancel",_=>{if(controller){controller.CancelConnection();output="Cancel requested";}});
            Register("leave",_=>Leave());
            Register("room",_=>output=session&&session.Connected
                ? session.RoomName+" / "+session.Region+" / "+session.PlayerCount+"/"+session.Capacity
                : "Not in a room");
            Register("status",_=>output=controller?controller.State:"No controller");
            Register("name",a=>{
                if(a.Length<2||!LocalVRRig.Current){output="NAME <LABEL> (local rig required)";return;}
                LocalVRRig.Current.DisplayName=string.Join(" ",a,1,a.Length-1);
                output="Display name updated: "+LocalVRRig.Current.DisplayName;
            });
            Register("capacity",a=>{
                if(a.Length!=2||!int.TryParse(a[1],out int count)||!controller){output="CAPACITY 0-255";return;}
                try{controller.SetRoomCapacity(count);output=count==0?"Fusion default capacity":"Next room capacity: "+count;}
                catch(Exception error){output=error.Message;}
            });
            Register("color",a=>{
                if(a.Length!=4||!byte.TryParse(a[1],out var r)||!byte.TryParse(a[2],out var g)||!byte.TryParse(a[3],out var b)){output="COLOR 0-255 0-255 0-255";return;}
                var p=Local();var appearance=p?p.GetComponent<PlayerAppearance>():null;
                output=appearance&&appearance.SetColor(new Color32(r,g,b,255))?"Color requested":"Join a room first";
            });
            Register("mic",a=>{
                var p=Local();var vr=p?p.GetComponent<VRPlayer>():null;
                if(a.Length!=2||(!a[1].Equals("ON",StringComparison.OrdinalIgnoreCase)&&!a[1].Equals("OFF",StringComparison.OrdinalIgnoreCase))){output="MIC ON / OFF";return;}
                output=session&&session.VoiceAvailable&&vr&&vr.SetMicrophone(a[1].Equals("ON",StringComparison.OrdinalIgnoreCase))?"Microphone request applied":"Microphone unavailable";
            });
            Register("clear",_=>output="");
        }
        private GameObject Local(){
            if(!session||!session.Runner||!session.Runner.IsRunning)return null;
            return session.Runner.TryGetPlayerObject(session.Runner.LocalPlayer,out var p)&&p?p.gameObject:null;
        }
        public void Key(string key){
            if(key=="ENTER"){Submit(input);input="";}
            else if(key=="DEL"){if(input.Length>0)input=input.Substring(0,input.Length-1);}
            else if(key=="SPACE"){if(input.Length<96)input+=" ";}
            else if(!string.IsNullOrEmpty(key)&&key.Length==1&&input.Length<96)input+=key;
            Refresh();
        }
        public void Submit(string command){
            Initialize();if(string.IsNullOrWhiteSpace(command)||command.Length>96)return;
            var args=command.Trim().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            try{if(commands.TryGetValue(args[0],out var action))action(args);else output="Unknown command";}catch(Exception e){output=e.GetType().Name;}
            Refresh();
        }
        private async void Connect(string room,bool hidden,bool existingOnly){
            if(!controller||busy)return;busy=true;output="Connecting";Refresh();
            try{
                if(existingOnly) await controller.JoinExistingCodeAsync(room);
                else await controller.ConnectAsync(room,hidden);
                output=controller.State;
            }catch(Exception e){output=e.Message;}finally{busy=false;Refresh();}
        }
        private async void Rejoin(){
            if(!controller||busy)return;busy=true;output="Rejoining";Refresh();
            try{await controller.RejoinLastAsync();output=controller.State;}catch(Exception e){output=e.Message;}finally{busy=false;Refresh();}
        }
        private async void Leave(){
            if(!controller)return;
            try{await controller.DisconnectAsync();output=controller.State;}catch(Exception e){output=e.Message;}finally{busy=false;Refresh();}
        }
        private void Refresh(){if(screen)screen.text="O S / TERMINAL\n"+output+"\n> "+input+"_";}
    }
}
