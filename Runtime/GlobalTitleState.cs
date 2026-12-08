using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
namespace PhotonVR.V3 {
    // A read-only public cross-session feed. Writes belong to a trusted backend.
    public sealed class GlobalTitleState:MonoBehaviour {
        [SerializeField] private string httpsJsonEndpoint;
        [SerializeField,Min(10)] private float pollSeconds=30;
        public string LatestJson {get;private set;}
        public event Action<string> Changed;
        public event Action<string> Failed;
        private CancellationTokenSource stop;
        private async void OnEnable(){
            if(!Uri.TryCreate(httpsJsonEndpoint,UriKind.Absolute,out var uri)||uri.Scheme!="https"){Failed?.Invoke("Configure an HTTPS endpoint.");return;}
            stop=new CancellationTokenSource();var ct=stop.Token;
            try {
                while(!ct.IsCancellationRequested){
                    using(var req=UnityWebRequest.Get(uri.AbsoluteUri)){
                        req.timeout=15;var op=req.SendWebRequest();
                        while(!op.isDone){if(ct.IsCancellationRequested){req.Abort();ct.ThrowIfCancellationRequested();}await Task.Yield();}
                        ct.ThrowIfCancellationRequested();
                        if(req.result==UnityWebRequest.Result.Success){
                            var json=req.downloadHandler.text;
                            if(json!=LatestJson){LatestJson=json;Changed?.Invoke(json);}
                        }else Failed?.Invoke("Global state unavailable: "+req.responseCode);
                    }
                    await Task.Delay(TimeSpan.FromSeconds(Mathf.Max(10,pollSeconds)),ct);
                }
            }catch(OperationCanceledException){}catch(Exception e){Failed?.Invoke(e.GetType().Name);}
        }
        private void OnDisable(){if(stop!=null){stop.Cancel();stop.Dispose();stop=null;}}
    }
}
